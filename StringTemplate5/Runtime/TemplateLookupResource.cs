using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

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
        _root = root;
        if (!_assembly.GetManifestResourceNames().Any(a => a.StartsWith(_root))) {
            throw new ArgumentException($"Resource root '{_root}' must exist.", nameof(root));
        }
    }

    protected override Stream? LookUpStream(string templateName) =>
        _assembly.GetManifestResourceStream(Path.Combine(_root, templateName).Replace('/', '.'));

    protected override string GetFullPath(string lookupKey) => Path.Combine(_root, lookupKey);

    protected override IEnumerable<string>? GetTemplatesInGroup(string templateName) {
        return null; // TODO:
    }

}
