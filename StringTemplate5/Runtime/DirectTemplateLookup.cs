namespace StringTemplate5.Runtime;

public abstract class DirectTemplateLookup : ITemplateLookup {

    public ITemplate? FindTemplate(string name) => FindTemplate(name, this);

    public ITemplateGroup? FindGroup(string name) => FindGroup(name, this);

    public abstract ITemplateDictionary? FindDictionary(string name);

    public abstract ITemplate? FindTemplate(string name, ITemplateLookup rootLookup);

    public abstract ITemplateGroup? FindGroup(string name, ITemplateLookup rootLookup);

}
