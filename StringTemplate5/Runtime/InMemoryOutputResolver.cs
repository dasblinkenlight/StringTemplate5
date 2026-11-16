using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace StringTemplate5.Runtime;

// Keeps the outputs that templates name in memory, as text by name
// Its Open method is the output resolver.
internal sealed class InMemoryOutputResolver {

    private readonly Dictionary<string,StringBuilder> _outputs = new();

    public IReadOnlyDictionary<string,string> Outputs =>
        _outputs.ToDictionary(output => output.Key, output => output.Value.ToString());

    public TextWriter Open(string name, bool append) {
        if (!append) {
            _outputs[name] = new StringBuilder();
        }
        return new StringWriter(_outputs[name]);
    }

}
