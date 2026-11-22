using Microsoft.Extensions.Logging;

namespace StringTemplate5.Extensions.DependencyInjection;

// Writes what templates report to a log: errors as errors, warnings as warnings
internal sealed class LoggingTemplateErrorListener(ILogger logger) : ITemplateErrorListener {

    public void CompileTimeError(TemplateMessage msg) => logger.LogError(msg.Cause, "{Message}", msg.Message);

    public void RuntimeError(TemplateMessage msg) => logger.LogError(msg.Cause, "{Message}", msg.Message);

    public void IOError(TemplateMessage msg) => logger.LogError(msg.Cause, "{Message}", msg.Message);

    public void Warning(TemplateMessage msg) => logger.LogWarning(msg.Cause, "{Message}", msg.Message);

}
