using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace StringTemplate5.Runtime;

internal sealed class FileSystemTemplateSource : ITemplateSource {

    private readonly string _root;

    public FileSystemTemplateSource(string root) {
        if (!Directory.Exists(root)) {
            throw new ArgumentException($"Directory {root} must exist", nameof(root));
        }
        _root = root;
    }

    public TextReader? OpenItem(string path) {
        try {
            return new StreamReader(File.OpenRead(ToFullPath(path)));
        } catch (IOException) {
            return null;
        }
    }

    // Each list is read from the disk when it is enumerated
    public TemplateSourceFolder? ListFolder(string folder) {
        var fullPath = ToFullPath(folder);
        if (!Directory.Exists(fullPath)) {
            return null;
        }
        return new TemplateSourceFolder(
            Directory.EnumerateFiles(fullPath).Select(file => SourcePath.Join(folder, Path.GetFileName(file))),
            Directory.EnumerateDirectories(fullPath).Select(directory => SourcePath.Join(folder, Path.GetFileName(directory))));
    }

    public string DescribeItem(string path) => ToFullPath(path);

    // the path under the root, with the separators of the platform
    private string ToFullPath(string path) =>
        Path.Combine([_root, ..path.Split('/', StringSplitOptions.RemoveEmptyEntries)]);

}
