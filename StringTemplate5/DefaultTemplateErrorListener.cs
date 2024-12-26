using System;
using System.Diagnostics.CodeAnalysis;

namespace StringTemplate5;

public class DefaultTemplateErrorListener : ITemplateErrorListener {
    public void CompileTimeError(TemplateMessage msg) {
    }
    public void RuntimeError(TemplateMessage msg) {
    }
    public void IOError(TemplateMessage msg) {
    }
    [DoesNotReturn]
    public void InternalError(TemplateMessage msg) {
        throw new InvalidOperationException(msg.Message);
    }
}
