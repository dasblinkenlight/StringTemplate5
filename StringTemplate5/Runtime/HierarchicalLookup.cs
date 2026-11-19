using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using StringTemplate5.Compiler;

namespace StringTemplate5.Runtime;

public abstract class HierarchicalLookup : DirectTemplateLookup {

    private const string DictionaryExtension = "std";

    private const string GroupExtension = "stg";

    private const string TemplateExtension = "st";

    private readonly ErrorCountingListener _errorListener;

    private Lazy<TemplateGroup?> _rootGroup = new(TemplateGroup.InvariantGroup);

    // set once templates or groups bound to the root have been handed out
    private volatile bool _used;

    protected override bool HasBeenUsed => _used;

    // How the lookup opens an item of its source and lists the items of a group:
    // by reading the source, until the lookup is frozen; a frozen lookup finds nothing new there
    private volatile Func<string,Stream?> _openStream;

    private volatile Func<string,string,IEnumerable<string>?> _listItems;

    private volatile bool _cacheNegativeLookups = true;

    // logical name used by string templates referencing this root
    private readonly string _logicalName;

    protected HierarchicalLookup(string logicalName, ITemplateErrorListener errorListener) {
        _logicalName = logicalName.Length != 0 ? $"{logicalName}/" : logicalName;
        _errorListener = new ErrorCountingListener(errorListener);
        _openStream = LookUpStream;
        _listItems = GetItemsInGroup;
    }

    private readonly ReaderWriterLockSlim _cacheLock = new(LockRecursionPolicy.NoRecursion);

    private readonly Dictionary<string,CompiledTemplateInfo?> _cacheTemplate = new ();

    // Group files and folders are cached separately: reading a group file always yields a group,
    // while a folder may yield none, which is cached as a negative result.
    private readonly Dictionary<string,TemplateGroup> _cacheGroupFile = new ();

    private readonly Dictionary<string,TemplateGroup?> _cacheFolder = new ();

    private readonly Dictionary<string,TemplateDictionaryInfo?> _cacheDict = new ();

    protected abstract Stream? LookUpStream(string templateName);

    protected abstract IEnumerable<string>? GetItemsInGroup(string groupName, string extension);

    // The names of the groups held directly in a group that exists, e.g. "d1/sub" for "d1";
    // the root group has the empty name
    protected internal abstract IEnumerable<string> GetSubgroupNames(string groupName);

    protected abstract string GetFullPath(string lookupKey);

    protected void FinishInitialization() {
        // The root group lives at the root of the physical location, whatever the logical name.
        // It is read on first use, once the lookup's root is final.
        _rootGroup = new Lazy<TemplateGroup?>(() => ReadGroupFromLocation(string.Empty));
    }

