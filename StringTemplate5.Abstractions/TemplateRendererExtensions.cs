namespace StringTemplate5;

public static class TemplateRendererExtensions {

    // Renders the template into a string.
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
