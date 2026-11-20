namespace StringTemplate5;

// Thrown by a call that was given no error listener, when the call reported errors,
// and by a call that cannot do what it is asked, such as finding a template that a library does not have
public sealed class TemplateException : Exception {

    public IReadOnlyList<TemplateMessage> Messages { get; }

    // The operation names the call, as in "rendering resulted in 2 errors";
    // the inner exception is the cause of the first message that has one
    public TemplateException(string operation, IReadOnlyList<TemplateMessage> messages) : base(
        $"{operation} resulted in {messages.Count} {(messages.Count == 1 ? "error" : "errors")}",
        messages.FirstOrDefault(m => m.Cause != null)?.Cause) {
        Messages = messages;
    }

    public TemplateException(TemplateMessage message) : base(message.Message, message.Cause) {
        Messages = [message];
    }

}
