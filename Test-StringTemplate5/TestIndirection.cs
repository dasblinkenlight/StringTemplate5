using Xunit.Abstractions;

namespace Test_StringTemplate5;

public class TestIndirection : AbstractParserTester {

    public TestIndirection(ITestOutputHelper output) : base(output) {
    }

    [Fact]
    public void TestEarlyEval() {
        const string template = "<(name)>";
        var ctx = MakeRuntimeContext();
        ctx.Add("name", "Ter");
        const string expected = "Ter";
        var result = Render(template, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestIndirectTemplateInclude() {
        const string template = "<(name)()>";
        var ctx = MakeRuntimeContext();
        ctx.Add("name", "foo");
        const string expected = "bar";
        var result = Render(template, ctx, ("foo", "bar", []));
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestIndirectTemplateIncludeWithArgs() {
        const string template = "<(name)({1},{2})>";
        var ctx = MakeRuntimeContext();
        ctx.Add("name", "foo");
        const string expected = "12";
        var result = Render(template, ctx, ("foo", "<x><y>", ["x", "y"]));
        Assert.Equal(expected, result);
    }

#if false
    [Fact]
    public void TestIndirectCallWithPassThru() {
        // pass-through for dynamic template invocation is not supported by the
        // bytecode representation
        WriteFile(TmpDir, "t.stg",
            "t1(x) ::= \"<x>\"\n" +
            "main(x=\"hello\",t=\"t1\") ::= <<\n" +
            "<(t)(...)>\n" +
            ">>");
        var errors = new ErrorBuffer();
        var group = _templateFactory.CreateTemplateGroupFile(TmpDir + "/t.stg").WithErrorListener(errors).Build();
        var ctx = MakeRuntimeContext();

        var st = group.FindTemplate("main");
        Assert.Equal("t.stg 2:34: mismatched input '...' expecting RPAREN" + newline, errors.ToString());
        Assert.IsNull(st);
    }
#endif
    [Fact]
    public void TestIndirectTemplateIncludeViaTemplate() {
        const string template = "<(tname())()>";
        var ctx = MakeRuntimeContext();
        const string expected = "bar";
        var result = Render(template, ctx, ("tname", "foo", []), ("foo", "bar", []));
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestIndirectProp() {
        const string template = "<u.(propname)>: <u.name>";
        var ctx = MakeRuntimeContext();
        ctx.Add("u", new User(1, "parrt"));
        ctx.Add("propname", "id");
        const string expected = "1: parrt";
        var result = Render(template, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestIndirectMap() {
        const string template = "hi <names:(templateName)()>!";
        var ctx = MakeRuntimeContext();
        ctx.Add("names", "Ter");
        ctx.Add("names", "Tom");
        ctx.Add("names", "Sumana");
        ctx.Add("templateName", "a");
        const string expected = "hi [Ter][Tom][Sumana]!";
        var result = Render(template, ctx, ("a", "[<x>]", ["x"]));
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestNonStringDictLookup() {
        const string template = "<m.(intkey)>";
        var ctx = MakeRuntimeContext();
        var m = new Dictionary<int,string> {
            [36] = "foo"
        };
        ctx.Add("m", m);
        ctx.Add("intkey", 36);
        const string expected = "foo";
        var result = Render(template, ctx);
        Assert.Equal(expected, result);
    }

}
