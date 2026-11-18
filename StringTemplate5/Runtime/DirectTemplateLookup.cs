using System;
using System.Collections.Generic;
using StringTemplate5.Compiler;

namespace StringTemplate5.Runtime;

public abstract class DirectTemplateLookup : ITemplateLookup, ICompiledTemplateLookup {

    // the aggregate this lookup belongs to, if any
    private ICompiledTemplateLookup? _owner;

    // The lookup that the templates and groups found here resolve names from:
    // the aggregate that owns this lookup, or the lookup itself. It never changes
    // once the lookup has been used, so cached results agree on it.
    internal ICompiledTemplateLookup Root => _owner ?? this;

    public ITemplate? FindTemplate(string name) => TemplateGroup.AsPublicTemplate(FindTemplateInfo(name), name);

    public ITemplateGroup? FindGroup(string name) => FindTemplateGroup(name);

    public ITemplateDictionary? FindDictionary(string name) =>
        TemplateGroup.AsPublicDictionary(FindDictionaryInfo(name), name);

    internal abstract CompiledTemplateInfo? FindTemplateInfo(string name);

    internal abstract TemplateGroup? FindTemplateGroup(string name);

    internal abstract TemplateDictionaryInfo? FindDictionaryInfo(string name);

    // Reads every group the lookup holds
    internal abstract IReadOnlyCollection<TemplateGroup> LoadAllGroups();

    // Reads and checks everything the lookup holds, reporting what the check finds to the given listener,
    // then stops reading its source. Returns false if the check found errors, or if the lookup has reported
    // errors while reading; it is frozen either way.
    internal bool Freeze(ITemplateErrorListener errorListener, bool canWriteOutputs = false) {
        var checkListener = new ErrorCountingListener(errorListener);
        TemplateReferenceChecker.Check(LoadAllGroups(), checkListener, Root, canWriteOutputs);
        return StopReadingSource() && checkListener.ErrorCount == 0;
    }

    // Stops reading the source, once everything in it has been read and checked.
    // Returns false if the lookup has reported errors.
    internal abstract bool StopReadingSource();

    CompiledTemplateInfo? ICompiledTemplateLookup.FindTemplateInfo(string name) => FindTemplateInfo(name);

    TemplateGroup? ICompiledTemplateLookup.FindTemplateGroup(string name) => FindTemplateGroup(name);

    TemplateDictionaryInfo? ICompiledTemplateLookup.FindDictionaryInfo(string name) => FindDictionaryInfo(name);

    // true once the lookup has handed out templates or groups bound to its root
    protected abstract bool HasBeenUsed { get; }

    internal void AttachTo(TemplateLookupAggregate owner) {
        if (_owner != null) {
            throw new InvalidOperationException("The lookup already belongs to an aggregate.");
        }
        if (HasBeenUsed) {
            throw new InvalidOperationException("The lookup must be added to an aggregate before it is used.");
        }
        _owner = owner;
    }

}
