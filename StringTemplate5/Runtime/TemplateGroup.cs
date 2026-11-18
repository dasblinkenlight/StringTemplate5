using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using StringTemplate5.Compiler;

namespace StringTemplate5.Runtime;

internal partial class TemplateGroup : ITemplateGroup {

    private const string RegionPrefix = "/region__";

    public static TemplateGroup InvariantGroup { get; } = new ImmutableGroup();

    private readonly IList<TemplateGroup> _imported = [];

    internal IEnumerable<string> TemplateNames => _templates.Keys;

    // the group's own templates and dictionaries
    internal IReadOnlyDictionary<string,CompiledTemplate> Templates => _templates;

    internal IReadOnlyDictionary<string,TemplateDictionary> Dictionaries => _dictionaries;

    // true if this group imports the other one, directly or through its imports
    internal bool Imports(TemplateGroup other) => Imports(other, []);

    private bool Imports(TemplateGroup other, HashSet<TemplateGroup> seen) =>
        seen.Add(this) && _imported.Any(group => group == other || group.Imports(other, seen));

    internal ICompiledTemplateLookup? RootLookup { get; init; }

    internal string? MyLocation { get; init; }

    // names of the group's own templates and dictionaries that are marked public
    internal IReadOnlySet<string> PublicTemplates { get; init; } = ImmutableHashSet<string>.Empty;

    internal IReadOnlySet<string> PublicDictionaries { get; init; } = ImmutableHashSet<string>.Empty;

    // a group that marks nothing public keeps all its names public
    internal bool HasPublicNames => PublicTemplates.Count != 0 || PublicDictionaries.Count != 0;

    // code outside the templates is told nothing about the names it uses: it learns only whether it can use them
    private static readonly ITemplateErrorListener SilentListener = new DefaultTemplateErrorListener();

    // Reports the use of a name that is not public, and tells whether the name can be used anyway
    private delegate bool NotPublicNameHandler(ITemplateErrorListener listener, TemplateErrorType errorType, string path);

    private static readonly NotPublicNameHandler WarnAndAllow = (listener, errorType, path) => {
        listener.RuntimeWarning(errorType, path);
        return true;
    };

    private static readonly NotPublicNameHandler ReportErrorAndRefuse = (listener, errorType, path) => {
        listener.RuntimeError(errorType, null, path);
        return false;
    };

    // the use of a name that is not public is a warning, until the lookup that holds the group is frozen
    private volatile NotPublicNameHandler _notPublicNameHandler = WarnAndAllow;

    internal void Freeze() => _notPublicNameHandler = ReportErrorAndRefuse;

    // Code outside the templates, such as the application that renders them, can use every name of a group
    // that marks nothing public, and the public names of any other group; the other names too, until the lookup
    // that holds the group is frozen. Nothing is reported either way.
    private bool AllowsPublicUse(IReadOnlySet<string> publicNames, string path, TemplateErrorType errorType) =>
        !HasPublicNames ||
        publicNames.Contains(path[(path.LastIndexOf('/') + 1)..]) ||
        _notPublicNameHandler(SilentListener, errorType, path);

    // A template running in another group can use a template of this group that it has found by a path
    // if the template is public, or if that group imports this one; the group itself can use all its templates.
    internal bool AllowsUseFrom(TemplateGroup from, string path, ITemplateErrorListener listener) =>
        !HasPublicNames ||
        PublicTemplates.Contains(path[(path.LastIndexOf('/') + 1)..]) ||
        from == this ||
        from.Imports(this) ||
        _notPublicNameHandler(listener, TemplateErrorType.TemplateNotPublic, path);

    // The template found by its full name from outside the templates, if it can be used there
    internal static CompiledTemplateInfo? AsPublicTemplate(CompiledTemplateInfo? template, string name) {
        if (template == null) {
            return null;
        }
        var group = template.ResolveFrom;
        return group.AllowsPublicUse(group.PublicTemplates, name, TemplateErrorType.TemplateNotPublic) ?
            template :
            null;
    }

