namespace StringTemplate5;

// Keeps reported errors and warnings in two separate lists
public sealed class CollectingErrorListener : ITemplateErrorListener {

    private readonly List<TemplateMessage> _errors = [];
    private readonly List<TemplateMessage> _warnings = [];

    public IReadOnlyList<TemplateMessage> Errors => _errors;
    public IReadOnlyList<TemplateMessage> Warnings => _warnings;

    public bool HasErrors => _errors.Count != 0;

    public void CompileTimeError(TemplateMessage msg) => _errors.Add(msg);
    public void RuntimeError(TemplateMessage msg) => _errors.Add(msg);
    public void IOError(TemplateMessage msg) => _errors.Add(msg);
    public void Warning(TemplateMessage msg) => _warnings.Add(msg);
}
