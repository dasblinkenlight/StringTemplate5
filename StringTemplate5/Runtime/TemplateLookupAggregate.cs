using System.Collections.Generic;
using System.Linq;

namespace StringTemplate5.Runtime;

public class TemplateLookupAggregate : ITemplateLookup {

    private readonly IReadOnlyCollection<DirectTemplateLookup> _lookups;

    public TemplateLookupAggregate(params IEnumerable<DirectTemplateLookup> lookups) {
        _lookups = lookups.ToList();
        // member lookups resolve names through the aggregate, however they are reached
        foreach (var lookup in _lookups) {
            lookup.AttachTo(this);
        }
    }

    public ITemplate? FindTemplate(string name) =>
        _lookups.Select(lookup => lookup.FindTemplate(name)).FirstOrDefault(t => t != null);

    public ITemplateDictionary? FindDictionary(string name) =>
        _lookups.Select(lookup => lookup.FindDictionary(name)).FirstOrDefault(t => t != null);

    public ITemplateGroup? FindGroup(string name) =>
        _lookups.Select(lookup => lookup.FindGroup(name)).FirstOrDefault(t => t != null);

}
