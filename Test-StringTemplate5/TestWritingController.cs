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
        controller.Write(writer, "abc");
        controller.Write(writer, "d", "\r\n");
        Assert.Equal("abc\nd", writer.ToString());
    }

    [Fact]
    public void TestTextAfterWrapIsIndented() {
        var controller = new AutoIndentWritingController("\n", lineWidth: 3);
        using var writer = new StringWriter();
        controller.PushIndentation("  ");
        controller.Write(writer, "abc");
        controller.Write(writer, "d", "\n");
        Assert.Equal("  abc\n  d", writer.ToString());
    }

    [Fact]
    public void TestWrapThatNothingFollowsLeavesNoIndentation() {
        // the indentation after the wrap is written with the next character; here the next one is a newline
        var controller = new AutoIndentWritingController("\n", lineWidth: 3);
        using var writer = new StringWriter();
        controller.PushIndentation("  ");
        controller.Write(writer, "abc");
        controller.Write(writer, "", "\n");
        controller.Write(writer, "\n");
        Assert.Equal("  abc\n\n", writer.ToString());
    }

    [Fact]
    public void TestIndentationWiderThanLineWidth() {
        // a wrap cannot make a line shorter than its indentation: each item goes on a line of its own, past the
        // width; an empty item after a wrap leaves the line empty, so the next item does not wrap again
        var controller = new AutoIndentWritingController("\n", lineWidth: 3);
        using var writer = new StringWriter();
        controller.PushIndentation("    ");
        controller.Write(writer, "a", "\n");
        controller.Write(writer, "", "\n");
        controller.Write(writer, "b", "\n");
        controller.Write(writer, "c", "\n");
        Assert.Equal("    a\n    b\n    c", writer.ToString());
    }

    [Theory]
    [InlineData(3, "ab,\ncd")]
    [InlineData(10, "ab, cd")]
    public void TestSeparatorEndBeforeWrap(int lineWidth, string expected) {
        // the space at the end of the separator is dropped if the next item wraps, and written if it does not
        var controller = new AutoIndentWritingController("\n", lineWidth);
        using var writer = new StringWriter();
        controller.Write(writer, "ab");
        controller.WriteSeparator(writer, ", ", "\n");
        controller.Write(writer, "cd", "\n");
        Assert.Equal(expected, writer.ToString());
    }

    [Fact]
    public void TestSeparatorEndBeforeItemThatWritesNothing() {
        // an item that writes nothing does not wrap, so the end of the separator is written after it
        var controller = new AutoIndentWritingController("\n", lineWidth: 3);
        using var writer = new StringWriter();
        controller.Write(writer, "ab");
        controller.WriteSeparator(writer, ", ", "\n");
        Assert.Equal(1, controller.WritePendingSeparatorEnd(writer));
        Assert.Equal("ab, ", writer.ToString());
    }

    [Fact]
    public void TestCloneDoesNotApplyAnchors() {
        // the clone's output is written through the original controller, which applies the anchors;
        // the clone itself must not indent new lines to them
        var controller = new AutoIndentWritingController("\n");
        using var writer = new StringWriter();
        controller.Write(writer, "ab");
        controller.PushAnchorPoint();
        var clone = controller.Clone();
        using var cloneWriter = new StringWriter();
        clone.Write(cloneWriter, "x\ny");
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
        controller.Write(writer, "a\nb");
        controller.PopIndentation();
        controller.EndIgnoringIndentation();
        // what was pushed before ignoring applies throughout, and what is pushed afterward applies again
        controller.PushIndentation("    ");
        controller.Write(writer, "\nc");
        Assert.Equal("  a\n  b\n      c", writer.ToString());
    }

    [Fact]
    public void TestAnchorPointPushedWhileIgnoringRepeatsTheOneInEffect() {
        var controller = new AutoIndentWritingController("\n");
        using var writer = new StringWriter();
        controller.Write(writer, "ab");
        controller.PushAnchorPoint();
        controller.Write(writer, "cd");
        controller.BeginIgnoringIndentation();
        controller.PushAnchorPoint();
        controller.Write(writer, "\ne");
        Assert.Equal("abcd\n  e", writer.ToString());
    }

    [Fact]
    public void TestAnchorPointPushedWhileIgnoringWithoutOneInEffect() {
        var controller = new AutoIndentWritingController("\n");
        using var writer = new StringWriter();
        controller.Write(writer, "ab");
        controller.BeginIgnoringIndentation();
        controller.PushAnchorPoint();
        controller.Write(writer, "\nc");
        Assert.Equal("ab\nc", writer.ToString());
    }

    [Fact]
    public void TestCloneOfIgnoringControllerIgnoresIndentation() {
        var controller = new AutoIndentWritingController("\n");
        controller.BeginIgnoringIndentation();
        var clone = controller.Clone();
        using var writer = new StringWriter();
        clone.PushIndentation("  ");
        clone.Write(writer, "a\nb");
        Assert.Equal("a\nb", writer.ToString());
    }

}
