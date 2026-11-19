using System;
using System.IO;

namespace StringTemplate5.Runtime;

// Each render runs in a context of its own, so the renderer itself holds nothing that a render changes
internal sealed class TemplateRenderer : ITemplateRenderer {

    public void Render(
        ITemplate template,
        IRuntimeVariables data,
        TextWriter output,
        ITemplateErrorListener? errorListener = null,
        OutputResolverDelegate? outputResolver = null
    ) {
        // the runtime knows only the templates that libraries create
        if (template is not CompiledTemplateInfo templateInfo) {
            throw new ArgumentException("The template does not come from a template library.", nameof(template));
        }
        CollectingErrorListener? collector = null;
        // a template calls others by their full names through the library it comes from
        var context = new TemplateRuntimeContext(
            new AutoIndentWritingController(Environment.NewLine),
            errorListener ?? (collector = new CollectingErrorListener()),
            templateLookup: templateInfo.ResolveFrom.RootLookup,
            variableLookup: data.TryGetValue,
            outputResolver: outputResolver);
        output.Write(context.RunTopLevelTemplate(templateInfo));
        if (collector is { HasErrors: true }) {
            throw new TemplateException("rendering", collector.Errors);
        }
    }

}