    // The dictionary found by its full name from outside the templates, if it can be used there. The group of the
    // dictionary's folder decides, once it is at hand: it is for every dictionary of a frozen lookup.
    internal static TemplateDictionary? AsPublicDictionary(TemplateDictionaryInfo? dictionary, string name) {
        if (dictionary == null) {
            return null;
        }
        if (!dictionary.Group.IsValueCreated) {
            return dictionary.Dictionary;
        }
        var group = dictionary.Group.Value;
        return group.AllowsPublicUse(group.PublicDictionaries, name, TemplateErrorType.DictionaryNotPublic) ?
            dictionary.Dictionary :
            null;
    }

    // A template of this group, or one that a path leads to in another group, which then decides
    private CompiledTemplateInfo? FindPublicTemplate(string name) {
        if (FindTemplateInfo(name) is not { } template) {
            return null;
        }
        var group = FindGroupOfLookedUpTemplate(name) ?? this;
        return group.AllowsPublicUse(group.PublicTemplates, name, TemplateErrorType.TemplateNotPublic) ?
            template :
            null;
    }

    // A dictionary of this group, or one found by its full name
    private TemplateDictionary? FindPublicDictionary(string name) {
        if (!_dictionaries.TryGetValue(name, out var own)) {
            return AsPublicDictionary(RootLookup?.FindDictionaryInfo(name), name);
        }
        return AllowsPublicUse(PublicDictionaries, name, TemplateErrorType.DictionaryNotPublic) ? own : null;
    }

    public string Description {
        get {
            StringBuilder res = new();
            foreach (var kvp in _templates) {
                var name = kvp.Key;
                var slash = name.LastIndexOf('/');
                name = name.Substring(slash + 1, name.Length - slash - 1);
                res.Append(name);
                res.Append('(');
                res.AppendJoin(",", kvp.Value.Parameters.Select(p => p.ToString()));
                res.AppendLine(") ::= <<");
                res.AppendLine(kvp.Value.Description);
                res.AppendLine(">>");
            }
            return res.ToString();
        }
    }

    public static bool IsRegionName(string name) => name.StartsWith(RegionPrefix);

    private readonly IReadOnlyDictionary<string,CompiledTemplate> _templates;

    private readonly IReadOnlyDictionary<string,TemplateDictionary> _dictionaries;

    private TemplateGroup() {
        _templates = ImmutableDictionary<string,CompiledTemplate>.Empty;
        _dictionaries = ImmutableDictionary<string,TemplateDictionary>.Empty;
    }

    public TemplateGroup(
        Dictionary<string,CompiledTemplate> templates,
        Dictionary<string,TemplateDictionary> dictionaries) {
        _dictionaries = dictionaries;
        _templates = templates;
    }

    // Returns a template instance that resolves names from this group,
    // even when the template itself was defined in an imported group.
    public bool TryGetTemplate(string name, [MaybeNullWhen(returnValue: false)] out ITemplate template) {
        if (FindPublicTemplate(name) is not { } res) {
            template = null;
            return false;
        }
        template = res;
        return true;
    }

    public bool TryGetDictionary(string name, [MaybeNullWhen(returnValue: false)] out ITemplateDictionary dictionary) {
        if (FindPublicDictionary(name) is not { } res) {
            dictionary = null;
            return false;
        }
        dictionary = res;
        return true;
    }

    internal virtual void ImportTemplatesInGroup(TemplateGroup group) =>
        _imported.Add(group);

    public ITemplate? FindTemplate(string name) => FindPublicTemplate(name);

