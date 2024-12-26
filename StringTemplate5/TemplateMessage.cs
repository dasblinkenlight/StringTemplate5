using System;

namespace StringTemplate5;

public abstract class TemplateMessage {

    public TemplateErrorType ErrorType { get; }

    public Exception? Cause { get; }

    public abstract string Message { get; }

    protected readonly object? _arg0;

    protected readonly object? _arg1;

    protected readonly object? _arg2;

    protected internal TemplateMessage(TemplateErrorType errorType, Exception? cause, object[] args) {
        if (args.Length > 3) {
            throw new ArgumentException("Template message cannot contain more than 3 arguments", nameof(args));
        }
        ErrorType = errorType;
        Cause = cause;
        if (args.Length > 0) {
            _arg0 = args[0];
        }
        if (args.Length > 1) {
            _arg1 = args[1];
        }
        if (args.Length > 2) {
            _arg2 = args[2];
        }
    }

}
