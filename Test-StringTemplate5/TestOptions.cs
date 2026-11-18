namespace Test_StringTemplate5;

public class TestOptions : AbstractParserTester {

    public TestOptions(ITestOutputHelper output) : base(output) {
    }

    [Fact]
    public void TestSeparator() {
        const string template = "hi <name; separator=\", \">!";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(
            ("name", "Ter"), ("name", "Tom"), ("name", "Sumana")));
        const string expected = "hi Ter, Tom, Sumana!";
        var result = Render(template, ["name"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestSeparatorWithSpaces() {
        const string template = "hi <name; separator= \", \">!";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(
            ("name", "Ter"), ("name", "Tom"), ("name", "Sumana")));
        const string expected = "hi Ter, Tom, Sumana!";
        var result = Render(template, ["name"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestAttrSeparator() {
        const string template = "hi <name; separator=sep>!";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(
            ("sep", ", "), ("name", "Ter"), ("name", "Tom"), ("name", "Sumana")));
        const string expected = "hi Ter, Tom, Sumana!";
        var result = Render(template, ["name", "sep"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestIncludeSeparator() {
        const string template = "hi <name; separator=foo()>!";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(
             ("sep", ", "), ("name", "Ter"), ("name", "Tom"), ("name", "Sumana")));
        UseAdditionalTemplates("""
            foo() ::= "|"
            """);
        const string expected = "hi Ter|Tom|Sumana!";
        var result = Render(template, ["name"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestSubtemplateSeparator() {
        const string template = "hi <name; separator={<sep> _}>!";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(
            ("sep", ","), ("name", "Ter"), ("name", "Tom"), ("name", "Sumana")));
        const string expected = "hi Ter, _Tom, _Sumana!";
        var result = Render(template, ["name", "sep"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestSeparatorWithNullFirstValueAndNullOption() {
        const string template = "hi <name; null=\"n/a\", separator=\", \">!";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(
            ("name", null), ("name", "Tom"), ("name", "Sumana")));
        const string expected = "hi n/a, Tom, Sumana!";
        var result = Render(template, ["name"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestSeparatorWithNull2ndValueAndNullOption() {
        const string template = "hi <name; null=\"n/a\", separator=\", \">!";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(
            ("name", "Ter"), ("name", null), ("name", "Sumana")));
        const string expected = "hi Ter, n/a, Sumana!";
        var result = Render(template, ["name"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestNullValueAndNullOption() {
        const string template = "<name; null=\"n/a\">";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("name", null)));
        const string expected = "n/a";
        var result = Render(template, ["name"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestListApplyWithNullValueAndNullOption() {
        const string template = "<name:{n | <n>}; null=\"n/a\">";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(
            ("name", "Ter"), ("name", null), ("name", "Sumana")));
        const string expected = "Tern/aSumana";
        var result = Render(template, ["name"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestDoubleListApplyWithNullValueAndNullOption() {
        // first apply sends [Template, null, Template] to second apply, which puts [] around
        // the value.  This verifies that null not blank comes out of first apply
        // since we don't get [null].
        const string template = "<name:{n | <n>}:{n | [<n>]}; null=\"n/a\">";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(
            ("name", "Ter"), ("name", null), ("name", "Sumana")));
        const string expected = "[Ter]n/a[Sumana]";
        var result = Render(template, ["name"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestMissingValueAndNullOption() {
        const string template = "<name; null=\"n/a\">";
        var ctx = MakeRuntimeContext();
        const string expected = "n/a";
        var result = Render(template, ["name"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestOptionDoesntApplyToNestedTemplate() {
        const string template = "<foo(zippo); null=\"n/a\">";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("zippo", null)));
        UseAdditionalTemplates("""
            foo(zippo) ::= "<zippo>"
            """);
        var result = Render(template, ["zippo"], ctx);
        Assert.Equal(string.Empty, result);
    }

    [Fact]
    public void TestIllegalOption() {
        const string template = "<name; bad=\"ugly\">";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("name", "Ter")));
        const string expected1 = "Ter";
        var result = Render(template, ["name"], ctx, expectErrors: true);
        Assert.Equal(expected1, result);
        Assert.Equal(["<anonymous> 0:7: no such option: bad"], Errors);
    }

    [Fact]
    public void TestMissingDefaultError() {
        const string template = "hi <name; separator>!";
        var ctx = MakeRuntimeContext();
        Render(template, ["name"], ctx, expectErrors: true);
        Assert.Equal(["<anonymous> 0:10: option separator does not have a default; needs a value"], Errors);
    }

}
