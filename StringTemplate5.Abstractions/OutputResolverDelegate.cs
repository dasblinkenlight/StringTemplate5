namespace StringTemplate5;

// Opens the output that a template names with the output option, e.g. <header(t); output={<t.name>.h}>,
// for one piece of text; the writer is disposed after the text is written.
// The output is started anew, unless append is set: then the same rendering has written to it before.
public delegate TextWriter OutputResolverDelegate(string name, bool append);
