using System.Collections.Generic;
using System.Linq;
using System.Text;
using StringTemplate5.Runtime;

namespace StringTemplate5.Compiler;

internal class TemplateGroup : ITemplateGroup {

    public static TemplateGroup InvariantGroup { get; } = new ();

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

    internal readonly Dictionary<string,CompiledTemplate> _templates;

    internal readonly Dictionary<string,TemplateDictionary> _dictionaries;

    private TemplateGroup() {
        _templates = new Dictionary<string,CompiledTemplate>();
        _dictionaries = new Dictionary<string,TemplateDictionary>();
    }

    public TemplateGroup(
        Dictionary<string,CompiledTemplate> templates,
        Dictionary<string,TemplateDictionary> dictionaries) {
        _templates = templates;
        _dictionaries = dictionaries;
        foreach (var template in _templates.Values) {
            template.NativeGroup = this;
        }
    }

    public ITemplate? FindTemplate(string name) => _templates.GetValueOrDefault(name);

    public TemplateDictionary? FindDictionary(string name) => _dictionaries.GetValueOrDefault(name);

    public static string MangledRegionName(string enclosingTemplateName, string name) {
        var optionalSlash = enclosingTemplateName[0] != '/' ? "/" : string.Empty;
        return $"/region__{optionalSlash}{enclosingTemplateName}__{name}";
    }

}
