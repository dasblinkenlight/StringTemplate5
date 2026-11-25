using StringTemplate5.Runtime;

namespace Test_StringTemplate5;

public class TestWritingController {

    [Fact]
    public void TestDefaultNewLine() {
        var controller = new AutoIndentWritingController(newline: null);
        Assert.Equal(Environment.NewLine, controller.NewLine);
    }

    [Fact]
    public void TestWrapWithCarriageReturn() {
        // a \r in the wrap string is dropped; the controller writes its own newline
        var controller = new AutoIndentWritingController("\n", lineWidth: 3);
        using var writer = new StringWriter();
        controller.Write(writer, "abc", null);
        controller.Write(writer, "d", "\r\n");
        Assert.Equal("abc\nd", writer.ToString());
    }

    [Fact]
    public void TestCloneDoesNotApplyAnchors() {
        // the clone's output is written through the original controller, which applies the anchors;
        // the clone itself must not indent new lines to them
        var controller = new AutoIndentWritingController("\n");
        using var writer = new StringWriter();
        controller.Write(writer, "ab", null);
        controller.PushAnchorPoint();
        var clone = controller.Clone();
        using var cloneWriter = new StringWriter();
        clone.Write(cloneWriter, "x\ny", null);
        Assert.Equal("x\ny", cloneWriter.ToString());
    }

    [Fact]
    public void TestIndentationPushedWhileIgnoringAddsNothing() {
        var controller = new AutoIndentWritingController("\n");
        using var writer = new StringWriter();
        controller.PushIndentation("  ");
        controller.BeginIgnoringIndentation();
        controller.BeginIgnoringIndentation();
        controller.EndIgnoringIndentation();
        // still ignoring: the calls nest
        controller.PushIndentation("    ");
        controller.Write(writer, "a\nb", null);
        controller.PopIndentation();
        controller.EndIgnoringIndentation();
        // what was pushed before ignoring applies throughout, and what is pushed afterward applies again
        controller.PushIndentation("    ");
        controller.Write(writer, "\nc", null);
        Assert.Equal("  a\n  b\n      c", writer.ToString());
    }

    [Fact]
    public void TestAnchorPointPushedWhileIgnoringRepeatsTheOneInEffect() {
        var controller = new AutoIndentWritingController("\n");
        using var writer = new StringWriter();
        controller.Write(writer, "ab", null);
        controller.PushAnchorPoint();
        controller.Write(writer, "cd", null);
        controller.BeginIgnoringIndentation();
        controller.PushAnchorPoint();
        controller.Write(writer, "\ne", null);
        Assert.Equal("abcd\n  e", writer.ToString());
    }

    [Fact]
    public void TestAnchorPointPushedWhileIgnoringWithoutOneInEffect() {
        var controller = new AutoIndentWritingController("\n");
        using var writer = new StringWriter();
        controller.Write(writer, "ab", null);
        controller.BeginIgnoringIndentation();
        controller.PushAnchorPoint();
        controller.Write(writer, "\nc", null);
        Assert.Equal("ab\nc", writer.ToString());
    }

    [Fact]
    public void TestCloneOfIgnoringControllerIgnoresIndentation() {
        var controller = new AutoIndentWritingController("\n");
        controller.BeginIgnoringIndentation();
        var clone = controller.Clone();
        using var writer = new StringWriter();
        clone.PushIndentation("  ");
        clone.Write(writer, "a\nb", null);
        Assert.Equal("a\nb", writer.ToString());
    }

}
