namespace StringTemplate5;

// Renders templates of any library; it is immutable, and can be shared between threads
public interface ITemplateRenderer {

    // Renders the template with the data into the output. What the render reports goes to the listener;
    // given none, Render throws a TemplateException once it is done if any of it is an error, by which time
    // the output has been written. The output resolver opens the outputs that the output option names.
    void Render(
        ITemplate template,
        IRuntimeVariables data,
        TextWriter output,
        ITemplateErrorListener? errorListener = null,
        OutputResolverDelegate? outputResolver = null);

}
