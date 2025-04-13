namespace Test_StringTemplate5;

public class TestIndirection : AbstractParserTester {

    public TestIndirection(ITestOutputHelper output) : base(output) {
    }

    [Fact]
    public void TestEarlyEval() {
        const string template = "<(name)>";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("name", "Ter")));
        const string expected = "Ter";
        var result = Render(template, ["name"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestIndirectTemplateInclude() {
        const string template = "<(name)()>";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("name", "foo")));
        UseAdditionalTemplates("""
            foo() ::= "bar"
            """);
        const string expected = "bar";
        var result = Render(template, ["name"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestIndirectTemplateIncludeWithArgs() {
        const string template = "<(name)({1},{2})>";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("name", "foo")));
        UseAdditionalTemplates("""
            foo(x, y) ::= "<x><y>"
            """);
        const string expected = "12";
        var result = Render(template, ["name"], ctx);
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
            >>
            """;
        var group = ParseGroup(templates);
        var st = group.FindTemplate("main");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext();
        var result = Render(st, ctx);
        const string expected = "hello";
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestIndirectTemplateIncludeViaTemplate() {
        const string template = "<(tname())()>";
        var ctx = MakeRuntimeContext();
        UseAdditionalTemplates("""
            tname() ::= "foo"
            foo() ::= "bar"
            """);
        const string expected = "bar";
        var result = Render(template, [], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestIndirectProp() {
        const string template = "<u.(propname)>: <u.name>";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("u", new User(1, "parrt")), ("propname", "id")));
        const string expected = "1: parrt";
        var result = Render(template, ["u", "propname"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestIndirectMap() {
        const string template = "hi <names:(templateName)()>!";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(
                ("names", "Ter"), ("names", "Tom"), ("names", "Sumana"),
                ("templateName", "a")));
        UseAdditionalTemplates("""
            a(x) ::= "[<x>]"
            """);
        const string expected = "hi [Ter][Tom][Sumana]!";
        var result = Render(template, ["names", "templateName"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestNonStringDictLookup() {
        const string template = "<m.(intkey)>";
        var m = new Dictionary<int,string> {
            [36] = "foo"
        };
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("m", m), ("intkey", 36)));
        const string expected = "foo";
        var result = Render(template, ["m", "intkey"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestIndirectTemplateLookupByTemplate() {
        const string templates = """
            main(data, name) ::= <<
            <data:(name)()>
            >>
            thisOne(x) ::= "[<x>]"
            theName() ::= "thisOne"
            """;
        var group = ParseGroup(templates);
        var st = group.FindTemplate("main");
        Assert.NotNull(st);
        var name = group.FindTemplate("theName");
        Assert.NotNull(name);
        var ctx = MakeRuntimeContext(
            runtimeVars: MakeRuntimeVariables(("data", new [] {1, 2, 3}), ("name", name)));
        var result = Render(st, ctx);
        const string expected = "[1][2][3]";
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestIndirectInvalidTemplateError() {
        const string template = "main(x) ::= << <(x)(x)> >>";
        var group = ParseGroup(template);
        var ctx = MakeRuntimeContext();
        var st = group.FindTemplate("main");
        Assert.NotNull(st);
        Render(st, ctx, expectErrors: true);
        Assert.Equal(["invalid template name specifier in indirect template invocation"], Errors);
    }

}
