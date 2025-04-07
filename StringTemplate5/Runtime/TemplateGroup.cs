using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace StringTemplate5.Runtime;

internal partial class TemplateGroup : ITemplateGroup {

    private const string RegionPrefix = "/region__";

    public static TemplateGroup InvariantGroup { get; } = new ImmutableGroup();

    private readonly IList<ITemplateLookup> _imported = [];

    internal IEnumerable<string> TemplateNames => _templates.Keys;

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
        _templates = new Dictionary<string,CompiledTemplate>();
        _dictionaries = new Dictionary<string,TemplateDictionary>();
    }

    public TemplateGroup(
        Dictionary<string,CompiledTemplate> templates,
        Dictionary<string,TemplateDictionary> dictionaries) {
        _dictionaries = dictionaries;
        _templates = templates;
        foreach (var template in templates.Values) {
            template.Group = this;
            template.NativeLookup = this;
        }
    }

    public virtual void ImportTemplates(ITemplateLookup lookup) {
        _imported.Add(lookup);
    }

    public ITemplate? FindTemplate(string name) {
        var res = _templates.GetValueOrDefault(name);
        if (res != null) {
            return res;
        }
        return TryLookUpImportedTemplate(name, out res) ? res : null;
    }

    public ITemplateDictionary? FindDictionary(string name) => _dictionaries.GetValueOrDefault(name);

    public ITemplateGroup? FindGroup(string _) => null;

    public bool TryLookUpImportedTemplate(string name, [MaybeNullWhen(returnValue: false)] out CompiledTemplate template) {
        foreach (var lookup in _imported) {
            var res = lookup.FindTemplate(name);
            if (res != null) {
                template = (CompiledTemplate)res;
                return true;
            }
        }
        template = null;
        return false;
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
        public override void ImportTemplates(ITemplateLookup _) {
            throw new InvalidOperationException("Attempting to add an imported template to immutable group.");
        }
    }

}
