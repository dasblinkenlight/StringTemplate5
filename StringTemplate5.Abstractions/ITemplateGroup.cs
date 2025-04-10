namespace StringTemplate5;

public interface ITemplateGroup : ITemplateLookup {
    string Description { get; }
    void ImportTemplates(ITemplateGroup group);
}
