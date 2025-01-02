using Xunit.Abstractions;

namespace Test_StringTemplate5;

public class TestIndirection : AbstractGroupTester {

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

    [Fact]
    public void TestIndirectCallWithPassThru() {
        // pass-through for dynamic template invocation is not supported by the
        // bytecode representation
        const string templates = """
            t1(x) ::= "<x>"
            main(x="hello",t="t1") ::= <<
            <(t)(...)>
            >>")
            """;
        WriteFile(TmpDir, "test.stg", templates);
        var group = ParseGroup(Path.Combine(TmpDir, "test.stg"));
        var st = group.FindTemplate("main");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(group:group);
        var result = Render(st, ctx);
        const string expected = "hello";
        Assert.Equal(expected, result);
    }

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
