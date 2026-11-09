using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using StringTemplate5.Compiler;

namespace StringTemplate5.Runtime;

public abstract class HierarchicalLookup : DirectTemplateLookup {

    private const string DictionaryExtension = "std";

    private const string GroupExtension = "stg";

    private const string TemplateExtension = "st";

    private readonly ITemplateErrorListener _errorListener;

    private Lazy<TemplateGroup> _rootGroup = new(TemplateGroup.InvariantGroup);

    // set once templates or groups bound to the root have been handed out
    private volatile bool _used;

    internal override bool HasBeenUsed => _used;

    // logical name used by string templates referencing this root
    private readonly string _logicalName;

    protected HierarchicalLookup(string logicalName, ITemplateErrorListener errorListener) {
        _logicalName = logicalName.Length != 0 ? $"{logicalName}/" : logicalName;
        _errorListener = errorListener;
    }

    private readonly ReaderWriterLockSlim _cacheLock = new(LockRecursionPolicy.NoRecursion);

    private readonly Dictionary<string,CompiledTemplateInfo?> _cacheTemplate = new ();

    private readonly Dictionary<string,TemplateGroup?> _cacheGroup = new ();

    private readonly Dictionary<string,TemplateDictionary?> _cacheDict = new ();

    protected abstract Stream? LookUpStream(string templateName);

    protected abstract IEnumerable<string>? GetItemsInGroup(string groupName, string extension);

    protected abstract string GetFullPath(string lookupKey);

    protected void FinishInitialization() {
        // The root group lives at the root of the physical location, whatever the logical name;
        // it may hold no templates or dictionaries, in which case we fall back on the invariant group.
        // It is read on first use, once the lookup's root is final.
        _rootGroup = new Lazy<TemplateGroup>(() => ReadGroupFromLocation(string.Empty) ?? TemplateGroup.InvariantGroup);
    }

