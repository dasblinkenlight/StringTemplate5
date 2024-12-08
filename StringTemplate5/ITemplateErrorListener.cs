namespace StringTemplate5;

public interface ITemplateErrorListener {
    void CompileTimeError(ITemplateMessage msg);
    void RuntimeError(ITemplateMessage msg);
    void IOError(ITemplateMessage msg);
    void InternalError(ITemplateMessage msg);
}
