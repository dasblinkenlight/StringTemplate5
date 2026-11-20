using System;
using System.IO;

namespace StringTemplate5.Runtime;

// Its Open method is the output resolver.
internal sealed class FileOutputResolver {

    private readonly string _root;

    // The folder must exist and be writable
    public FileOutputResolver(string root) {
        if (!Directory.Exists(root)) {
            throw new ArgumentException($"Directory {root} must exist", nameof(root));
        }
        _root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(root));
        // creating a file shows that the folder is writable; the file is deleted as it is closed
        using (File.Create(Path.Combine(_root, Path.GetRandomFileName()), 1, FileOptions.DeleteOnClose)) {
        }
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
