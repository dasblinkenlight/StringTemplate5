namespace StringTemplate5;

public interface ITemplateLookup {
    ITemplate? FindTemplate(string name);
    ITemplateGroup? FindGroup(string name);
    ITemplateDictionary? FindDictionary(string name);
}
