using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace StringTemplate5.Runtime;

// Items kept in memory, as text by path. A folder exists when an item is in it or in one of its subfolders;
// the root folder always exists.
internal sealed class InMemoryTemplateSource : ITemplateSource {

    private readonly IReadOnlyDictionary<string,string> _items;

    // The items are copied, so that changing the dictionary afterward changes nothing here
    public InMemoryTemplateSource(IReadOnlyDictionary<string,string> items) {
        _items = items.ToDictionary();
    }

    public TextReader? OpenItem(string path) => _items.TryGetValue(path, out var text) ? new StringReader(text) : null;

    // An item directly in the folder has no '/' after the folder's prefix;
    // an item in a subfolder has the name of the subfolder before its first '/'
    public TemplateSourceFolder? ListFolder(string folder) {
        var prefix = FolderPrefix(folder);
        var rests = _items.Keys.Where(path => path.StartsWith(prefix)).Select(path => path[prefix.Length..]).ToList();
        if (rests.Count == 0 && folder.Length != 0) {
            return null;
        }
        return new TemplateSourceFolder(
            rests.Where(rest => !rest.Contains('/')).Select(rest => SourcePath.Join(folder, rest)),
            rests
                .Where(rest => rest.Contains('/'))
                .Select(rest => SourcePath.Join(folder, rest[..rest.IndexOf('/')]))
                .Distinct());
    }

    public string DescribeItem(string path) => path;

    // what the paths of the items in a folder start with
    private static string FolderPrefix(string folder) => folder.Length == 0 ? string.Empty : $"{folder}/";

}
