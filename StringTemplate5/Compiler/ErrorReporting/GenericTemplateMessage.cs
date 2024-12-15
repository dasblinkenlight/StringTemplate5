using System;

namespace StringTemplate5.Compiler.ErrorReporting;

internal class GenericTemplateMessage : TemplateMessage {

    public GenericTemplateMessage(TemplateErrorType errorType, Exception? cause, object[] args)
    : base(errorType, cause, args) {
    }

    public override string ToString() => string.Format(ErrorType.GetMessageFormat(), _arg0, _arg1, _arg2);

}
