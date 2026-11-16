using System.Collections.Generic;
using System.Linq;
using StringTemplate5.Runtime;

namespace StringTemplate5.Compiler;

// Checks ahead of time that the templates of loaded groups can resolve the templates they call,
// including the calls made by templates kept in the dictionaries they use.
// A group that marks names public is checked exactly: only what its public templates reach is checked,
// and every call must resolve. Any other group is checked template by template, and a call that does not
// resolve is accepted when a group importing it can supply the template, as that group may be the one in use.
// What is found is reported to the listener of the group concerned.
internal sealed class TemplateReferenceChecker {

    private readonly IReadOnlyCollection<TemplateGroup> _groups;

    // the lookup that finds templates by their full names, ahead of the group, as the runtime does
    private readonly ICompiledTemplateLookup? _lookup;

    // template instances that have been checked, each in its own defined-in and resolve-from groups
    private readonly HashSet<CompiledTemplateInfo> _visited = [];

    // templates of dictionaries that have been checked, each with the template instance that uses the dictionary
    private readonly HashSet<(CompiledTemplate, CompiledTemplateInfo)> _visitedDictionaryTemplates = [];

    // The templates that have been reached, as compiled code and as names in the groups that define them:
    // a template kept in its own file is compiled once for its group, and once more when it is found by name
    private readonly HashSet<CompiledTemplate> _reachedTemplates = [];

    private readonly HashSet<(TemplateGroup, string)> _reachedNames = [];

    // the groups in which a checked template calls a template by a computed name
    private readonly HashSet<TemplateGroup> _groupsWithIndirectCalls = [];

    // true if the templates will be rendered with an output resolver, so that they can use the output option
    private readonly bool _canWriteOutputs;

    private TemplateReferenceChecker(
        IReadOnlyCollection<TemplateGroup> groups,
        ICompiledTemplateLookup? lookup,
        bool canWriteOutputs
    ) {
        _groups = groups;
        _lookup = lookup;
        _canWriteOutputs = canWriteOutputs;
    }

    // Checks the given groups, which are all the groups that can import one another
    public static void Check(
        IReadOnlyCollection<TemplateGroup> groups,
        ICompiledTemplateLookup? lookup = null,
        bool canWriteOutputs = false
    ) {
        var checker = new TemplateReferenceChecker(groups, lookup, canWriteOutputs);
        foreach (var group in groups) {
            checker.CheckGroup(group);
        }
        foreach (var group in groups.Where(g => g.HasPublicNames)) {
            checker.WarnAboutUnreachableTemplates(group);
        }
    }

    // A template that is not public, and that no checked template reaches, cannot be used: code outside the
    // templates only finds public templates. Nothing is said about a group when a template running in it, or in
    // a group importing it, calls a template by a computed name, which may be the name of any of its templates.
    private void WarnAboutUnreachableTemplates(TemplateGroup group) {
        if (_groupsWithIndirectCalls.Any(caller => caller == group || caller.Imports(group))) {
            return;
        }
        var unreachable = group.Templates.Where(t =>
            !TemplateGroup.IsRegionName(t.Key) &&
            !group.PublicTemplates.Contains(t.Key) &&
            !_reachedTemplates.Contains(t.Value) &&
            !_reachedNames.Contains((group, t.Value.Name)));
        foreach (var (name, _) in unreachable) {
            group.ErrorListener.RuntimeWarning(TemplateErrorType.UnreachableTemplate, name);
        }
    }

    private void CheckGroup(TemplateGroup group) {
        if (!group.HasPublicNames) {
            foreach (var name in group.TemplateNames) {
                Visit(group.FindTemplateInfo(name)!);
            }
            return;
        }
        foreach (var name in group.PublicTemplates) {
            if (group.FindTemplateInfo(name) is { } template) {
                Visit(template);
            } else {
                group.ErrorListener.CompileTimeError(
                    TemplateErrorType.PublicTemplateUndefined, string.Empty, null, null, name);
            }
        }
    }

    private void Visit(CompiledTemplateInfo template) {
        if (!_visited.Add(template)) {
            return;
        }
        _reachedTemplates.Add(template.Template);
        _reachedNames.Add((template.DefinedIn, template.Template.Name));
        CheckReferences(template.Template, template);
        // template defaults of parameters run in the groups of the template that declares them
        foreach (var parameter in template.Template.Parameters) {
            if (parameter.TemplateDefault != null) {
                CheckReferences(parameter.TemplateDefault, template);
            }
        }
        // regions are found by name, so that an overriding definition is checked in place of the embedded one;
        // a region is registered with its template, so the group the template runs through always finds it
        foreach (var region in template.Template.RegionTemplates) {
            Visit(template.ResolveFrom.FindTemplateInfo(region.Name)!);
        }
    }

