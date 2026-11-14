using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace StringTemplate5.Runtime;

public class TemplateLookupFilesystem : HierarchicalLookup {

    // physical location of templates in the file system
    private readonly string _root;

    public TemplateLookupFilesystem(string root, ITemplateErrorListener errorListener, string logicalName):
        base(logicalName, errorListener) {
        if (!Directory.Exists(root)) {
            throw new ArgumentException($"Directory {root} must exist", nameof(root));
        }
        _root = root;
        FinishInitialization();
    }

    protected override Stream? LookUpStream(string templateName) {
        try {
            var parts = new List<string> { _root };
            parts.AddRange(templateName.Split('/').Where(s => !string.IsNullOrEmpty(s)));
            var absName = Path.Combine(parts.ToArray());
            return File.OpenRead(absName);
        } catch (IOException) {
            return null;
        }
    }

    protected override string GetFullPath(string lookupKey) => Path.Combine(_root, lookupKey);

    protected override IEnumerable<string>? GetItemsInGroup(string groupName, string extension) {
        var parts = new List<string> { _root };
        parts.AddRange(groupName.Split('/').Where(s => !string.IsNullOrEmpty(s)));
        var absName = Path.Combine(parts.ToArray());
        if (!Directory.Exists(absName)) {
            return null;
        }
        return Directory
            .EnumerateFiles(absName, $"*.{extension}", SearchOption.TopDirectoryOnly)
            .Select(f => ToTemplateKey(f[absName.Length..], groupName));
    }

    protected internal override IEnumerable<string> GetSubgroupNames(string groupName) {
        var parts = new List<string> { _root };
        parts.AddRange(groupName.Split('/').Where(s => !string.IsNullOrEmpty(s)));
        return Directory
            .EnumerateDirectories(Path.Combine(parts.ToArray()))
            .Select(d => $"{groupName}/{Path.GetFileName(d)}".TrimStart('/'));
    }

    private static string ToTemplateKey(string fileName, string groupName) {
        List<string> parts = [groupName];
        parts.AddRange(fileName.Split('/').Where(s => !string.IsNullOrEmpty(s)));
        return Path.Combine(parts.ToArray());
    }

}