    // Finds a template by name, binding it to the group where it is defined
    // and to this group as the place where the names it calls are resolved.
    internal CompiledTemplateInfo? FindTemplateInfo(string name) {
        // the group's own templates, eagerly loaded or found through the root lookup,
        // take precedence over imported templates
        var res = _templates.GetValueOrDefault(name) ?? LookUpTemplate(name);
        if (res != null) {
            return new CompiledTemplateInfo(res, this, this);
        }
        return TryLookUpImportedTemplate(name, out res, out var definedIn) ?
            new CompiledTemplateInfo(res, definedIn, this) :
            null;
    }

    // Templates found through the root lookup count as defined in this group.
    private CompiledTemplate? LookUpTemplate(string name) =>
        RootLookup?.FindTemplateInfo($"{MyLocation}/{name}")?.Template;

    public ITemplateDictionary? FindDictionary(string name) => FindPublicDictionary(name);

    // The dictionary that the templates running in this group find by the name
    internal TemplateDictionary? FindTemplateDictionary(string name) =>
        _dictionaries.GetValueOrDefault(name) ?? RootLookup?.FindDictionaryInfo(name)?.Dictionary;

    // A dictionary this group finds, with the group it belongs to:
    // this group, or the group of a dictionary found through the root lookup by its full name
    internal TemplateDictionaryInfo? FindDictionaryInfo(string name) =>
        _dictionaries.TryGetValue(name, out var own) ?
            new TemplateDictionaryInfo(own, new Lazy<TemplateGroup>(this)) :
            RootLookup?.FindDictionaryInfo(name);

    // The group that holds a template this group reaches through the root lookup, by a path from its location
    internal TemplateGroup? FindGroupOfLookedUpTemplate(string name) =>
        _templates.ContainsKey(name) ? null : RootLookup?.FindTemplateInfo($"{MyLocation}/{name}")?.ResolveFrom;

    public ITemplateGroup? FindGroup(string name) => RootLookup?.FindTemplateGroup(name);

    internal bool TryLookUpImportedTemplate(
        string name,
        [MaybeNullWhen(returnValue: false)] out CompiledTemplate template,
        [MaybeNullWhen(returnValue: false)] out TemplateGroup definedIn
    ) {
        if (LookUpTemplateSafe(name, []) is var (res, group)) {
            template = res;
            definedIn = group;
            return true;
        }
        template = null;
        definedIn = null;
        return false;
    }

    private (CompiledTemplate Template, TemplateGroup DefinedIn)? LookUpTemplateSafe(
        string name,
        HashSet<TemplateGroup> excluded
    ) {
        if (!excluded.Add(this)) {
            return null;
        }
        foreach (var group in _imported) {
            // an imported group's own templates take precedence over its imports
            var res = group._templates.GetValueOrDefault(name) ?? group.LookUpTemplate(name);
            if (res != null) {
                return (res, group);
            }
            var nested = group.LookUpTemplateSafe(name, excluded);
            if (nested != null) {
                return nested;
            }
        }
        return null;
    }

    public static string MangledRegionName(string enclosingTemplateName, string name) =>
        $"{RegionPrefix}/{enclosingTemplateName}__{name}";

    [GeneratedRegex(RegionPrefix + "/?(?<enclosingTemplate>(?:[^_]|_[^_])+)__(?<name>.+)")]
    private static partial Regex UnmangleRegionRegex();

    public static bool UnmangledRegionName(
        string mangled,
        [MaybeNullWhen(returnValue:false)] out string enclosingTemplateName,
        [MaybeNullWhen(returnValue:false)] out string regionName) {
        var match = UnmangleRegionRegex().Match(mangled);
        if (!match.Success) {
            enclosingTemplateName = null;
            regionName = null;
            return false;
        }
        enclosingTemplateName = match.Groups["enclosingTemplate"].Value;
        regionName = match.Groups["name"].Value;
        return true;
    }

    private sealed class ImmutableGroup : TemplateGroup {
        internal override void ImportTemplatesInGroup(TemplateGroup _) {
            throw new InvalidOperationException("Attempting to add an imported template to immutable group.");
        }
    }

}
