namespace StringTemplate5;

public interface ITemplateLookup {
    ITemplate? FindTemplate(string name);
    ITemplateGroup? FindGroup(string name);
    ITemplateDictionary? FindDictionary(string name);

    private sealed class NullTemplateLookup : ITemplateLookup {
        public ITemplate? FindTemplate(string name) => null;
        public ITemplateGroup? FindGroup(string name) => null;
        public ITemplateDictionary? FindDictionary(string name) => null;
    }

    public static ITemplateLookup NullLookup { get; } = new NullTemplateLookup();
}
