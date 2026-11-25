using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;

namespace StringTemplate5.Runtime;

// The resources embedded in an assembly whose names start with a root.
// Resource names use dots '.' to separate folder and item names:
// the item "d1/a.st" under the root becomes "root.d1.a.st".
internal sealed class EmbeddedResourceTemplateSource : ITemplateSource {

    private readonly Assembly _assembly;

    private readonly string _prefix; // root + "."

    public EmbeddedResourceTemplateSource(Assembly assembly, string root) {
        _assembly = assembly;
        _prefix = $"{root}.";
        if (!_assembly.GetManifestResourceNames().Any(name => name.StartsWith(_prefix))) {
            throw new ArgumentException($"Resource root '{_prefix}' must exist.", nameof(root));
        }
    }

    public TextReader? OpenItem(string path) =>
        _assembly.GetManifestResourceStream(DescribeItem(path)) is { } stream ? new StreamReader(stream) : null;

    // A name with no dot left is the extension of an item next to the folder, such as "p.stg" next to "p",
    // so it is neither an item nor a subfolder; a folder with neither does not exist
    public TemplateSourceFolder? ListFolder(string folder) {
        var names = NamesUnder(folder).ToList();
        var items = names
            .Where(name => name.Contains('.') && name.IndexOf('.') == name.LastIndexOf('.'))
            .Select(name => SourcePath.Join(folder, name))
            .ToList();
        var folders = names
            .Select(name => name.Split('.'))
            .Where(parts => parts.Length > 2)
            .Select(parts => SourcePath.Join(folder, parts[0]))
            .Distinct()
            .ToList();
        return items.Count == 0 && folders.Count == 0 ? null : new TemplateSourceFolder(items, folders);
    }

    public string DescribeItem(string path) => Regex.Replace($"{_prefix}{path}", "[/.]+", ".");

    // the names of the resources in a folder and its subfolders, after the folder's prefix
    private IEnumerable<string> NamesUnder(string folder) {
        var folderPrefix = folder.Length != 0 ? $"{_prefix}{folder.Replace('/', '.')}." : _prefix;
        return _assembly.GetManifestResourceNames()
            .Where(name => name.StartsWith(folderPrefix))
            .Select(name => name[folderPrefix.Length..]);
    }

}
