namespace StringTemplate5;

// Finds the output that a template names with the output option, e.g. <header(t); output={<t.name>.h}>
public interface ITemplateOutputResolver {
    // Opens the output of the given name for one piece of text; the writer is disposed after the text is written.
    // The output is started anew, unless append is set: then the same rendering has written to it before.
    TextWriter Open(string name, bool append);
}
