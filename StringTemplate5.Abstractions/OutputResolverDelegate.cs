namespace StringTemplate5;

// Opens the output that a template names with the output option, e.g. <header(t); output={<t.name>.h}>,
// for one block of text. The writer is disposed after the text is written.
// If append is false, previous content of the output stream is deleted.
public delegate TextWriter OutputResolverDelegate(string name, bool append);
