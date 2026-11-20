namespace StringTemplate5;

// Configures how values of different types are rendered
public interface ITemplateRendererBuilder {

    // Adds the adaptor that finds the properties of objects of the type, and of types derived from it.
    // It replaces an adaptor added for the same type before, a built-in one included.
    ITemplateRendererBuilder AddModelAdaptor(Type type, ModelAdaptorDelegate adaptor);

    // Adds the renderer that writes objects of the type, and of types derived from it.
    // It replaces a renderer added for the same type before.
    ITemplateRendererBuilder AddAttributeRenderer(Type type, AttributeRendererDelegate renderer);

    // Builds a renderer of what has been added so far; adding more afterward changes no renderer built before
    ITemplateRenderer Build();

}
