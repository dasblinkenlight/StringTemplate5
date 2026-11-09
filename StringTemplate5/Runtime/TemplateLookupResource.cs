using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;

namespace StringTemplate5.Runtime;

public class TemplateLookupResource : HierarchicalLookup {

    private readonly Assembly _assembly;

    private readonly string _root;

    public TemplateLookupResource(
        string root,
        ITemplateErrorListener errorListener,
        string? logicalName = null,
        Assembly? assembly = null): base(logicalName ?? string.Empty, errorListener) {
        _assembly = assembly ?? Assembly.GetCallingAssembly();
        _root = $"{root}.";
        if (!_assembly.GetManifestResourceNames().Any(a => a.StartsWith(_root))) {
            throw new ArgumentException($"Resource root '{_root}' must exist.", nameof(root));
        }
        FinishInitialization();
    }

    protected override Stream? LookUpStream(string templateName) =>
       _assembly.GetManifestResourceStream(Regex.Replace($"{_root}{templateName}", "[/.]+", "."));

    protected override string GetFullPath(string lookupKey) => Path.Combine(_root, lookupKey);

    protected override IEnumerable<string>? GetItemsInGroup(string groupName, string extension) {
        // resource names separate folders with dots, group names separate them with slashes
        var dirPath = groupName.Replace('/', '.').Trim('.');
        var dirPrefix = dirPath.Length != 0 ? $"{_root}{dirPath}." : _root;
        var matchingResources = _assembly
            .GetManifestResourceNames()
            .Where(a => a.StartsWith(dirPrefix)).ToList();
        if (matchingResources.Count == 0) {
            return null;
        }
        return matchingResources
            .Where(a => IsMatchingItem(a, dirPrefix, $".{extension}"))
            .Select(r => ToItemKey(r[dirPrefix.Length..], groupName, extension));
    }

    private static string ToItemKey(string resourceName, string groupName, string extension) {
        List<string> parts = [groupName];
        parts.AddRange(resourceName.Split('.').Where(s => !string.IsNullOrEmpty(s)));
        if (parts.Last() == extension) {
            parts.RemoveAt(parts.Count - 1);
        }
        return $"{Path.Combine(parts.ToArray())}.{extension}";
    }

    private static bool IsMatchingItem(string item, string prefix, string extension) {
        if (!item.StartsWith(prefix) || !item.EndsWith(extension)) {
            return false;
        }
        return item[prefix.Length..^extension.Length].IndexOf('.') < 0;
    }

}
