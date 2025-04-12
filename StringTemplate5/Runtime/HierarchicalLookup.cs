using System.Collections.Generic;
using System.IO;
using System.Threading;
using StringTemplate5.Compiler;

namespace StringTemplate5.Runtime;

public abstract class HierarchicalLookup : DirectTemplateLookup {

    private const string DictionaryExtension = "std";

    private const string GroupExtension = "stg";

    protected const string TemplateExtension = "st";

    private readonly ITemplateErrorListener _errorListener;

    // logical name used by string templates referencing this root
    private readonly string _logicalName;

    protected HierarchicalLookup(string logicalName, ITemplateErrorListener errorListener) {
        _logicalName = logicalName.Length != 0 ? $"{logicalName}/" : logicalName;
        _errorListener = errorListener;
    }

    private readonly ReaderWriterLockSlim _cacheLock = new(LockRecursionPolicy.NoRecursion);

    private readonly Dictionary<string,ITemplate?> _cacheTemplate = new ();

    private readonly Dictionary<string,ITemplateGroup?> _cacheGroup = new ();

    private readonly Dictionary<string,ITemplateDictionary?> _cacheDict = new ();

    protected abstract Stream? LookUpStream(string templateName);

    protected abstract IEnumerable<string>? GetTemplatesInGroup(string templateName);

    protected abstract string GetFullPath(string lookupKey);

    // FindTemplate follows the Template Method pattern by relying on
    // LookupTemplateOrGroup to find the actual resource stream.
    // The rest of the implementation remains the same:
    // - caching of ITemplate, both positive and negative,
    // - caching of ITemplateGroup if applicable,
    // - parsing of the template group from Stream, if applicable
    // - parsing of the template from Stream, if applicable
    public override ITemplate? FindTemplate(string name, ITemplateLookup rootLookup) {
        if (!name.StartsWith(_logicalName)) {
            return null;
        }
        var lookupKeyBase = name[_logicalName.Length..];
        if (lookupKeyBase.Length == 0) {
            return null;
        }
        if (lookupKeyBase[0] != '/') {
            lookupKeyBase = "/" + lookupKeyBase;
        }
        var lookupKey = $"{lookupKeyBase}.{TemplateExtension}";
        var lastSeparatorIndex = lookupKeyBase.LastIndexOf('/');
        string? lookupGroupKey = null;
        string? groupTemplateName = null;
        ITemplateGroup? group;
        if (lastSeparatorIndex > 0 && lastSeparatorIndex != lookupKeyBase.Length) {
            lookupGroupKey = $"{lookupKeyBase[..lastSeparatorIndex]}.{GroupExtension}";
            groupTemplateName = lookupKeyBase[(lastSeparatorIndex+1)..];
        }
        _cacheLock.EnterReadLock();
        try {
            if (_cacheTemplate.TryGetValue(lookupKeyBase, out var cached)) {
                return cached;
            }
            group = lookupGroupKey != null ? _cacheGroup.GetValueOrDefault(lookupGroupKey) : null;
        } finally {
            _cacheLock.ExitReadLock();
        }
        ITemplate? res = null;
        var saveGroup = false;
        // Group files are considered ahead of directories with template files
        if (groupTemplateName != null) {
            if (group == null && lookupGroupKey != null) {
                using var groupStream = LookUpStream(lookupGroupKey);
                if (groupStream != null) {
                    group = ReadGroupFromStream(groupStream, GetFullPath(lookupGroupKey), rootLookup);
                    saveGroup = true;
                }
            }
            if (group != null) {
                res = group.FindTemplate(groupTemplateName);
            }
        }
        // If we didn't find a group file, look for an individual template
        if (group == null) {
            using var templateStream = LookUpStream(lookupKey);
            if (templateStream != null) {
                res = ReadTemplateFromStream(templateStream, GetFullPath(lookupKey), rootLookup);
                // The name inside the definition must match the file name
                if (res != null && res.Name != lookupKeyBase[(lastSeparatorIndex+1)..]) {
                    _errorListener.CompileTimeError(
                        TemplateErrorType.MismatchedTemplateName, "", null, null, lookupKey, res.Name);
                    res = null;
                }
            }
        }
        _cacheLock.EnterWriteLock();
        try {
            _cacheTemplate.TryAdd(lookupKeyBase, res);
            if (saveGroup) {
                _cacheGroup.TryAdd(lookupGroupKey!, group);
            }
        } finally {
            _cacheLock.ExitWriteLock();
        }
        return res;
    }