    // FindTemplateInfo follows the Template Method pattern by relying on
    // LookUpStream to find the actual resource stream.
    // The rest of the implementation remains the same:
    // - caching of ITemplate, both positive and negative,
    // - caching of ITemplateGroup if applicable,
    // - parsing of the template group from Stream, if applicable
    // - parsing of the template from Stream, if applicable
    internal override CompiledTemplateInfo? FindTemplateInfo(string name) {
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
            group = lookupGroupKey != null ? _cacheGroupFile.GetValueOrDefault(lookupGroupKey) : null;
        } finally {
            _cacheLock.ExitReadLock();
        }
        CompiledTemplateInfo? res = null;
        // the group file read by this thread, to be cached
        TemplateGroup? readGroup = null;
        // Group files are considered ahead of directories with template files
        if (groupTemplateName != null) {
            if (group == null && lookupGroupKey != null) {
                using var groupStream = _openStream(lookupGroupKey);
                if (groupStream != null) {
                    readGroup = ReadGroupFromStream(groupStream, GetFullPath(lookupGroupKey));
                    group = readGroup;
                }
            }
            if (group != null) {
                res = group.FindTemplateInfo(groupTemplateName);
            }
        }
        // If we didn't find a group file, look for an individual template
        if (group == null) {
            using var templateStream = _openStream(lookupKey);
            if (templateStream != null) {
                var template = ReadTemplateFromStream(templateStream, GetFullPath(lookupKey))?.Template;
                // The name inside the definition must match the file name
                if (template != null && template.Name != lookupKeyBase[(lastSeparatorIndex+1)..]) {
                    _errorListener.CompileTimeError(
                        TemplateErrorType.MismatchedTemplateName, "", null, null, lookupKey, template.Name);
                    template = null;
                }
                // Standalone templates are defined in the group of their folder and resolve names from it
                if (template != null) {
                    var folderGroup = FindFolderGroup(lookupKeyBase, lastSeparatorIndex);
                    res = new CompiledTemplateInfo(template, folderGroup, folderGroup);
                }
            }
        }
        // When another thread cached the same group file first, take the template from its instance,
        // so that every template of a group file is bound to the one cached group.
        // FindTemplateInfo may call back into this lookup, so it runs outside the lock.
        if (readGroup != null) {
            var cachedGroup = AddOrGetCached(_cacheGroupFile, lookupGroupKey!, readGroup);
            if (!ReferenceEquals(cachedGroup, readGroup)) {
                res = cachedGroup.FindTemplateInfo(groupTemplateName!);
            }
        }
        if (res == null && !_cacheNegativeLookups) {
            return res;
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

    // The group of the folder holding a standalone template that has just been read from it;
    // templates directly in the root folder use the root group. A folder that has just yielded
    // a template always reads as a group, so neither lookup below can come back empty.
    private TemplateGroup FindFolderGroup(string lookupKeyBase, int lastSeparatorIndex) {
        if (lastSeparatorIndex <= 0) {
            return _rootGroup.Value!;
        }
        var folderName = $"{_logicalName}{lookupKeyBase[1..lastSeparatorIndex]}";
        return FindTemplateGroup(folderName)!;
    }

    // From here on, the lookup answers from what it has read. The templates and dictionaries kept in their
    // own files are cached under their names first, as they would be when found by name.
    internal override bool StopReadingSource() {
        foreach (var group in LoadAllGroups()) {
            group.Freeze();
        }
        _cacheLock.EnterWriteLock();
        try {
            CacheItemsOfGroup(string.Empty, _rootGroup.Value!);
            foreach (var (folderName, group) in _cacheFolder.Where(folder => folder.Value != null)) {
                CacheItemsOfGroup(folderName, group!);
            }
            _openStream = _ => null;
            _listItems = (_, _) => null;
            _cacheNegativeLookups = false;
        } finally {
            _cacheLock.ExitWriteLock();
        }
        return _errorListener.ErrorCount == 0;
    }

    // Caches the templates and dictionaries of a folder's group under the keys that finding them by name uses;
    // regions are only found through their templates
    private void CacheItemsOfGroup(string folderName, TemplateGroup group) {
        foreach (var (name, template) in group.Templates.Where(t => !TemplateGroup.IsRegionName(t.Key))) {
            _cacheTemplate.TryAdd(
                $"/{folderName}/{name}".Replace("//", "/"), new CompiledTemplateInfo(template, group, group));
        }
        foreach (var (name, dictionary) in group.Dictionaries) {
            // also in place of a dictionary cached when it was found by name, whose group was not at hand
            _cacheDict[$"{folderName}/{name}.{DictionaryExtension}".TrimStart('/')] =
                new TemplateDictionaryInfo(dictionary, new Lazy<TemplateGroup>(group));
        }
    }

    // Reads the root group, the group of each folder, and each group file.
    // A folder with a group file of the same name is not a group: the group file takes its name.
    internal override IReadOnlyCollection<TemplateGroup> LoadAllGroups() {
        var groups = new HashSet<TemplateGroup> { _rootGroup.Value! };
        LoadGroupsIn(string.Empty, groups);
        return groups;
    }

    // The folder exists, as do the group files and subfolders listed in it, so each of them reads as a group
    private void LoadGroupsIn(string groupName, HashSet<TemplateGroup> groups) {
        foreach (var groupFile in GetItemsInGroup(groupName, GroupExtension)!) {
            groups.Add(FindTemplateGroup($"{_logicalName}{groupFile}")!);
        }
        foreach (var subgroupName in GetSubgroupNames(groupName)) {
            groups.Add(FindTemplateGroup($"{_logicalName}{subgroupName}")!);
            LoadGroupsIn(subgroupName, groups);
        }
    }

    // A dictionary file that has been read belongs to the group of its folder, or to the root group;
    // either group exists, because the folder holds the file
    private TemplateGroup FindGroupOfDictionaryFile(string lookupDictKey) {
        var path = lookupDictKey.TrimStart('/');
        var separatorIndex = path.LastIndexOf('/');
        return separatorIndex < 0 ?
            _rootGroup.Value! :
            FindTemplateGroup($"{_logicalName}{path[..separatorIndex]}")!;
    }

    internal override TemplateDictionaryInfo? FindDictionaryInfo(string name) {
        if (!name.StartsWith(_logicalName)) {
            return null;
        }
        var lookupDictKey = name[_logicalName.Length..];
        if (lookupDictKey.Length == 0) {
            return null;
        }
        if (!name.EndsWith($".{DictionaryExtension}")) {
            lookupDictKey = $"{lookupDictKey}.{DictionaryExtension}";
        }
        TemplateDictionaryInfo? res;
        _cacheLock.EnterReadLock();
        try {
            if (_cacheDict.TryGetValue(lookupDictKey, out res)) {
                return res;
            }
        } finally {
            _cacheLock.ExitReadLock();
        }
        using var dictStream = _openStream(lookupDictKey);
        if (dictStream != null && ReadDictionaryFromStream(dictStream, GetFullPath(lookupDictKey)) is { } read) {
            res = new TemplateDictionaryInfo(
                read.Dictionary, new Lazy<TemplateGroup>(() => FindGroupOfDictionaryFile(lookupDictKey)));
        }
        if (res == null && !_cacheNegativeLookups) {
            return res;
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

    internal override TemplateGroup? FindTemplateGroup(string name) {
        _used = true;
        if (!name.StartsWith(_logicalName)) {
            return null;
        }
        // group keys have no leading slash, matching the keys FindTemplate uses for the same file
        var lookupGroupKey = name[_logicalName.Length..].TrimStart('/');
        if (lookupGroupKey.Length == 0) {
            return null;
        }
        var lookupFolderKey = lookupGroupKey;
        if (!name.EndsWith($".{GroupExtension}")) {
            lookupGroupKey = $"{lookupGroupKey}.{GroupExtension}";
        }
        _cacheLock.EnterReadLock();
        try {
            if (_cacheGroupFile.TryGetValue(lookupGroupKey, out var cachedGroupFile)) {
                return cachedGroupFile;
            }
            if (_cacheFolder.TryGetValue(lookupFolderKey, out var cachedFolder)) {
                return cachedFolder;
            }
        } finally {
            _cacheLock.ExitReadLock();
        }
        using var groupStream = _openStream(lookupGroupKey);
        if (groupStream != null) {
            return AddOrGetCached(
                _cacheGroupFile, lookupGroupKey, ReadGroupFromStream(groupStream, GetFullPath(lookupGroupKey)));
        }
        var folder = ReadGroupFromLocation(name[_logicalName.Length..]);
        return folder != null || _cacheNegativeLookups ? AddOrGetCached(_cacheFolder, lookupFolderKey, folder) : folder;
    }

    // Caches a value read by this thread; when another thread cached one first, returns that one instead
    private T AddOrGetCached<T>(Dictionary<string,T> cache, string key, T value) {
        _cacheLock.EnterWriteLock();
        try {
            return cache.TryAdd(key, value) ? value : cache[key];
        } finally {
            _cacheLock.ExitWriteLock();
        }
    }

    private void ResolveImports(TemplateGroup group, IEnumerable<string> importNames) {
        foreach (var importName in importNames) {
            var import = importName.EndsWith($".{TemplateExtension}") ?
                ReadSingleTemplateGroup(importName) :
                Root.FindTemplateGroup(importName);
            if (import == null) {
                _errorListener.CompileTimeError(TemplateErrorType.CantImport, _logicalName, null, null, importName);
                continue;
            }
            group.ImportTemplatesInGroup(import);
        }
    }

    // Importing a single template file imports a group holding just that template.
    // The group's location is the template's folder, so the template can call its siblings.
    private TemplateGroup? ReadSingleTemplateGroup(string importName) {
        var templateName = importName[..^(TemplateExtension.Length + 1)];
        if (Root.FindTemplateInfo(templateName) is not { } templateInfo) {
            return null;
        }
        var separatorIndex = templateName.LastIndexOf('/');
        var templates = new Dictionary<string,CompiledTemplate>();
        AddTemplateWithRegions(templates, templateInfo.Name, templateInfo.Template);
        return new TemplateGroup(templates, new Dictionary<string,TemplateDictionary>()) {
            RootLookup = Root,
            MyLocation = separatorIndex >= 0 ? templateName[..separatorIndex] : string.Empty
        };
    }

    // A template read from its own file brings its regions along, so that they are found by name when it runs.
    // An embedded region goes ahead of a reference to a region of the same name, which only holds its place.
    private static void AddTemplateWithRegions(
        Dictionary<string,CompiledTemplate> templates,
        string name,
        CompiledTemplate template
    ) {
        templates.Add(name, template);
        foreach (var region in template.RegionTemplates.OrderBy(r => r.IsEmpty)) {
            templates.TryAdd(region.Name, region);
        }
    }

    private TemplateGroup ReadGroupFromStream(Stream groupStream, string sourceName) {
        using var reader = new StreamReader(groupStream);
        var (res, imports) = TemplateGroupReader.ReadGroup(reader, sourceName, _errorListener);
        ResolveImports(res, imports);
        return res;
    }

    private TemplateGroupReader.TemplateReaderResult? ReadTemplateFromStream(Stream templateStream, string sourceName) {
        using var reader = new StreamReader(templateStream);
        return TemplateGroupReader.ReadTemplate(reader, sourceName, _errorListener);
    }

    private TemplateGroupReader.DictionaryReaderResult? ReadDictionaryFromStream(Stream dictStream, string sourceName) {
        using var reader = new StreamReader(dictStream);
        return TemplateGroupReader.ReadDictionary(reader, sourceName, _errorListener);
    }

    private TemplateGroup? ReadGroupFromLocation(string location) {
        var templateList = _listItems(location, TemplateExtension);
        var dictList = _listItems(location, DictionaryExtension);
        if (templateList == null && dictList == null) {
            return null;
        }
        var templates = new Dictionary<string,CompiledTemplate>();
        var publicTemplates = new HashSet<string>();
        if (templateList != null) {
            foreach (var templateKey in templateList) {
                var templateStream = _openStream(templateKey);
                if (templateStream == null) {
                    continue;
                }
                var definition = ReadTemplateFromStream(templateStream, GetFullPath(templateKey));
                if (definition == null) {
                    continue;
                }
                var template = definition.Template;
                var expectedName = Path.GetFileNameWithoutExtension(templateKey);
                if (expectedName != template.Name) {
                    continue;
                }
                var templateFullName = templateKey[location.Length..^(TemplateExtension.Length + 1)];
                if (templateFullName.StartsWith('/')) {
                    templateFullName = templateFullName[1..];
                }
                AddTemplateWithRegions(templates, templateFullName, template);
                if (definition.IsPublic) {
                    publicTemplates.Add(templateFullName);
                }
            }
        }
        var dictionaries = new Dictionary<string,TemplateDictionary>();
        var publicDictionaries = new HashSet<string>();
        if (dictList != null) {
            foreach (var dictKey in dictList) {
                using var dictStream = _openStream(dictKey);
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
                dictionaries.Add(dictFullName, dict.Dictionary);
                if (dict.IsPublic) {
                    publicDictionaries.Add(dictFullName);
                }
            }
        }
        return new TemplateGroup(templates, dictionaries) {
            PublicTemplates = publicTemplates,
            PublicDictionaries = publicDictionaries,
            RootLookup = Root,
            // groups pass names built from their location to the root lookup, which expects logical names
            MyLocation = $"{_logicalName}{location}".TrimEnd('/')
        };
    }

}
