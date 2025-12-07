namespace StringTemplate5;

public interface ITemplateLookup {
    ITemplate? FindTemplate(string name);
    ITemplateGroup? FindGroup(string name);
    ITemplateDictionary? FindDictionary(string name);

    public static ITemplateLookup NullLookup => NullTemplateLookup.Instance;

    private sealed class NullTemplateLookup : ITemplateLookup {
        public ITemplate? FindTemplate(string name) => null;
        public ITemplateGroup? FindGroup(string name) => null;
        public ITemplateDictionary? FindDictionary(string name) => null;
        public static readonly NullTemplateLookup Instance = new();
    }
}
