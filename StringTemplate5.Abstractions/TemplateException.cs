namespace StringTemplate5;

// Thrown on error by call that were not given an error listener
public sealed class TemplateException : Exception {

    public IReadOnlyList<TemplateMessage> Messages { get; }

    public TemplateException(string operation, IReadOnlyList<TemplateMessage> messages) : base(
        $"{operation} resulted in {messages.Count} {(messages.Count == 1 ? "error" : "errors")}",
        messages.FirstOrDefault(m => m.Cause != null)?.Cause) {
        Messages = messages;
    }

    public TemplateException(TemplateMessage message) : base(message.Message, message.Cause) {
        Messages = [message];
    }

}