    // FindTemplate follows the Template Method pattern by relying on
    // LookupTemplateOrGroup to find the actual resource stream.
    // The rest of the implementation remains the same:
    // - caching of ITemplate, both positive and negative,
    // - caching of ITemplateGroup if applicable,
    // - parsing of the template group from Stream, if applicable
    // - parsing of the template from Stream, if applicable
    public override ITemplate? FindTemplate(string name) {
        _used = true;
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
        TemplateGroup? group;
        if (lastSeparatorIndex > 0 && lastSeparatorIndex != lookupKeyBase.Length) {
            // group keys have no leading slash, matching the keys FindGroup uses for the same file
            lookupGroupKey = $"{lookupKeyBase[1..lastSeparatorIndex]}.{GroupExtension}";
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
        CompiledTemplateInfo? res = null;
        var saveGroup = false;
        // Group files are considered ahead of directories with template files
        if (groupTemplateName != null) {
            if (group == null && lookupGroupKey != null) {
                using var groupStream = LookUpStream(lookupGroupKey);
                if (groupStream != null) {
                    group = ReadGroupFromStream(groupStream, GetFullPath(lookupGroupKey));
                    saveGroup = true;
                }
            }
            if (group != null) {
                res = group.FindTemplateInfo(groupTemplateName);
            }
        }
        // If we didn't find a group file, look for an individual template
        if (group == null) {
            using var templateStream = LookUpStream(lookupKey);
            if (templateStream != null) {
                var template = ReadTemplateFromStream(templateStream, GetFullPath(lookupKey));
                // The name inside the definition must match the file name
                if (template != null && template.Name != lookupKeyBase[(lastSeparatorIndex+1)..]) {
                    _errorListener.CompileTimeError(
                        TemplateErrorType.MismatchedTemplateName, "", null, null, lookupKey, template.Name);
                    template = null;
                }
                // Standalone templates are defined in the group of their folder and resolve from the root lookup
                res = template != null ?
                    new CompiledTemplateInfo(template, FindFolderGroup(lookupKeyBase, lastSeparatorIndex), Root) :
                    null;
            }
        }
        // When another thread cached the same group file first, take the template from its instance,
        // so that every template of a group file is bound to the one cached group.
        // FindTemplateInfo may call back into this lookup, so it runs outside the lock.
        if (saveGroup) {
            TemplateGroup? cachedGroup;
            _cacheLock.EnterWriteLock();
            try {
                cachedGroup = _cacheGroup.TryAdd(lookupGroupKey!, group) ? group : _cacheGroup[lookupGroupKey!];
            } finally {
                _cacheLock.ExitWriteLock();
            }
            if (!ReferenceEquals(cachedGroup, group)) {
                res = cachedGroup?.FindTemplateInfo(groupTemplateName!);
            }
        }
        // When another thread cached the same template first, return the cached instance
        _cacheLock.EnterWriteLock();
        try {
            if (!_cacheTemplate.TryAdd(lookupKeyBase, res)) {
                res = _cacheTemplate[lookupKeyBase];
            }
        } finally {
            _cacheLock.ExitWriteLock();
        }
        return res;
    }

    // The group of the folder holding a standalone template; templates directly
    // in the root folder, or in folders we cannot read as a group, use the root group
    private TemplateGroup FindFolderGroup(string lookupKeyBase, int lastSeparatorIndex) {
        if (lastSeparatorIndex <= 0) {
            return _rootGroup.Value;
        }
        var folderName = $"{_logicalName}{lookupKeyBase[1..lastSeparatorIndex]}";
        return FindGroup(folderName) as TemplateGroup ?? _rootGroup.Value;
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
        TemplateDictionary? res;
        _cacheLock.EnterReadLock();
        try {
            if (_cacheDict.TryGetValue(lookupDictKey, out res)) {
                return res;
            }
        } finally {
            _cacheLock.ExitReadLock();
        }
        using var dictStream = LookUpStream(lookupDictKey);
        if (dictStream != null) {
            res = ReadDictionaryFromStream(dictStream, GetFullPath(lookupDictKey));
        }
        _cacheLock.EnterWriteLock();
        try {
            // when another thread cached the same dictionary first, return the cached instance
            if (!_cacheDict.TryAdd(lookupDictKey, res)) {
                res = _cacheDict[lookupDictKey];
            }
        } finally {
            _cacheLock.ExitWriteLock();
        }
        return res;
    }

    public override ITemplateGroup? FindGroup(string name) {
        _used = true;
        if (!name.StartsWith(_logicalName)) {
            return null;
        }
        // group keys have no leading slash, matching the keys FindTemplate uses for the same file
        var lookupGroupKey = name[_logicalName.Length..].TrimStart('/');
        if (lookupGroupKey.Length == 0) {
            return null;
        }
        // folder groups are cached under their own key, so FindTemplate never mistakes them for group files
        var lookupFolderKey = $"{lookupGroupKey}/";
        if (!name.EndsWith($".{GroupExtension}")) {
            lookupGroupKey = $"{lookupGroupKey}.{GroupExtension}";
        }
        TemplateGroup? res;
        _cacheLock.EnterReadLock();
        try {
            if (_cacheGroup.TryGetValue(lookupGroupKey, out res) || _cacheGroup.TryGetValue(lookupFolderKey, out res)) {
                return res;
            }
        } finally {
            _cacheLock.ExitReadLock();
        }
        using var groupStream = LookUpStream(lookupGroupKey);
        res = groupStream != null ?
            ReadGroupFromStream(groupStream, GetFullPath(lookupGroupKey)) :
            ReadGroupFromLocation(name[_logicalName.Length..]);
        _cacheLock.EnterWriteLock();
        try {
            // when another thread cached the same group first, return the cached instance
            var cacheKey = groupStream != null ? lookupGroupKey : lookupFolderKey;
            if (!_cacheGroup.TryAdd(cacheKey, res)) {
                res = _cacheGroup[cacheKey];
            }
        } finally {
            _cacheLock.ExitWriteLock();
        }
        return res;
    }

    private void ResolveImports(TemplateGroup group, IEnumerable<string> importNames) {
        foreach (var importName in importNames) {
            var import = importName.EndsWith($".{TemplateExtension}") ?
                ReadSingleTemplateGroup(importName) :
                Root.FindGroup(importName);
            if (import == null) {
                _errorListener.CompileTimeError(TemplateErrorType.CantImport, _logicalName, null, null, importName);
                continue;
            }
            group.ImportTemplatesInGroup((TemplateGroup)import);
        }
    }

    // Importing a single template file imports a group holding just that template.
    // The group's location is the template's folder, so the template can call its siblings.
    private TemplateGroup? ReadSingleTemplateGroup(string importName) {
        var templateName = importName[..^(TemplateExtension.Length + 1)];
        if (Root.FindTemplate(templateName) is not CompiledTemplateInfo templateInfo) {
            return null;
        }
        var separatorIndex = templateName.LastIndexOf('/');
        return new TemplateGroup(
            new Dictionary<string,CompiledTemplate> { [templateInfo.Name] = templateInfo.Template },
            new Dictionary<string,TemplateDictionary>()) {
            RootLookup = Root,
            MyLocation = separatorIndex >= 0 ? templateName[..separatorIndex] : string.Empty
        };
    }

    private TemplateGroup ReadGroupFromStream(Stream groupStream, string sourceName) {
        using var reader = new StreamReader(groupStream);
        var (res, imports) = TemplateGroupReader.ReadGroup(reader, sourceName, _errorListener);
        ResolveImports(res, imports);
        return res;
    }

    private CompiledTemplate? ReadTemplateFromStream(Stream templateStream, string sourceName) {
        using var reader = new StreamReader(templateStream);
        return TemplateGroupReader.ReadTemplate(reader, sourceName, _errorListener);
    }

    private TemplateDictionary? ReadDictionaryFromStream(Stream dictStream, string sourceName) {
        using var reader = new StreamReader(dictStream);
        return TemplateGroupReader.ReadDictionary(reader, sourceName, _errorListener);
    }

    private TemplateGroup? ReadGroupFromLocation(string location) {
        var templateList = GetItemsInGroup(location, TemplateExtension);
        var dictList = GetItemsInGroup(location, DictionaryExtension);
        if (templateList == null && dictList == null) {
            return null;
        }
        var templates = new Dictionary<string,CompiledTemplate>();
        if (templateList != null) {
            foreach (var templateKey in templateList) {
                var templateStream = LookUpStream(templateKey);
                if (templateStream == null) {
                    continue;
                }
                var template = ReadTemplateFromStream(templateStream, GetFullPath(templateKey));
                if (template == null) {
                    continue;
                }
                var expectedName = Path.GetFileNameWithoutExtension(templateKey);
                if (expectedName != template.Name) {
                    continue;
                }
                var templateFullName = templateKey[location.Length..^(TemplateExtension.Length + 1)];
                if (templateFullName.StartsWith('/')) {
                    templateFullName = templateFullName[1..];
                }
                templates.Add(templateFullName, template);
            }
        }
        var dictionaries = new Dictionary<string,TemplateDictionary>();
        if (dictList != null) {
            foreach (var dictKey in dictList) {
                using var dictStream = LookUpStream(dictKey);
                if (dictStream == null) {
                    continue;
                }
                var dict = ReadDictionaryFromStream(dictStream, GetFullPath(dictKey));
                if (dict == null) {
                    continue;
                }
                var dictFullName = dictKey[location.Length..^(DictionaryExtension.Length + 1)];
                if (dictFullName.StartsWith('/')) {
                    dictFullName = dictFullName[1..];
                }
                dictionaries.Add(dictFullName, dict);
            }
        }
        return new TemplateGroup(templates, dictionaries) {
            RootLookup = Root,
            // groups pass names built from their location to the root lookup, which expects logical names
            MyLocation = $"{_logicalName}{location}".TrimEnd('/')
        };
    }

}
