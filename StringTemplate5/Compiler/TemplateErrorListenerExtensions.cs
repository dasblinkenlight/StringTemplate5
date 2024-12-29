using System;
using System.Diagnostics.CodeAnalysis;
using Antlr4.Runtime;
using StringTemplate5.Compiler.ErrorReporting;

namespace StringTemplate5.Compiler;

internal static class TemplateErrorListenerExtensions {

    public static void CompileTimeError(this ITemplateErrorListener listener,
        TemplateErrorType errorType,
        string source, IToken? token,
        Exception? cause,
        params object[] args
    ) => listener.CompileTimeError(new CompileTimeTemplateMessage(errorType, source, token, cause, args));

    public static void RuntimeError(this ITemplateErrorListener listener,
        TemplateErrorType errorType,
        Exception? cause,
        params object[] args
    ) => listener.RuntimeError(new GenericTemplateMessage(errorType, cause, args));

    public static void IOError(this ITemplateErrorListener listener,
        TemplateErrorType errorType,
        Exception? cause,
        params object[] args
    ) => listener.IOError(new GenericTemplateMessage(errorType, cause, args));

    [DoesNotReturn]
    public static void InternalError(this ITemplateErrorListener listener,
        TemplateErrorType errorType,
        Exception? cause,
        params object[] args
    ) => listener.InternalError(new GenericTemplateMessage(errorType, cause, args));

}
