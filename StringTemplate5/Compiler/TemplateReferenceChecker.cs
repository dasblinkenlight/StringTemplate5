using System.Collections.Generic;
using System.Linq;
using StringTemplate5.Runtime;

namespace StringTemplate5.Compiler;

// Checks ahead of time that the templates of loaded groups can resolve the templates they call.
// A group that marks names public is checked exactly: only what its public templates reach is checked,
// and every call must resolve. Any other group is checked template by template, and a call that does not
// resolve is accepted when a group importing it can supply the template, as that group may be the one in use.
internal sealed class TemplateReferenceChecker {

    private readonly IReadOnlyCollection<TemplateGroup> _groups;

    private readonly ITemplateErrorListener _errorListener;

    // the lookup that finds templates by their full names, ahead of the group, as the runtime does
    private readonly ICompiledTemplateLookup? _lookup;

    // template instances that have been checked, each in its own defined-in and resolve-from groups
    private readonly HashSet<CompiledTemplateInfo> _visited = [];

    private TemplateReferenceChecker(
        IReadOnlyCollection<TemplateGroup> groups,
        ITemplateErrorListener errorListener,
        ICompiledTemplateLookup? lookup
    ) {
        _groups = groups;
        _errorListener = errorListener;
        _lookup = lookup;
    }

    public static void Check(
        IReadOnlyCollection<TemplateGroup> groups,
        ITemplateErrorListener errorListener,
        ICompiledTemplateLookup? lookup = null
    ) {
        var checker = new TemplateReferenceChecker(groups, errorListener, lookup);
        foreach (var group in groups) {
            checker.CheckGroup(group);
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
                _errorListener.CompileTimeError(
                    TemplateErrorType.PublicTemplateUndefined, string.Empty, null, null, name);
            }
        }
    }

    private void Visit(CompiledTemplateInfo template) {
        if (!_visited.Add(template)) {
            return;
        }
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
                var callee = _lookup?.FindTemplateInfo(name) ?? binding.ResolveFrom.FindTemplateInfo(name);
                if (callee != null) {
                    Visit(callee);
                } else if (binding.ResolveFrom.HasPublicNames || !IsSuppliedByImporter(binding.ResolveFrom, name)) {
                    Report(TemplateErrorType.NoSuchTemplate, reference);
                }
            } else if (reference.Kind == TemplateReferenceKind.SuperTemplate) {
                // super is looked up among the imports of the defined-in group, and keeps the resolve-from group
                if (binding.DefinedIn.TryLookUpImportedTemplate(reference.Name!, out var template, out var definedIn)) {
                    Visit(new CompiledTemplateInfo(template, definedIn, binding.ResolveFrom));
                } else {
                    Report(TemplateErrorType.NoImportedTemplate, reference);
                }
            }
            // indirect references have no name to check; dictionaries and attributes are not checked
        }
    }

    private bool IsSuppliedByImporter(TemplateGroup group, string name) =>
        _groups.Any(importer => Imports(importer, group, []) && importer.FindTemplateInfo(name) != null);

    // true if the group imports the other one, directly or through its imports
    private static bool Imports(TemplateGroup group, TemplateGroup imported, HashSet<TemplateGroup> seen) =>
        seen.Add(group) && group.ImportedGroups.Any(g => g == imported || Imports(g, imported, seen));

    // The same reference can fail in several resolve-from groups; it is reported once
    private readonly HashSet<TemplateReference> _reported = [];

    private void Report(TemplateErrorType errorType, TemplateReference reference) {
        if (_reported.Add(reference)) {
            _errorListener.CompileTimeError(
                errorType, reference.Token.TokenSource.SourceName, reference.Token, null, reference.Name!);
        }
    }

}
