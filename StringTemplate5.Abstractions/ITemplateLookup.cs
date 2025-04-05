namespace StringTemplate5;

public interface ITemplateLookup {
    ITemplate? FindTemplate(string name);
    ITemplateDictionary? FindDictionary(string name);
}
