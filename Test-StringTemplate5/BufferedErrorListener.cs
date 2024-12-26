using System.Diagnostics.CodeAnalysis;
using StringTemplate5;

namespace Test_StringTemplate5;

public class BufferedErrorListener : ITemplateErrorListener {
    public IList<string> Errors { get; } = new List<string>();
    public void CompileTimeError(TemplateMessage msg) => Errors.Add(msg.Message);
    public void RuntimeError(TemplateMessage msg)  => Errors.Add(msg.Message);
    public void IOError(TemplateMessage msg)  => Errors.Add(msg.Message);
    [DoesNotReturn]
    public void InternalError(TemplateMessage msg) {
        Errors.Add(msg.Message);
        throw new InvalidOperationException(msg.Message);
    }
}
