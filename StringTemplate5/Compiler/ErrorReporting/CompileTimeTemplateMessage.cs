using System;
using Antlr4.Runtime;

namespace StringTemplate5.Compiler.ErrorReporting;

internal class CompileTimeTemplateMessage : TemplateMessage {

    private readonly IToken? _token;

    private readonly string? _sourceName;

    public CompileTimeTemplateMessage(TemplateErrorType errorType, string sourceName,
        IToken? token, Exception? cause, object[] args)
        : base(errorType, cause, args) {
        _token = token;
        _sourceName = sourceName;
    }

    public override string Message {
        get {
            var re = Cause as RecognitionException;
            var line = 0;
            var charPos = -1;
            if (_token != null) {
                line = _token.Line;
                charPos = _token.Column;
            }
            else if (re?.OffendingToken != null) {
                line = re.OffendingToken.Line;
                charPos = re.OffendingToken.Column;
            }
            var filepos = line + ":" + charPos;
            var format = ErrorType.GetMessageFormat();
            if (_sourceName != null) {
                return _sourceName + " " + filepos + ": " + string.Format(format, _arg0, _arg1, _arg2);
            }
            return filepos + ": " + string.Format(format, _arg0, _arg1);
        }
    }

}
