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

}