    public override ITemplateDictionary? FindDictionary(string name) {
        if (!name.StartsWith(_logicalName)) {
            return null;
        }
        var lookupDictKey = name[_logicalName.Length..];
        if (lookupDictKey.Length == 0) {
            return null;
        }
        if (!name.EndsWith($".{GroupExtension}")) {
            lookupDictKey = $"{lookupDictKey}.{DictionaryExtension}";
        }
        ITemplateDictionary? res;
        _cacheLock.EnterReadLock();
        try {
            if (_cacheDict.TryGetValue(lookupDictKey, out res)) {
                return res;
            }
        } finally {
            _cacheLock.ExitReadLock();
        }
        using var groupStream = LookUpStream(lookupDictKey);
        if (groupStream != null) {
            res = ReadDictionaryFromStream(groupStream, GetFullPath(lookupDictKey));
        }
        _cacheLock.EnterWriteLock();
        try {
            _cacheDict.TryAdd(lookupDictKey, res);
        } finally {
            _cacheLock.ExitWriteLock();
        }
        return res;
    }

    public override ITemplateGroup? FindGroup(string name, ITemplateLookup rootLookup) {
        if (!name.StartsWith(_logicalName)) {
            return null;
        }
        var lookupGroupKey = name[_logicalName.Length..];
        if (lookupGroupKey.Length == 0) {
            return null;
        }
        if (!name.EndsWith($".{GroupExtension}")) {
            lookupGroupKey = $"{lookupGroupKey}.{GroupExtension}";
        }
        ITemplateGroup? res;
        _cacheLock.EnterReadLock();
        try {
            if (_cacheGroup.TryGetValue(lookupGroupKey, out res)) {
                return res;
            }
        } finally {
            _cacheLock.ExitReadLock();
        }
        using var groupStream = LookUpStream(lookupGroupKey);
        if (groupStream != null) {
            res = ReadGroupFromStream(groupStream, GetFullPath(lookupGroupKey), rootLookup);
        } else {
            var templateList = GetTemplatesInGroup(name[_logicalName.Length..]);
            if (templateList != null) {
                var templates = new Dictionary<string,CompiledTemplate>();
                foreach (var templateKey in templateList) {
                    var templateStream = LookUpStream(templateKey);
                    if (templateStream == null) {
                        continue;
                    }
                    var template = ReadTemplateFromStream(templateStream, GetFullPath(templateKey), rootLookup);
                    if (template == null) {
                        continue;
                    }
                    var expectedName = Path.GetFileNameWithoutExtension(templateKey);
                    if (expectedName != template.Name) {
                        continue;
                    }
                    var templateFullName = templateKey[name.Length..^(TemplateExtension.Length + 1)];
                    if (templateFullName.StartsWith('/')) {
                        templateFullName = templateFullName[1..];
                    }
                    templates.Add(templateFullName, template);
                }
                if (templates.Count != 0) {
                    res = new TemplateGroup(templates, new Dictionary<string,TemplateDictionary>());
                }
            }
        }
        _cacheLock.EnterWriteLock();
        try {
            _cacheGroup.TryAdd(lookupGroupKey, res);
        } finally {
            _cacheLock.ExitWriteLock();
        }
        return res;
    }

    private void ResolveImports(ITemplateGroup group, IEnumerable<string> importNames, ITemplateLookup rootLookup) {
        foreach (var importName in importNames) {
            var import = rootLookup.FindGroup(importName);
            if (import == null) {
                _errorListener.CompileTimeError(TemplateErrorType.CantImport, _logicalName, null, null, importName);
                continue;
            }
            group.ImportTemplates(import);
        }
    }

    private ITemplateGroup ReadGroupFromStream(Stream groupStream, string sourceName, ITemplateLookup rootLookup) {
        using var reader = new StreamReader(groupStream);
        var (res, imports) = TemplateGroupReader.ReadGroup(reader, sourceName, _errorListener);
        ResolveImports(res, imports, rootLookup);
        return res;
    }

    private CompiledTemplate? ReadTemplateFromStream(Stream templateStream, string sourceName, ITemplateLookup rootLookup) {
        using var reader = new StreamReader(templateStream);
        var res = TemplateGroupReader.ReadTemplate(reader, sourceName, _errorListener);
        if (res == null) {
            return null;
        }
        res.NativeLookup = rootLookup;
        return res;
    }

    private TemplateDictionary? ReadDictionaryFromStream(Stream dictStream, string sourceName) {
        using var reader = new StreamReader(dictStream);
        return TemplateGroupReader.ReadDictionary(reader, sourceName, _errorListener);
    }

}
