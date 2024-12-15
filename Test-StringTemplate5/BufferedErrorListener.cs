using StringTemplate5;

namespace Test_StringTemplate5;

public class BufferedErrorListener : ITemplateErrorListener {
    private const string UnknownError = "Unknown Error";
    public IList<string> Errors { get; } = new List<string>();
    public void CompileTimeError(TemplateMessage msg) => Errors.Add(msg.ToString() ?? UnknownError);
    public void RuntimeError(TemplateMessage msg)  => Errors.Add(msg.ToString() ?? UnknownError);
    public void IOError(TemplateMessage msg)  => Errors.Add(msg.ToString() ?? UnknownError);
    public void InternalError(TemplateMessage msg)  => Errors.Add(msg.ToString() ?? UnknownError);
}
