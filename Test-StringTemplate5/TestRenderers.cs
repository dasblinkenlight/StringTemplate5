using System.Globalization;
using StringTemplate5;
using StringTemplate5.Runtime;
namespace Test_StringTemplate5;

public class TestRenderers : AbstractParserTester {

    public TestRenderers(ITestOutputHelper output) : base(output) {
    }

    [Fact]
    public void TestRendererForGroup() {
        const string template = "datetime: <dt> datetimeoffset: <dto>";
        var ctx = MakeRuntimeContext(
            attributeRendererLookup: MakeRendererLookup(
                (typeof(DateTime), Renderer.ForDate),
                (typeof(DateTimeOffset), Renderer.ForDate)),
            runtimeVars: MakeRuntimeVariables(
                ("dt", new DateTime(2005, 7, 5)),
                ("dto", new DateTimeOffset(new DateTime(2006, 8, 6)))));
        const string expecting = "datetime: 07/05/2005 00:00 datetimeoffset: 08/06/2006 00:00";
        var result = Render(template, ["dt", "dto"], ctx);
        Assert.Equal(expecting, result);
    }

    [Fact]
    public void TestRendererInvalidType() {
        const string template = "invalid: <dt>";
        var ctx = MakeRuntimeContext(
            attributeRendererLookup: MakeRendererLookup(
                (typeof(int), Renderer.ForDate)), // This is invalid
            runtimeVars: MakeRuntimeVariables(("dt", 123)));
        const string expecting = "invalid: ";
        var result = Render(template, ["created"], ctx, expectErrors: true);
        Assert.Equal(expecting, result);
        Assert.Equal(
            ["Error detected while running template <anonymous>: "+
             "Date renderer expects DateTime or DateTimeOffset"], Errors);
    }

    [Fact]
    public void TestRendererWithFormat() {
        const string template = " date: <created; format=\"yyyy.MM.dd\"> ";
        var ctx = MakeRuntimeContext(
            attributeRendererLookup: MakeRendererLookup(
                (typeof(DateTime), Renderer.ForDate),
                (typeof(DateTimeOffset), Renderer.ForDate)),
            runtimeVars: MakeRuntimeVariables(("created", new DateTime(2005, 7, 5))));
        const string expecting = " date: 2005.07.05 ";
        var result = Render(template, ["created"], ctx);
        Assert.Equal(expecting, result);
    }

    [Fact]
    public void TestRendererWithPredefinedFormat() {
        const string template = " datetime: <created; format=\"short\"> ";
        var ctx = MakeRuntimeContext(
            attributeRendererLookup: MakeRendererLookup(
                (typeof(DateTime), Renderer.ForDate),
                (typeof(DateTimeOffset), Renderer.ForDate)),
            runtimeVars: MakeRuntimeVariables(("created", new DateTime(2005, 7, 5))));
        const string expecting = " datetime: 07/05/2005 00:00 ";
        var result = Render(template, ["created"], ctx);
        Assert.Equal(expecting, result);
    }

    [Fact]
    public void TestRendererWithPredefinedFormat2() {
        const string template = " datetime: <created; format=\"full\"> ";
        var ctx = MakeRuntimeContext(
            attributeRendererLookup: MakeRendererLookup(
                (typeof(DateTime), Renderer.ForDate),
                (typeof(DateTimeOffset), Renderer.ForDate)),
            runtimeVars: MakeRuntimeVariables(("created", new DateTime(2005, 7, 5))));
        const string expecting = " datetime: Tuesday, 05 July 2005 00:00:00 ";
        var result = Render(template, ["created"], ctx);
        Assert.Equal(expecting, result);
    }

    [Fact]
    public void TestStringRendererWithPrintfFormat() {
        const string template = " <x; format=\"{0,6}\"> ";
        var ctx = MakeRuntimeContext(
            attributeRendererLookup: MakeRendererLookup((typeof(string), Renderer.ForString)),
            runtimeVars: MakeRuntimeVariables(("x", "hi")));
        const string expecting = "     hi ";
        var result = Render(template, ["x"], ctx);
        Assert.Equal(expecting, result);
    }

    [Fact]
    public void TestRendererWithFormatOnCall() {
        // the format renders the text that the called template writes
        const string template = " <t(); format=\"cap\"> ";
        var ctx = MakeRuntimeContext(
            attributeRendererLookup: MakeRendererLookup((typeof(string), Renderer.ForString)));
        UseAdditionalTemplates("""
            t() ::= "ack"
            """);
        const string expecting = " Ack ";
        var result = Render(template, [], ctx);
        Assert.Equal(expecting, result);
    }

