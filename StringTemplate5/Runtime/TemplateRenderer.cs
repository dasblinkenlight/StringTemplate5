using System;
using System.IO;

namespace StringTemplate5.Runtime;

// Each render runs in a context of its own. The registries of adaptors and renderers are the renderer's own,
// and nothing adds to them; a render only fills their caches, which can be filled by several renders at once.
internal sealed class TemplateRenderer : ITemplateRenderer {

    private readonly TypeRegistry<ModelAdaptorDelegate> _adaptors;

    private readonly TypeRegistry<AttributeRendererDelegate> _renderers;

    private readonly TemplateRendererOptions _options;

    public TemplateRenderer(
        TypeRegistry<ModelAdaptorDelegate> adaptors,
        TypeRegistry<AttributeRendererDelegate> renderers,
        TemplateRendererOptions options
    ) {
        _adaptors = adaptors;
        _renderers = renderers;
        _options = options;
    }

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
            new AutoIndentWritingController(_options.NewLine, _options.LineWidth),
            errorListener ?? (collector = new CollectingErrorListener()),
            adaptorLookup: _adaptors.TryGetValue,
            rendererLookup: _renderers.TryGetValue,
            templateLookup: templateInfo.ResolveFrom.RootLookup,
            variableLookup: data.TryGetValue,
            culture: _options.Culture,
            newLine: _options.NewLine,
            outputResolver: outputResolver,
            maxTemplateDepth: _options.MaxTemplateDepth);
        StringWriter? buffer = null; // when we collect errors, we also buffer the output
        context.RunTopLevelTemplate(templateInfo, collector == null ? output : (buffer = new StringWriter()));
        if (collector is { HasErrors: true }) {
            throw new TemplateException("rendering", collector.Errors);
        }
        if (buffer != null) {
            output.Write(buffer.ToString());
        }
    }

}
