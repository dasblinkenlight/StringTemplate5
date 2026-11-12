using System;
using Antlr4.Runtime;

namespace StringTemplate5.Compiler.ErrorReporting;

internal class CompileTimeTemplateMessage : TemplateMessage {

    private readonly IToken? _token;

    public CompileTimeTemplateMessage(TemplateErrorType errorType, string sourceName,
        IToken? token, Exception? cause, object[] args)
        : base(errorType, cause, args) {
        _token = token;
        Message = sourceName;
    }

    public override string Message {
        get {
            // When the cause is a parser exception, the token is its offending token
            var line = 0;
            var charPos = -1;
            if (_token != null) {
                line = _token.Line;
                charPos = _token.Column;
            }
            var filepos = line + ":" + charPos;
            var format = ErrorType.GetMessageFormat();
            return field + " " + filepos + ": " + string.Format(format, _arg0, _arg1, _arg2);
        }
    }

}
