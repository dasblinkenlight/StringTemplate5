using System.Collections.Generic;
using System.IO;

namespace StringTemplate5.Runtime;

// Writes the outputs that templates name into a dictionary, as text by name, each when it is closed.
// Its Open method is the output resolver.
internal sealed class InMemoryOutputResolver {

    private readonly IDictionary<string,string> _outputs;

    public InMemoryOutputResolver(IDictionary<string,string> outputs) {
        _outputs = outputs;
    }

    public TextWriter Open(string name, bool append) => new OutputWriter(_outputs, name, append);

    // A writer whose text goes into the dictionary when it is closed: in place of what the dictionary holds,
    // or after it when the render has written the output before
    private sealed class OutputWriter(IDictionary<string,string> outputs, string name, bool append) : StringWriter {

        protected override void Dispose(bool disposing) {
            outputs.TryGetValue(name, out var previous);
            outputs[name] = (append ? previous : null) + ToString();
            base.Dispose(disposing);
        }

    }

}
