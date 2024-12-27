namespace StringTemplate5.Compiler;

internal class TemplateGroup : ITemplateGroup {
    public string Description { get; } = string.Empty;
    public ITemplate FindTemplate(string name) {
        throw new System.NotImplementedException();
    }
}
