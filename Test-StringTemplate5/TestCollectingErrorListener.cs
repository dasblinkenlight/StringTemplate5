using StringTemplate5;
using StringTemplate5.Compiler.ErrorReporting;

namespace Test_StringTemplate5;

public class TestCollectingErrorListener {

    private static TemplateMessage MakeMessage(string name) =>
        new GenericTemplateMessage(TemplateErrorType.NoSuchTemplate, null, [name]);

    [Fact]
    public void TestErrorsAndWarningsAreKeptApart() {
        var listener = new CollectingErrorListener();
        Assert.False(listener.HasErrors);
        listener.Warning(MakeMessage("w"));
        Assert.False(listener.HasErrors);
        listener.CompileTimeError(MakeMessage("c"));
        listener.RuntimeError(MakeMessage("r"));
        listener.IOError(MakeMessage("i"));
        Assert.True(listener.HasErrors);
        Assert.Equal(
            new[] { "no such template: c", "no such template: r", "no such template: i" },
            listener.Errors.Select(m => m.Message));
        Assert.Equal(new[] { "no such template: w" }, listener.Warnings.Select(m => m.Message));
    }

    [Theory]
    [InlineData(1, "rendering resulted in 1 error")]
    [InlineData(2, "rendering resulted in 2 errors")]
    public void TestExceptionNamesOperationAndCount(int count, string expected) {
        var messages = Enumerable.Range(0, count).Select(i => MakeMessage($"t{i}")).ToList();
        var e = new TemplateException("rendering", messages);
        Assert.Equal(expected, e.Message);
        Assert.Same(messages, e.Messages);
        Assert.Null(e.InnerException);
    }

    [Fact]
    public void TestExceptionTakesFirstCause() {
        var first = new IOException("first");
        var second = new IOException("second");
        var messages = new List<TemplateMessage> {
            MakeMessage("a"),
            new GenericTemplateMessage(TemplateErrorType.WriteIoError, first, []),
            new GenericTemplateMessage(TemplateErrorType.WriteIoError, second, [])
        };
        var e = new TemplateException("rendering", messages);
        Assert.Same(first, e.InnerException);
    }

}
