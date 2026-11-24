namespace StringTemplate5;

// Renders templates of any library; it is immutable, and can be shared between threads
public interface ITemplateRenderer {

    // Renders the template with the data into the output, writing it as the templates run. What the render
    // reports goes to the listener, and the output is written despite errors. The output resolver opens
    // the outputs that the output option names.
    void Render(
        ITemplate template,
        IRuntimeVariables data,
        TextWriter output,
        ITemplateErrorListener errorListener,
        OutputResolverDelegate? outputResolver = null);

}