    // Checks the references of the code, which runs in the groups of the given template instance
    private void CheckReferences(CompiledTemplate code, CompiledTemplateInfo binding) {
        foreach (var reference in code.References) {
            if (reference.Kind == TemplateReferenceKind.Template) {
                var name = reference.Name!;
                var callee = _lookup?.FindTemplateInfo(name);
                // the group that holds a template found by its full name, or by a path from the group in use
                TemplateGroup? owner;
                if (callee != null) {
                    owner = callee.ResolveFrom;
                } else {
                    callee = binding.ResolveFrom.FindTemplateInfo(name);
                    owner = binding.ResolveFrom.FindGroupOfLookedUpTemplate(name);
                }
                if (owner != null && !IsAccessible(owner, owner.PublicTemplates, name, binding.ResolveFrom)) {
                    Report(TemplateErrorType.TemplateNotPublic, reference, binding);
                }
                if (callee != null) {
                    Visit(callee);
                } else if (binding.ResolveFrom.HasPublicNames || !IsSuppliedByImporter(binding.ResolveFrom, name)) {
                    Report(TemplateErrorType.NoSuchTemplate, reference, binding);
                }
            } else if (reference.Kind == TemplateReferenceKind.SuperTemplate) {
                // super is looked up among the imports of the defined-in group, and keeps the resolve-from group
                if (binding.DefinedIn.TryLookUpImportedTemplate(reference.Name!, out var template, out var definedIn)) {
                    Visit(new CompiledTemplateInfo(template, definedIn, binding.ResolveFrom));
                } else {
                    Report(TemplateErrorType.NoImportedTemplate, reference, binding);
                }
            } else if (reference.Kind == TemplateReferenceKind.DictionaryOrAttribute) {
                CheckDictionary(reference, binding);
            } else if (reference.Kind == TemplateReferenceKind.IndirectTemplate) {
                // an indirect reference has no name to check
                _groupsWithIndirectCalls.Add(binding.ResolveFrom);
            } else if (!_canWriteOutputs) {
                // the output option would have nowhere to write
                Report(TemplateErrorType.OutputOptionWithoutResolver, reference, binding);
            }
        }
    }

    // A name that finds a dictionary, as the runtime would, has the templates of the dictionary checked:
    // they run in the groups of the template that uses the dictionary. Any other name is an attribute,
    // except that a name with a path can only be meant as a dictionary.
    private void CheckDictionary(TemplateReference reference, CompiledTemplateInfo binding) {
        var name = reference.Name!;
        // the runtime looks in the defined-in group first
        var dictionary = binding.DefinedIn.FindDictionaryInfo(name) ?? binding.ResolveFrom.FindDictionaryInfo(name);
        if (dictionary != null) {
            var owner = dictionary.Group.Value;
            if (!IsAccessible(owner, owner.PublicDictionaries, name, binding.ResolveFrom)) {
                Report(TemplateErrorType.DictionaryNotPublic, reference, binding);
            }
            foreach (var template in dictionary.Dictionary.Templates) {
                // a template of a dictionary may refer to the dictionary itself
                if (_visitedDictionaryTemplates.Add((template, binding))) {
                    CheckReferences(template, binding);
                }
            }
        } else if (name.Contains('/') && _reported.Add(reference)) {
            binding.DefinedIn.ErrorListener.Warning(
                TemplateErrorType.NoSuchDictionary, reference.Token.TokenSource.SourceName, reference.Token, name);
        }
    }

    // A template or dictionary found by a path can be used from outside its group only if it is public there.
    // The group itself and the groups importing it can use all its names.
    private static bool IsAccessible(
        TemplateGroup group,
        IReadOnlySet<string> publicNames,
        string path,
        TemplateGroup from
    ) =>
        !group.HasPublicNames ||
        publicNames.Contains(path[(path.LastIndexOf('/') + 1)..]) ||
        from == group ||
        from.Imports(group);

    private bool IsSuppliedByImporter(TemplateGroup group, string name) =>
        _groups.Any(importer => importer.Imports(group) && importer.FindTemplateInfo(name) != null);

    // The same reference can fail in several resolve-from groups; it is reported once
    private readonly HashSet<TemplateReference> _reported = [];

    // Reports to the listener of the group that defines the template with the reference
    private void Report(TemplateErrorType errorType, TemplateReference reference, CompiledTemplateInfo binding) {
        if (_reported.Add(reference)) {
            binding.DefinedIn.ErrorListener.CompileTimeError(
                errorType, reference.Token.TokenSource.SourceName, reference.Token, null, reference.Name!);
        }
    }

}
