using System.Collections.Generic;
using System.Linq;

namespace StringTemplate5.Runtime;

public class TemplateLookupAggregate : ITemplateLookup {

    private readonly List<ITemplateLookup> _lookups = [];

    public ITemplate? FindTemplate(string name) =>
        _lookups.Select(lookup => lookup.FindTemplate(name)).FirstOrDefault();

    public ITemplateDictionary? FindDictionary(string name) =>
        _lookups.Select(lookup => lookup.FindDictionary(name)).FirstOrDefault();

    public void RegisterLookup(ITemplateLookup lookup) {
        _lookups.Add(lookup);
    }

}
