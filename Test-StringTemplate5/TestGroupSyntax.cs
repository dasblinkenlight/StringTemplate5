using Xunit.Abstractions;

namespace Test_StringTemplate5;

public class TestGroupSyntax : AbstractGroupTester {

    public TestGroupSyntax(ITestOutputHelper output) : base(output) {
    }
#if null
    [Fact]
    public void TestSimpleGroup() {
        var templates = $"t() ::= <<foo>>{newline}";
        WriteFile(TmpDir, "t.stg", templates);
        var group = ParseGroup(Path.Combine(TmpDir, "t.stg"));
        var expected =
            "t() ::= <<" + newline +
            "foo"        + newline +
            ">>"         + newline;
        var result = group.Description;
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestEscapedQuote() {
        // setTest(ranges) ::= "<ranges; separator=\"||\">"
        // has to unescape the strings.
        var templates = $"setTest(ranges) ::= \"<ranges; separator=\\\"||\\\">\"{newline}";
        WriteFile(TmpDir, "t.stg", templates);
        var group = ParseGroup(Path.Combine(TmpDir, "t.stg"));
        var expected =
            "setTest(ranges) ::= <<" + newline +
            "<ranges; separator=\"||\">" + newline +
            ">>" + newline;
        var result = group.Description;
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestMultiTemplates() {
        var templates =
            "ta(x) ::= \"[<x>]\"" + newline +
            "duh() ::= <<hi there>>" + newline +
            "wow() ::= <<last>>" + newline;
        WriteFile(TmpDir, "t.stg", templates);
        var group = ParseGroup(Path.Combine(TmpDir, "t.stg"));
        var expected =
            "ta(x) ::= <<" + newline +
            "[<x>]" + newline +
            ">>" + newline +
            "duh() ::= <<" + newline +
            "hi there" + newline +
            ">>" + newline +
            "wow() ::= <<" + newline +
            "last" + newline +
            ">>" + newline;
        var result = group.Description;
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestSetDefaultDelimiters() {
        var templates =
            "delimiters \"<\", \">\"" +     newline +
            "ta(x) ::= \"[<x>]\"" +     newline;
        WriteFile(TmpDir, "t.stg", templates);
        var group = ParseGroup(Path.Combine(TmpDir, "t.stg"));
        var ctx = MakeRuntimeContext();
        var st = group.FindTemplate("ta");
        ctx.Add("x", "hi");
        const string expected = "[hi]";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestSetNonDefaultDelimiters() {
        var templates =
            "delimiters \"%\", \"%\"" +     newline +
            "ta(x) ::= \"[%x%]\"" +     newline;

        WriteFile(TmpDir, "t.stg", templates);
        var group = ParseGroup(Path.Combine(TmpDir, "t.stg"));
        var ctx = MakeRuntimeContext();
        var st = group.FindTemplate("ta");
        ctx.Add("x", "hi");
        const string expected = "[hi]";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestSingleTemplateWithArgs() {
        var templates =
            "t(a,b) ::= \"[<a>]\"" + newline;
        WriteFile(TmpDir, "t.stg", templates);
        var group = ParseGroup(Path.Combine(TmpDir, "t.stg"));
        var expected =
            "t(a,b) ::= <<" + newline +
            "[<a>]" + newline +
            ">>" + newline;
        var result = group.Description;
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestDefaultValues() {
        var templates = $"t(a={{def1}},b=\"def2\") ::= \"[<a>]\"{newline}";
        WriteFile(TmpDir, "t.stg", templates);
        var group = ParseGroup(Path.Combine(TmpDir, "t.stg"));
        var expected =
            "t(a={def1},b=\"def2\") ::= <<" + newline +
            "[<a>]" + newline +
            ">>" + newline;
        var result = group.Description;
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestDefaultValues2() {
        var templates = $"t(x, y, a={{def1}}, b=\"def2\") ::= \"[<a>]\"{newline}";
        WriteFile(TmpDir, "t.stg", templates);
        var group = ParseGroup(Path.Combine(TmpDir, "t.stg"));
        var expected =
            "t(x,y,a={def1},b=\"def2\") ::= <<" + newline +
            "[<a>]" + newline +
            ">>" + newline;
        var result = group.Description;
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestDefaultValueTemplateWithArg() {
        var templates = $"t(a={{x | 2*<x>}}) ::= \"[<a>]\"{newline}";
        WriteFile(TmpDir, "t.stg", templates);
        var group = ParseGroup(Path.Combine(TmpDir, "t.stg"));
        var expected =
            "t(a={x | 2*<x>}) ::= <<" + newline +
            "[<a>]" + newline +
            ">>" + newline;
        var result = group.Description;
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestDefaultValueBehaviorTrue() {
        var templates =
            "t(a=true) ::= <<\n" +
            "<a><if(a)>+<else>-<endif>\n" +
            ">>\n";

        WriteFile(TmpDir, "t.stg", templates);
        var group = ParseGroup(Path.Combine(TmpDir, "t.stg"));
        var ctx = MakeRuntimeContext();
        var st = group.FindTemplate("t");
        const string expected = "true+";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestDefaultValueBehaviorFalse() {
        const string templates =
            "t(a=false) ::= <<\n" +
            "<a><if(a)>+<else>-<endif>\n" +
            ">>\n";

        WriteFile(TmpDir, "t.stg", templates);
        var group = ParseGroup(Path.Combine(TmpDir, "t.stg"));
        var ctx = MakeRuntimeContext();
        var st = group.FindTemplate("t");
        const string expected = "false-";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestDefaultValueBehaviorEmptyTemplate() {
        const string templates =
            "t(a={}) ::= <<\n" +
            "<a><if(a)>+<else>-<endif>\n" +
            ">>\n";

        WriteFile(TmpDir, "t.stg", templates);
        var group = ParseGroup(Path.Combine(TmpDir, "t.stg"));
        var ctx = MakeRuntimeContext();
        var st = group.FindTemplate("t");
        const string expected = "+";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestDefaultValueBehaviorEmptyList() {
        const string templates =
            "t(a=[]) ::= <<\n" +
            "<a><if(a)>+<else>-<endif>\n" +
            ">>\n";

        WriteFile(TmpDir, "t.stg", templates);
        var group = ParseGroup(Path.Combine(TmpDir, "t.stg"));
        var ctx = MakeRuntimeContext();
        var st = group.FindTemplate("t");
        const string expected = "-";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestNestedTemplateInGroupFile() {
        var templates = $"t(a) ::= \"<a:{{x | <x:{{y | <y>}}>}}>\"{newline}";

        WriteFile(TmpDir, "t.stg", templates);
        var group = ParseGroup(Path.Combine(TmpDir, "t.stg"));
        var expected =
            "t(a) ::= <<" +     newline +
            "<a:{x | <x:{y | <y>}>}>" +     newline +
            ">>" +     newline;
        var result = group.Description;
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestNestedDefaultValueTemplate() {
        var templates = "t(a={x | <x:{y|<y>}>}) ::= \"ick\"" + newline;
        WriteFile(TmpDir, "t.stg", templates);
        var group = ParseGroup(Path.Combine(TmpDir, "t.stg"));
        var expected =
            "t(a={x | <x:{y|<y>}>}) ::= <<" + newline +
            "ick" + newline +
            ">>" + newline;
        var result = group.Description;
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestNestedDefaultValueTemplateWithEscapes() {
        var templates =
            "t(a={x | \\< <x:{y|<y>\\}}>}) ::= \"[<a>]\"" + newline;
        WriteFile(TmpDir, "t.stg", templates);
        var group = ParseGroup(Path.Combine(TmpDir, "t.stg"));
        var expected =
            @"t(a={x | \< <x:{y|<y>\}}>}) ::= <<" + newline +
            "[<a>]" + newline +
            ">>" + newline;
        var result = group.Description;
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestMessedUpTemplateDoesntCauseRuntimeError() {
        const string templates =
            "main(p) ::= <<\n" +
            "<f(x=\"abc\")>\n" +
            ">>\n" +
            "\n" +
            "f() ::= <<\n" +
            "<x>\n" +
            ">>\n";
        WriteFile(TmpDir, "t.stg", templates);
        var group = ParseGroup(Path.Combine(TmpDir, "t.stg"));
        var ctx = MakeRuntimeContext();
        var st = group.FindTemplate("main");
        Render(st, ctx);
        string[] expected = [
            "context [/main] 1:1 attribute x isn't defined",
            "context [/main] 1:1 passed 1 arg(s) to template /f with 0 declared arg(s)",
            "context [/main /f] 1:1 attribute x isn't defined"];
        Assert.Equal(expected, ErrorListener.Errors);
    }
#endif
}