    [Fact]
    public void TestRendererWithFormatOnMap() {
        // the format renders the text that each mapped template writes
        const string template = "The names: <names:{n | <n>!}; format=\"upper\">";
        var ctx = MakeRuntimeContext(
            attributeRendererLookup: MakeRendererLookup((typeof(string), Renderer.ForString)),
            runtimeVars: MakeRuntimeVariables(("names", "Ter"), ("names", "tom")));
        const string expecting = "The names: TER!TOM!";
        var result = Render(template, ["names"], ctx);
        Assert.Equal(expecting, result);
    }

    [Fact]
    public void TestRendererWithFormatAndListUpper() {
        const string template = "The names: <names; format=\"upper\">";
        var ctx = MakeRuntimeContext(
            attributeRendererLookup: MakeRendererLookup((typeof(string), Renderer.ForString)),
            runtimeVars: MakeRuntimeVariables(("names", "Ter"), ("names", "tom"), ("names", "Sriram")));
        const string expecting = "The names: TERTOMSRIRAM";
        var result = Render(template, ["names"], ctx);
        Assert.Equal(expecting, result);
    }

    [Fact]
    public void TestRendererWithFormatAndListLower() {
        const string template = "The names: <names; format=\"lower\">";
        var ctx = MakeRuntimeContext(
            attributeRendererLookup: MakeRendererLookup((typeof(string), Renderer.ForString)),
            runtimeVars: MakeRuntimeVariables(("names", "Ter"), ("names", "Tom"), ("names", "Sriram")));
        const string expecting = "The names: tertomsriram";
        var result = Render(template, ["names"], ctx);
        Assert.Equal(expecting, result);
    }

    [Fact]
    public void TestRendererWithFormatAndListNull() {
        const string template = "The names: <names; format=fmt>";
        var ctx = MakeRuntimeContext(
            attributeRendererLookup: MakeRendererLookup((typeof(string), Renderer.ForString)),
            runtimeVars: MakeRuntimeVariables(("names", "Ter"), ("names", "Tom"), ("names", "Sriram"), ("fmt", null)));
        const string expecting = "The names: TerTomSriram";
        var result = Render(template, ["names", "fmt"], ctx);
        Assert.Equal(expecting, result);
    }

    [Fact]
    public void TestRendererWithFormatAndSeparator() {
        const string template =
            "The names: <names; separator=\" and \", format=\"upper\">";
        var ctx = MakeRuntimeContext(
            attributeRendererLookup: MakeRendererLookup((typeof(string), Renderer.ForString)),
            runtimeVars: MakeRuntimeVariables(("names", "ter"), ("names", "tom"), ("names", "sriram")));
        const string expecting = "The names: TER and TOM and SRIRAM";
        var result = Render(template, ["names"], ctx);
        Assert.Equal(expecting, result);
    }

    [Fact]
    public void TestRendererWithFormatAndSeparatorAndNull() {
        const string template =
            "The names: <names; separator=\" and \", null=\"n/a\", format=\"upper\">";
        var names = new List<string?> { "ter", null, "sriram" };
        var ctx = MakeRuntimeContext(
            attributeRendererLookup: MakeRendererLookup((typeof(string), Renderer.ForString)),
            runtimeVars: MakeRuntimeVariables(("names", names)));
        const string expecting = "The names: TER and N/A and SRIRAM";
        var result = Render(template, ["names"], ctx);
        Assert.Equal(expecting, result);
    }

    [Fact]
    public void TestStringRendererWithFormatCap() {
        const string template = " <x; format=\"cap\"> ";
        var ctx = MakeRuntimeContext(
            attributeRendererLookup: MakeRendererLookup((typeof(string), Renderer.ForString)),
            runtimeVars: MakeRuntimeVariables(("x", "hi")));
        const string expecting = " Hi ";
        var result = Render(template, ["x"], ctx);
        Assert.Equal(expecting, result);
    }

    [Fact]
    public void TestStringRendererWithTemplateIncludeCap() {
        // must toString the t() ref before applying format
        const string template = " <(t()); format=\"cap\"> ";
        var ctx = MakeRuntimeContext(
            attributeRendererLookup: MakeRendererLookup((typeof(string), Renderer.ForString)));
        UseAdditionalTemplates("""
            t() ::= "ack"
            """);
        const string expecting = " Ack ";
        var result = Render(template, [], ctx);
        Assert.Equal(expecting, result);
    }

    [Fact]
    public void TestStringRendererWithSubtemplateIncludeCap() {
        // must toString the {ack} ref before applying format
        const string template = " <({ack}); format=\"cap\"> ";
        var ctx = MakeRuntimeContext(
            attributeRendererLookup: MakeRendererLookup((typeof(string), Renderer.ForString)));
        const string expecting = " Ack ";
        var result = Render(template, [], ctx);
        Assert.Equal(expecting, result);
    }

