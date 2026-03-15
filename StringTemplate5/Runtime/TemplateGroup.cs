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

    internal ITemplateLookup? RootLookup { get; init; }

    internal string? MyLocation { get; init; }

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
        foreach (var template in templates.Values) {
            template.NativeGroup = this;
            template.NativeLookup = this;
        }
    }

    public bool TryGetTemplate(string name, [MaybeNullWhen(returnValue: false)] out ITemplate template) {
        if (_templates.TryGetValue(name, out var res1)) {
            template = res1;
            return true;
        }
        if (TryLookUpImportedTemplate(name, out var res2)) {
            template = res2;
            return true;
        }
        var res = LookUpTemplate(name);
        if (res != null) {
            template = res;
            return true;
        }
        template = null;
        return false;
    }

    public bool TryGetDictionary(string name, [MaybeNullWhen(returnValue: false)] out ITemplateDictionary dictionary) {
        if (_dictionaries.TryGetValue(name, out var res1)) {
            dictionary = res1;
            return true;
        }
        var res = RootLookup?.FindDictionary(name);
        if (res != null) {
            dictionary = res;
            return true;
        }
        dictionary = null;
        return false;
    }

    internal virtual void ImportTemplatesInGroup(TemplateGroup group) =>
        _imported.Add(group);

    public ITemplate? FindTemplate(string name) {
        var res = _templates.GetValueOrDefault(name);
        if (res == null) {
            TryLookUpImportedTemplate(name, out res);
        }
        return res ?? LookUpTemplate(name);
    }

    private ITemplate? LookUpTemplate(string name) {
        var res = (CompiledTemplate?)RootLookup?.FindTemplate($"{MyLocation}/{name}");
        if (res != null) {
            res.NativeGroup = this;
        }
        return res;
    }

    public ITemplateDictionary? FindDictionary(string name) =>
        _dictionaries.GetValueOrDefault(name) ?? RootLookup?.FindDictionary(name);

    public ITemplateGroup? FindGroup(string name) => RootLookup?.FindGroup(name);

    public bool TryLookUpImportedTemplate(string name, [MaybeNullWhen(returnValue: false)] out CompiledTemplate template) {
        var res = LookUpTemplateSafe(name, []);
        template = res;
        return res != null;
    }

    private CompiledTemplate? LookUpTemplateSafe(string name, HashSet<TemplateGroup> excluded) {
        if (!excluded.Add(this)) {
            return null;
        }
        foreach (var group in _imported) {
            var res = group._templates.GetValueOrDefault(name) ??
                group.LookUpTemplateSafe(name, excluded);
            if (res != null) {
                return res;
            }
            res = (CompiledTemplate?)group.LookUpTemplate(name);
            if (res != null) {
                return res;
            }
        }
        return null;
    }

    public static string MangledRegionName(string enclosingTemplateName, string name) {
        var optionalSlash = enclosingTemplateName[0] != '/' ? "/" : string.Empty;
        return $"{RegionPrefix}{optionalSlash}{enclosingTemplateName}__{name}";
    }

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
