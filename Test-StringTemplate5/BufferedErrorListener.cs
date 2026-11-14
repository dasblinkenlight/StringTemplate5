using StringTemplate5;

namespace Test_StringTemplate5;

public class BufferedErrorListener : ITemplateErrorListener {
    public IList<string> Errors { get; } = new List<string>();
    public IList<string> Warnings { get; } = new List<string>();
    public void CompileTimeError(TemplateMessage msg) => Errors.Add(msg.Message);
    public void RuntimeError(TemplateMessage msg)  => Errors.Add(msg.Message);
    public void IOError(TemplateMessage msg)  => Errors.Add(msg.Message);
    public void Warning(TemplateMessage msg)  => Warnings.Add(msg.Message);
}
