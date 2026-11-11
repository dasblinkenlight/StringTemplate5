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

}
