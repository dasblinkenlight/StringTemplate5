namespace StringTemplate5;

// Configures how values of different types are rendered
public interface ITemplateRendererBuilder {

    // Adds the adaptor that finds the properties of objects of the type, and of types derived from it.
    // It replaces an adaptor added for the same type before, a built-in one included.
    ITemplateRendererBuilder AddModelAdaptor(Type type, ModelAdaptorDelegate adaptor);

    // Adds the renderer that writes objects of the type, and of types derived from it.
    // It replaces a renderer added for the same type before.
    ITemplateRendererBuilder AddAttributeRenderer(Type type, AttributeRendererDelegate renderer);

    // Adds the built-in renderer of dates, for DateTime and DateTimeOffset. Its formats are "short", "long" and
    // "full", the same with "date:" or "time:" in front for the date or the time alone, and .NET format strings.
    ITemplateRendererBuilder AddDateRenderer();

    // Adds the built-in renderer of numbers, for the numeric types of .NET. Its format is a composite format
    // string with the number as its argument, as in "{0:N2}".
    ITemplateRendererBuilder AddNumberRenderer();

    // Adds the built-in renderer of strings. Its formats are "upper", "lower", "cap", "url-encode" and
    // "xml-encode", and composite format strings with the string as their argument.
    ITemplateRendererBuilder AddStringRenderer();

    // Changes the options that renderers are built with; each call changes them further
    ITemplateRendererBuilder Configure(Action<TemplateRendererOptions> configure);

    // Builds a renderer of what has been added and configured so far;
    // adding or configuring more afterward changes no renderer built before
    ITemplateRenderer Build();

}
