using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace StringTemplate5.Runtime;

internal partial class TemplateGroup : ITemplateGroup {

    private const string RegionPrefix = "/region__";

    public static TemplateGroup InvariantGroup { get; } = new ImmutableGroup();

    private readonly IList<TemplateGroup> _imported = [];

    internal IEnumerable<string> TemplateNames => _templates.Keys;

    // the group's own templates and dictionaries
    internal IReadOnlyDictionary<string,CompiledTemplate> Templates => _templates;

    internal IReadOnlyDictionary<string,TemplateDictionary> Dictionaries => _dictionaries;

    internal IEnumerable<TemplateGroup> ImportedGroups => _imported;

    internal ICompiledTemplateLookup? RootLookup { get; init; }

    internal string? MyLocation { get; init; }

    // names of the group's own templates and dictionaries that are marked public
    internal IReadOnlySet<string> PublicTemplates { get; init; } = ImmutableHashSet<string>.Empty;

    internal IReadOnlySet<string> PublicDictionaries { get; init; } = ImmutableHashSet<string>.Empty;

    // a group that marks nothing public keeps all its names public
    internal bool HasPublicNames => PublicTemplates.Count != 0 || PublicDictionaries.Count != 0;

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
        if (FindTemplateInfo(name) is not { } res) {
            template = null;
            return false;
        }
        template = res;
        return true;
    }

    public bool TryGetDictionary(string name, [MaybeNullWhen(returnValue: false)] out ITemplateDictionary dictionary) {
        if (_dictionaries.TryGetValue(name, out var res1)) {
            dictionary = res1;
            return true;
        }
        var res = RootLookup?.FindDictionaryInfo(name)?.Dictionary;
        if (res != null) {
            dictionary = res;
            return true;
        }
        dictionary = null;
        return false;
    }

    internal virtual void ImportTemplatesInGroup(TemplateGroup group) =>
        _imported.Add(group);

    public ITemplate? FindTemplate(string name) => FindTemplateInfo(name);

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

    public ITemplateDictionary? FindDictionary(string name) =>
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
        if (LookUpTemplateSafe(name, []) is (var res, var group)) {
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
