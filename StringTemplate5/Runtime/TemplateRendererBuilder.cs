namespace StringTemplate5.Runtime;

internal sealed class TemplateRendererBuilder : ITemplateRendererBuilder {

    public ITemplateRenderer Build() => new TemplateRenderer();

}
