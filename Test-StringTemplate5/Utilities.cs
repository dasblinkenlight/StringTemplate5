using StringTemplate5;
using StringTemplate5.Compiler;
using StringTemplate5.Runtime;

namespace Test_StringTemplate5;

internal static class Utilities {

    public static void ImportTemplates(this ITemplateGroup group, ITemplateGroup toImport) {
        if (group is not TemplateGroup theGroup || toImport is not TemplateGroup theGroupToImport) {
            throw new InvalidCastException();
        }
        theGroup.ImportTemplates(theGroupToImport);
    }

    public static TemplateRuntimeContext WithTemplates(
        this TemplateRuntimeContext context,
        params (string name, string template, string[] paramNames)[] other) {
        context.TemplateLookup = other.ToDictionary(
            t => t.name,
            t => TemplateCompiler.Compile(
                t.template,
                t.name,
                t.name,
                context.ErrorListener,
                parameters:t.paramNames.Select((name, index) => new FormalParameter(name, index)).ToArray()));
        return context;
    }

    public static TemplateRuntimeContext WithTemplatesInGroup(
        this TemplateRuntimeContext context,
        ITemplateGroup group) {
        if (group is TemplateGroup templateGroup) {
            context.TemplateLookup = new Dictionary<string, CompiledTemplate>(templateGroup._templates);
        }
        return context;
    }

    public static TemplateRuntimeContext WithAttributes(
        this TemplateRuntimeContext context,
        params (string Attr, object? Val)[] attr) {
        foreach (var (name, val) in attr) {
            context.Add(name, val);
        }
        return context;
    }

}
