namespace Test_StringTemplate5;

public class TestScopes : AbstractParserTester {

    public TestScopes(ITestOutputHelper output) : base(output) {
    }

    [Fact]
    public void TestSeesEnclosingAttr() {
        const string templates = """
            t(x,y) ::= "<u()>"
            u() ::= "<x><y>"
            """;
        var group = ParseGroup(templates);
        var st = group.FindTemplate("t");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("x", "x"), ("y", "y")))
            .WithTemplatesInGroup(group);
        var result = Render(st, ctx);
        const string expected = "xy";
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestMissingArg() {
        const string templates = """
            t() ::= "<u()>"
            u(z) ::= ""
            """;
        var group = ParseGroup(templates);
        var st = group.FindTemplate("t");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("x", "x"), ("y", "y")))
            .WithTemplatesInGroup(group);
        Render(st, ctx, expectErrors: true);
        Assert.Equal(["passed 0 arg(s) to template u with 1 declared arg(s)"], Errors);
    }

    [Fact]
    public void TestUnknownAttr() {
        const string templates = """
            t() ::= "<x>"
            """;
        var group = ParseGroup(templates);
        var st = group.FindTemplate("t");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext().WithTemplatesInGroup(group);
        Render(st, ctx, expectErrors: true);
        Assert.Equal(["attribute x isn't defined"], Errors);
    }

    [Fact]
    public void TestArgWithSameNameAsEnclosing() {
        const string templates = """
            t(x,y) ::= "<u(x)>"
            u(y) ::= "<x><y>"
            """;
        var group = ParseGroup(templates);
        var st = group.FindTemplate("t");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("x", "x"), ("y", "y")))
            .WithTemplatesInGroup(group);
        var result = Render(st, ctx, expectErrors: true);
        const string expected = "xx";
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestIndexAttrVisibleEverywhere() {
        const string templates = """
            t(names) ::= "<names:{n | <u(n)>}>"
            u(x) ::= "<i>:<x>"
            """;
        var group = ParseGroup(templates);
        var st = group.FindTemplate("t");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("names", "Ter")))
            .WithTemplatesInGroup(group);
        var result = Render(st, ctx, expectErrors: true);
        const string expected = "1:Ter";
        Assert.Equal(expected, result);
    }

}
