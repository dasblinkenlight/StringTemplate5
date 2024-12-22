namespace StringTemplate5.Compiler;

internal class TemplateGroup : ITemplateGroup {

    public ErrorManager ErrorManager { get; }

    public TemplateGroup(ITemplateErrorListener errorListener) {
        ErrorManager = new ErrorManager(errorListener);
    }

}
