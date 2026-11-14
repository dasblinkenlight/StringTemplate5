using System.Threading;

namespace StringTemplate5.Runtime;

// Passes messages on to another listener, and counts the errors among them
internal sealed class ErrorCountingListener : ITemplateErrorListener {

    private readonly ITemplateErrorListener _listener;

    private int _errorCount;

    public ErrorCountingListener(ITemplateErrorListener listener) {
        _listener = listener;
    }

    public int ErrorCount => _errorCount;

    public void CompileTimeError(TemplateMessage msg) {
        Interlocked.Increment(ref _errorCount);
        _listener.CompileTimeError(msg);
    }

    public void RuntimeError(TemplateMessage msg) {
        Interlocked.Increment(ref _errorCount);
        _listener.RuntimeError(msg);
    }

    public void IOError(TemplateMessage msg) {
        Interlocked.Increment(ref _errorCount);
        _listener.IOError(msg);
    }

    public void Warning(TemplateMessage msg) => _listener.Warning(msg);

}
