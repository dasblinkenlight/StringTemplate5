namespace StringTemplate5;

public interface ITemplateGroup {
    string Description { get; }
    ITemplate? FindTemplate(string name);
}
