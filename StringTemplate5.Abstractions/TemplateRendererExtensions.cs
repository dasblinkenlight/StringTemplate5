namespace StringTemplate5;

public static class TemplateRendererExtensions {

    // Renders the template into a string. Given no listener, it throws if the render reports an error,
    // and the output is lost; a caller who wants the output despite errors passes a listener.
    public static string Render(
        this ITemplateRenderer renderer,
        ITemplate template,
        IRuntimeVariables data,
        ITemplateErrorListener? errorListener = null,
        OutputResolverDelegate? outputResolver = null
    ) {
        using var output = new StringWriter();
        renderer.Render(template, data, output, errorListener, outputResolver);
        return output.ToString();
    }

}
