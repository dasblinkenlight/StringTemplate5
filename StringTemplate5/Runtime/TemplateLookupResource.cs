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
    }

    protected override Stream? LookUpStream(string templateName) =>
       _assembly.GetManifestResourceStream(Regex.Replace($"{_root}{templateName}", "[/.]+", "."));

    protected override string GetFullPath(string lookupKey) => Path.Combine(_root, lookupKey);

    protected override IEnumerable<string>? GetTemplatesInGroup(string groupName) {
        var dirPrefix = $"{_root}{groupName}.";
        var matchingResources = _assembly
            .GetManifestResourceNames()
            .Where(a => a.StartsWith(dirPrefix) && a.EndsWith($".{TemplateExtension}")).ToList();
        if (matchingResources.Count == 0) {
            return null;
        }
        return matchingResources.Select(r => ToTemplateKey(r[dirPrefix.Length..], groupName));
    }

    private static string ToTemplateKey(string resourceName, string groupName) {
        List<string> parts = [groupName];
        parts.AddRange(resourceName.Split('.').Where(s => !string.IsNullOrEmpty(s)));
        if (parts.Last() == TemplateExtension) {
            parts.RemoveAt(parts.Count - 1);
        }
        return $"{Path.Combine(parts.ToArray())}.{TemplateExtension}";
    }

}
