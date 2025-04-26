namespace StringTemplate5.Runtime;

public abstract class DirectTemplateLookup : ITemplateLookup {

    public ITemplate? FindTemplate(string name) => FindTemplate(name, this);

    public ITemplateGroup? FindGroup(string name) => FindGroup(name, this);

    public abstract ITemplateDictionary? FindDictionary(string name);

    internal abstract ITemplate? FindTemplate(string name, ITemplateLookup rootLookup);

    internal abstract ITemplateGroup? FindGroup(string name, ITemplateLookup rootLookup);

}
