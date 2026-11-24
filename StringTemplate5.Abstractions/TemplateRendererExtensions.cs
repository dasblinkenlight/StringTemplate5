namespace StringTemplate5;

public static class TemplateRendererExtensions {

    // Renders the template into a string, and throws a TemplateException if the render reports errors.
    // The outputs that the output option names are written as the templates run, so a render that throws
    // may have written some of them.
    public static string Render(
        this ITemplateRenderer renderer,
        ITemplate template,
        IRuntimeVariables data,
        OutputResolverDelegate? outputResolver = null
    ) {
        var collector = new CollectingErrorListener();
        var text = renderer.Render(template, data, collector, outputResolver);
        if (collector.HasErrors) {
            throw new TemplateException("rendering", collector.Errors);
        }
        return text;
    }

    // Renders the template into a string; what the render reports goes to the listener.
    public static string Render(
        this ITemplateRenderer renderer,
        ITemplate template,
        IRuntimeVariables data,
        ITemplateErrorListener errorListener,
        OutputResolverDelegate? outputResolver = null
    ) {
        using var output = new StringWriter();
        renderer.Render(template, data, output, errorListener, outputResolver);
        return output.ToString();
    }

}