    [Theory]
    [InlineData("", " ")]
    [InlineData("ab", " Ab ")]
    public void TestStringRendererWithFormatCapEmptyValue(string x, string expecting) {
        // the leading space is the indentation of the expression, which is written only with what the expression
        // writes: an empty value leaves only the trailing space
        const string template = " <x; format=\"cap\"> ";
        var ctx = MakeRuntimeContext(
            attributeRendererLookup: MakeRendererLookup((typeof(string), Renderer.ForString)),
            runtimeVars: MakeRuntimeVariables(("x", x)));
        var result = Render(template, ["x"], ctx);
        Assert.Equal(expecting, result);
    }

    [Fact]
    public void TestStringRendererWithFormatUrlEncode() {
        const string template = " <x; format=\"url-encode\"> ";
        var ctx = MakeRuntimeContext(
            attributeRendererLookup: MakeRendererLookup((typeof(string), Renderer.ForString)),
            runtimeVars: MakeRuntimeVariables(("x", "a b")));
        const string expecting = " a+b ";
        var result = Render(template, ["x"], ctx);
        Assert.Equal(expecting, result);
    }

    [Fact]
    public void TestStringRendererWithFormatXmlEncode() {
        const string template = " <x; format=\"xml-encode\"> ";
        var ctx = MakeRuntimeContext(
            attributeRendererLookup: MakeRendererLookup((typeof(string), Renderer.ForString)),
            runtimeVars: MakeRuntimeVariables(("x", "a<b> &\t\b")));
        const string expecting = " a&lt;b&gt; &amp;\t\b ";
        var result = Render(template, ["x"], ctx);
        Assert.Equal(expecting, result);
    }

    [Fact]
    public void TestStringRendererWithFormatXmlEncodeNull() {
        const string template = " <x; format=\"xml-encode\"> ";
        var ctx = MakeRuntimeContext(
            attributeRendererLookup: MakeRendererLookup((typeof(string), Renderer.ForString)),
            runtimeVars: MakeRuntimeVariables(("x", null)));
        const string expecting = " ";
        var result = Render(template, ["x"], ctx);
        Assert.Equal(expecting, result);
    }

    [Fact]
    public void TestNumberRendererWithPrintfFormat() {
        //string templates = "foo(x,y) ::= << <x; format=\"%d\"> <y; format=\"%2.3f\"> >>\n";
        const string template = " <x; format=\"{0}\"> <y; format=\"{0:0.000}\"> ";
        var ctx = MakeRuntimeContext(
            attributeRendererLookup: MakeRendererLookup(
                (typeof(int), Renderer.ForNumber),
                (typeof(double), Renderer.ForNumber)),
            runtimeVars: MakeRuntimeVariables(("x", -2100), ("y", 3.14159)));
        const string expecting = " -2100 3.142 ";
        var result = Render(template, ["x", "y"], ctx);
        Assert.Equal(expecting, result);
    }

    [Fact]
    public void TestInstanceofRenderer() {
        const string template = "numbers: <x>, <y>; <z>";
        var ctx = MakeRuntimeContext(
            attributeRendererLookup: MakeRendererLookup(
                (typeof(int), Renderer.ForNumber),
                (typeof(double), Renderer.ForNumber)),
            runtimeVars: MakeRuntimeVariables(("x", -2100), ("y", 3.14159), ("z", "hi")));
        const string expecting = "numbers: -2100, 3.14159; hi";
        var result = Render(template, ["x", "y", "z"], ctx);
        Assert.Equal(expecting, result);
    }

    [Fact]
    public void TestLocaleWithNumberRenderer() {
        const string template = " <x; format=\"{0:#,#}\"> <y; format=\"{0:0.000}\"> ";
        var ctx = MakeRuntimeContext(
                culture:new CultureInfo("pl"),
            attributeRendererLookup: MakeRendererLookup(
                (typeof(int), Renderer.ForNumber),
                (typeof(double), Renderer.ForNumber)),
            runtimeVars: MakeRuntimeVariables(("x", -2100), ("y", 3.14159)));
        // Polish uses ' ' (ASCII 160) for ',' and ',' for '.'
        const string expecting = " -2 100 3,142 "; // Ê
        var result = Render(template, ["x", "y"], ctx);
        Assert.Equal(expecting, result);
    }

    private static AttributeRendererLookupDelegate MakeRendererLookup(params (Type Type, AttributeRendererDelegate Delegate)[] registrations) {
        var res = new TypeRegistry<AttributeRendererDelegate>();
        foreach (var registration in registrations) {
            res.Add(registration.Type, registration.Delegate);
        }
        return res.TryGetValue;
    }

}
