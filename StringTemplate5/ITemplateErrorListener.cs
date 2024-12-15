namespace StringTemplate5;

public interface ITemplateErrorListener {
    void CompileTimeError(TemplateMessage msg);
    void RuntimeError(TemplateMessage msg);
    void IOError(TemplateMessage msg);
    void InternalError(TemplateMessage msg);
}
