namespace StringTemplate5.Extensions.DependencyInjection;

// Passes each message on to every one of its listeners, in order
internal sealed class CompositeTemplateErrorListener(params ITemplateErrorListener[] listeners) : ITemplateErrorListener {

    public void CompileTimeError(TemplateMessage msg) {
        foreach (var listener in listeners) {
            listener.CompileTimeError(msg);
        }
    }

    public void RuntimeError(TemplateMessage msg) {
        foreach (var listener in listeners) {
            listener.RuntimeError(msg);
        }
    }

    public void IOError(TemplateMessage msg) {
        foreach (var listener in listeners) {
            listener.IOError(msg);
        }
    }

    public void Warning(TemplateMessage msg) {
        foreach (var listener in listeners) {
            listener.Warning(msg);
        }
    }

}
