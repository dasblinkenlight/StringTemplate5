using System.Collections.Generic;
using System.Linq;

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

    public ITemplate? FindTemplate(string name) => FindTemplateInfo(name);

    public ITemplateDictionary? FindDictionary(string name) => FindTemplateDictionary(name);

    public ITemplateGroup? FindGroup(string name) => FindTemplateGroup(name);

    private CompiledTemplateInfo? FindTemplateInfo(string name) =>
        _lookups.Select(lookup => lookup.FindTemplateInfo(name)).FirstOrDefault(t => t != null);

    private TemplateDictionary? FindTemplateDictionary(string name) =>
        _lookups.Select(lookup => lookup.FindTemplateDictionary(name)).FirstOrDefault(t => t != null);

    private TemplateGroup? FindTemplateGroup(string name) =>
        _lookups.Select(lookup => lookup.FindTemplateGroup(name)).FirstOrDefault(t => t != null);

    CompiledTemplateInfo? ICompiledTemplateLookup.FindTemplateInfo(string name) => FindTemplateInfo(name);

    TemplateGroup? ICompiledTemplateLookup.FindTemplateGroup(string name) => FindTemplateGroup(name);

    TemplateDictionary? ICompiledTemplateLookup.FindTemplateDictionary(string name) => FindTemplateDictionary(name);

}
