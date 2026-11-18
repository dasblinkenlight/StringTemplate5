namespace StringTemplate5;

// Keeps what a call reports: errors (compile-time, runtime and I/O) in one list, warnings in another.
// Meant for one call at a time: it does not lock.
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
