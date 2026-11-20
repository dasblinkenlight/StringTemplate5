namespace StringTemplate5;

public static class TemplateRendererBuilderExtensions {

    public static ITemplateRendererBuilder AddModelAdaptor<T>(
        this ITemplateRendererBuilder builder,
        ModelAdaptorDelegate adaptor
    ) => builder.AddModelAdaptor(typeof(T), adaptor);

    public static ITemplateRendererBuilder AddAttributeRenderer<T>(
        this ITemplateRendererBuilder builder,
        AttributeRendererDelegate renderer
    ) => builder.AddAttributeRenderer(typeof(T), renderer);

}
