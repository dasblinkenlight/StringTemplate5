using System.Collections.Immutable;
using StringTemplate5;
using StringTemplate5.Compiler;
using StringTemplate5.Runtime;

namespace Test_StringTemplate5;

internal static class Utilities {

    public static IEnumerable<string> GetTemplateNames(this ITemplateGroup group) {
        if (group is not TemplateGroup tg) {
            return ImmutableArray<string>.Empty;
        }
        return tg.TemplateNames;
    }

    public static TemplateRuntimeContext WithTemplates(
        this TemplateRuntimeContext context,
        params (string name, string template, string[] paramNames)[] other) {
        context.TemplateLookup = new DictionaryTemplateLookup(other.ToDictionary(
            t => t.name,
            t => TemplateCompiler.Compile(
                t.template,
                t.name,
                t.name,
                context.ErrorListener,
                parameters:t.paramNames.Select((name, index) => new FormalParameter(name, index)).ToArray())));
        return context;
    }

    private sealed class DictionaryTemplateLookup : ITemplateLookup {
        private readonly Dictionary<string,CompiledTemplate> _templates;
        public DictionaryTemplateLookup(Dictionary<string, CompiledTemplate> templates) {
            _templates = templates;
        }
        public ITemplateDictionary FindDictionary(string name) {
            throw new NotImplementedException("Test class does not support inlined dictionaries");
        }
        public ITemplateGroup? FindGroup(string name) {
            throw new NotImplementedException("Test class does not support inlined groups");
        }
        public ITemplate? FindTemplate(string name) => _templates.GetValueOrDefault(name);
    }

}
