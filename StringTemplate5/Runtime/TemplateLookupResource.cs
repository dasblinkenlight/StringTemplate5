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
        var dirPrefix = GetResourcePrefix(groupName);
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

    // A resource in a subgroup has the name of the subgroup between the prefix of the group
    // and the name and extension of the item
    protected internal override IEnumerable<string> GetSubgroupNames(string groupName) {
        var dirPrefix = GetResourcePrefix(groupName);
        return _assembly
            .GetManifestResourceNames()
            .Where(a => a.StartsWith(dirPrefix))
            .Select(a => a[dirPrefix.Length..].Split('.'))
            .Where(parts => parts.Length > 2)
            .Select(parts => $"{groupName}/{parts[0]}".TrimStart('/'))
            .Distinct();
    }

    // resource names separate folders with dots, group names separate them with slashes
    private string GetResourcePrefix(string groupName) {
        var dirPath = groupName.Replace('/', '.').Trim('.');
        return dirPath.Length != 0 ? $"{_root}{dirPath}." : _root;
    }

    private static string ToItemKey(string resourceName, string groupName, string extension) {
        List<string> parts = [groupName];
        parts.AddRange(resourceName.Split('.').Where(s => !string.IsNullOrEmpty(s)));
        if (parts.Last() == extension) {
            parts.RemoveAt(parts.Count - 1);
        }
        return $"{Path.Combine(parts.ToArray())}.{extension}";
    }

    private static bool IsMatchingItem(string item, string prefix, string extension) =>
        item.EndsWith(extension) && item[prefix.Length..^extension.Length].IndexOf('.') < 0;

}
