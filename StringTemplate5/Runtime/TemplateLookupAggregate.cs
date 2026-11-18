using System.Collections.Generic;
using System.Linq;
using StringTemplate5.Compiler;

namespace StringTemplate5.Runtime;

public class TemplateLookupAggregate : ITemplateLookup, ICompiledTemplateLookup {

    private readonly IReadOnlyCollection<DirectTemplateLookup> _lookups;

    public TemplateLookupAggregate(params IEnumerable<DirectTemplateLookup> lookups) {
        _lookups = lookups.ToList();
        // member lookups resolve names through the aggregate, however they are reached
        foreach (var lookup in _lookups) {
            lookup.AttachTo(this);
        }
    }

    public ITemplate? FindTemplate(string name) => TemplateGroup.AsPublicTemplate(FindTemplateInfo(name), name);

    public ITemplateDictionary? FindDictionary(string name) =>
        TemplateGroup.AsPublicDictionary(FindDictionaryInfo(name), name);

    public ITemplateGroup? FindGroup(string name) => FindTemplateGroup(name);

    private CompiledTemplateInfo? FindTemplateInfo(string name) =>
        _lookups.Select(lookup => lookup.FindTemplateInfo(name)).FirstOrDefault(t => t != null);

    private TemplateDictionaryInfo? FindDictionaryInfo(string name) =>
        _lookups.Select(lookup => lookup.FindDictionaryInfo(name)).FirstOrDefault(t => t != null);

    private TemplateGroup? FindTemplateGroup(string name) =>
        _lookups.Select(lookup => lookup.FindTemplateGroup(name)).FirstOrDefault(t => t != null);

    // Reads every group of every member lookup
    internal IReadOnlyCollection<TemplateGroup> LoadAllGroups() =>
        _lookups.SelectMany(lookup => lookup.LoadAllGroups()).ToList();

    // Reads and checks everything the member lookups hold, reporting what the check finds to the given listener,
    // then stops reading their sources. Returns false if the check found errors, or if a member has reported
    // errors while reading; every member is frozen either way.
    internal bool Freeze(ITemplateErrorListener errorListener, bool canWriteOutputs = false) {
        var checkListener = new ErrorCountingListener(errorListener);
        // the groups of all members are checked together: a group of one member can import a group of another
        TemplateReferenceChecker.Check(LoadAllGroups(), checkListener, this, canWriteOutputs);
        var membersWithoutErrors = _lookups.Select(lookup => lookup.StopReadingSource()).ToList();
        return membersWithoutErrors.All(withoutErrors => withoutErrors) && checkListener.ErrorCount == 0;
    }

    CompiledTemplateInfo? ICompiledTemplateLookup.FindTemplateInfo(string name) => FindTemplateInfo(name);

    TemplateGroup? ICompiledTemplateLookup.FindTemplateGroup(string name) => FindTemplateGroup(name);

    TemplateDictionaryInfo? ICompiledTemplateLookup.FindDictionaryInfo(string name) => FindDictionaryInfo(name);

}
