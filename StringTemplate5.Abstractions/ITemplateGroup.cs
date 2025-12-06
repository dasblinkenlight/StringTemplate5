using System.Diagnostics.CodeAnalysis;

namespace StringTemplate5;

public interface ITemplateGroup : ITemplateLookup {
    bool TryGetTemplate(string name, [MaybeNullWhen(returnValue: false)] out ITemplate template);
    bool TryGetDictionary(string name, [MaybeNullWhen(returnValue: false)] out ITemplateDictionary dictionary);
    string Description { get; }
}
