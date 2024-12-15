using System;
using Antlr4.Runtime;
using StringTemplate5.Compiler.ErrorReporting;

namespace StringTemplate5.Compiler;

internal sealed class ErrorManager {

    private readonly ITemplateErrorListener _listener;

    public ErrorManager(ITemplateErrorListener listener) {
        _listener = listener;
    }

    public void CompileTimeError(TemplateErrorType errorType, string source, IToken? token, Exception? cause, params object[] args) =>
        _listener.CompileTimeError(new CompileTimeTemplateMessage(errorType, source, token, cause, args));

    public void RuntimeError(TemplateErrorType errorType, Exception? cause, params object[] args) =>
        _listener.RuntimeError(new GenericTemplateMessage(errorType, cause, args));

    public void IOError(TemplateErrorType errorType, Exception? cause, params object[] args) =>
        _listener.IOError(new GenericTemplateMessage(errorType, cause, args));

    public void InternalError(TemplateErrorType errorType, Exception? cause, params object[] args) =>
        _listener.InternalError(new GenericTemplateMessage(errorType, cause, args));

}
