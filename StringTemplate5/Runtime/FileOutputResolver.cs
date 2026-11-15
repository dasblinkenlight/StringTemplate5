using System;
using System.IO;

namespace StringTemplate5.Runtime;

// Its Open method is the output resolver.
internal sealed class FileOutputResolver {

    private readonly string _root;

    public FileOutputResolver(string root) {
        _root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(root));
    }

    public TextWriter Open(string name, bool append) {
        var path = Path.GetFullPath(Path.Combine(_root, name));
        if (!path.StartsWith(_root + Path.DirectorySeparatorChar, StringComparison.Ordinal)) {
            throw new IOException($"The output '{name}' is outside the folder that outputs are written to.");
        }
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        // the file is not shared while it is written, so writing to it from inside its own text is an error
        var mode = append ? FileMode.Append : FileMode.Create;
        return new StreamWriter(new FileStream(path, mode, FileAccess.Write, FileShare.None));
    }

}
