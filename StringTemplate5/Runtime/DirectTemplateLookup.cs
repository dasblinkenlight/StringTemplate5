using System;

namespace StringTemplate5.Runtime;

public abstract class DirectTemplateLookup : ITemplateLookup {

    // the aggregate this lookup belongs to, if any
    private ITemplateLookup? _owner;

    // The lookup that the templates and groups found here resolve names from:
    // the aggregate that owns this lookup, or the lookup itself. It never changes
    // once the lookup has been used, so cached results agree on it.
    internal ITemplateLookup Root => _owner ?? this;

    public abstract ITemplate? FindTemplate(string name);

    public abstract ITemplateGroup? FindGroup(string name);

    public abstract ITemplateDictionary? FindDictionary(string name);

    // true once the lookup has handed out templates or groups bound to its root
    internal abstract bool HasBeenUsed { get; }

    internal void AttachTo(ITemplateLookup owner) {
        if (_owner != null) {
            throw new InvalidOperationException("The lookup already belongs to an aggregate.");
        }
        if (HasBeenUsed) {
            throw new InvalidOperationException("The lookup must be added to an aggregate before it is used.");
        }
        _owner = owner;
    }

}
