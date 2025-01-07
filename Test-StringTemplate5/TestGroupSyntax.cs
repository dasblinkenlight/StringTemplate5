using Xunit.Abstractions;

namespace Test_StringTemplate5;

public class TestGroupSyntax : AbstractGroupTester {

    public TestGroupSyntax(ITestOutputHelper output) : base(output) {
    }

    [Fact]
    public void TestSimpleGroup() {
        const string templates = "t() ::= <<foo>>";
        WriteFile(TmpDir, "t.stg", templates);
        var group = ParseGroup(Path.Combine(TmpDir, "t.stg"));
        const string expected = """
            t() ::= <<
            foo
            >>

            """;
        var result = group.Description;
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestEscapedQuote() {
        // setTest(ranges) ::= "<ranges; separator=\"||\">"
        // has to unescape the strings.
        const string templates = "setTest(ranges) ::= \"<ranges; separator=\\\"||\\\">\"";
        WriteFile(TmpDir, "t.stg", templates);
        var group = ParseGroup(Path.Combine(TmpDir, "t.stg"));
        const string expected = """
            setTest(ranges) ::= <<
            <ranges; separator="||">
            >>

            """;
        var result = group.Description;
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestMultiTemplates() {
        const string templates = """
            ta(x) ::= "[<x>]"
            duh() ::= <<hi there>>
            wow() ::= <<last>>
            """;
        WriteFile(TmpDir, "t.stg", templates);
        var group = ParseGroup(Path.Combine(TmpDir, "t.stg"));
        const string expected = """
            ta(x) ::= <<
            [<x>]
            >>
            duh() ::= <<
            hi there
            >>
            wow() ::= <<
            last
            >>

            """;
        var result = group.Description;
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestSetDefaultDelimiters() {
        const string templates = """
            delimiters "<", ">"
            ta(x) ::= "[<x>]"
            """;
        WriteFile(TmpDir, "t.stg", templates);
        var group = ParseGroup(Path.Combine(TmpDir, "t.stg"));
        var ctx = MakeRuntimeContext(group:group);
        var st = group.FindTemplate("ta");
        Assert.NotNull(st);
        ctx.Add("x", "hi");
        const string expected = "[hi]";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestSetNonDefaultDelimiters() {
        const string templates = """
            delimiters "%", "%"
            ta(x) ::= "[%x%]"
            """;
        WriteFile(TmpDir, "t.stg", templates);
        var group = ParseGroup(Path.Combine(TmpDir, "t.stg"));
        var ctx = MakeRuntimeContext(group:group);
        var st = group.FindTemplate("ta");
        Assert.NotNull(st);
        ctx.Add("x", "hi");
        const string expected = "[hi]";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestSingleTemplateWithArgs() {
        const string templates = "t(a,b) ::= \"[<a>]\"";
        WriteFile(TmpDir, "t.stg", templates);
        var group = ParseGroup(Path.Combine(TmpDir, "t.stg"));
        const string expected = """
            t(a,b) ::= <<
            [<a>]
            >>

            """;
        var result = group.Description;
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestDefaultValues() {
        const string templates = "t(a={def1},b=\"def2\") ::= \"[<a>]\"";
        WriteFile(TmpDir, "t.stg", templates);
        var group = ParseGroup(Path.Combine(TmpDir, "t.stg"));
        const string expected = """
            t(a={def1},b="def2") ::= <<
            [<a>]
            >>

            """;
        var result = group.Description;
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestDefaultValues2() {
        const string templates = "t(x, y, a={def1}, b=\"def2\") ::= \"[<a>]\"";
        WriteFile(TmpDir, "t.stg", templates);
        var group = ParseGroup(Path.Combine(TmpDir, "t.stg"));
        const string expected = """
        t(x,y,a={def1},b="def2") ::= <<
        [<a>]
        >>

        """;
        var result = group.Description;
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestDefaultValueTemplateWithArg() {
        const string templates = "t(a={x | 2*<x>}) ::= \"[<a>]\"";
        WriteFile(TmpDir, "t.stg", templates);
        var group = ParseGroup(Path.Combine(TmpDir, "t.stg"));
        var expected ="""
           t(a={x | 2*<x>}) ::= <<
           [<a>]
           >>

           """;
        var result = group.Description;
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestDefaultValueBehaviorTrue() {
        const string templates = """
            t(a=true) ::= <<
            <a><if(a)>+<else>-<endif>
            >>
            """;
        WriteFile(TmpDir, "t.stg", templates);
        var group = ParseGroup(Path.Combine(TmpDir, "t.stg"));
        var ctx = MakeRuntimeContext(group:group);
        var st = group.FindTemplate("t");
        Assert.NotNull(st);
        const string expected = "true+";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestDefaultValueBehaviorFalse() {
        const string templates = """
            t(a=false) ::= <<
            <a><if(a)>+<else>-<endif>
            >>
            """;
        WriteFile(TmpDir, "t.stg", templates);
        var group = ParseGroup(Path.Combine(TmpDir, "t.stg"));
        var ctx = MakeRuntimeContext(group:group);
        var st = group.FindTemplate("t");
        Assert.NotNull(st);
        const string expected = "false-";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestDefaultValueBehaviorEmptyTemplate() {
        const string templates = """
            t(a={}) ::= <<
            <a><if(a)>+<else>-<endif>
            >>
            """;
        WriteFile(TmpDir, "t.stg", templates);
        var group = ParseGroup(Path.Combine(TmpDir, "t.stg"));
        var ctx = MakeRuntimeContext(group:group);
        var st = group.FindTemplate("t");
        Assert.NotNull(st);
        const string expected = "+";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestDefaultValueBehaviorEmptyList() {
        const string templates = """
            t(a=[]) ::= <<
            <a><if(a)>+<else>-<endif>
            >>
            """;
        WriteFile(TmpDir, "t.stg", templates);
        var group = ParseGroup(Path.Combine(TmpDir, "t.stg"));
        var ctx = MakeRuntimeContext(group:group);
        var st = group.FindTemplate("t");
        Assert.NotNull(st);
        const string expected = "-";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestNestedTemplateInGroupFile() {
        const string templates = "t(a) ::= \"<a:{x | <x:{y | <y>}>}>\"";
        WriteFile(TmpDir, "t.stg", templates);
        var group = ParseGroup(Path.Combine(TmpDir, "t.stg"));
        const string expected = """
            t(a) ::= <<
            <a:{x | <x:{y | <y>}>}>
            >>

            """;
        var result = group.Description;
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestNestedDefaultValueTemplate() {
        const string templates = "t(a={x | <x:{y|<y>}>}) ::= \"ick\"";
        WriteFile(TmpDir, "t.stg", templates);
        var group = ParseGroup(Path.Combine(TmpDir, "t.stg"));
        const string expected = """
            t(a={x | <x:{y|<y>}>}) ::= <<
            ick
            >>
            
            """;
        var result = group.Description;
        Assert.Equal(expected, result);
    }

    [Fact (Skip = "Fix this")]
    public void TestNestedDefaultValueTemplateWithEscapes() {
        const string templates = """
            t(a={x | \< <x:{y|<y>\}}>}) ::= "[<a>]"
            """;
        WriteFile(TmpDir, "t.stg", templates);
        var group = ParseGroup(Path.Combine(TmpDir, "t.stg"));
        const string expected = """
            t(a={x | \< <x:{y|<y>\}}>}) ::= <<
            [<a>]
            >>

            """;
        var result = group.Description;
        Assert.Equal(expected, result);
    }

    [Fact (Skip = "Fix this")]
    public void TestMessedUpTemplateDoesntCauseRuntimeError() {
        const string templates = """
            main(p) ::= <<
            <f(x="abc")>
            >>

            f() ::= <<
            <x>
            >>
            """;
        WriteFile(TmpDir, "t.stg", templates);
        var group = ParseGroup(Path.Combine(TmpDir, "t.stg"));
        var ctx = MakeRuntimeContext(group:group);
        var st = group.FindTemplate("main");
        Assert.NotNull(st);
        Render(st, ctx, expectErrors: true);
        string[] expected = [
            "context [/main] 1:1 attribute x isn't defined",
            "context [/main] 1:1 passed 1 arg(s) to template /f with 0 declared arg(s)",
            "context [/main /f] 1:1 attribute x isn't defined"];
        Assert.Equal(expected, ErrorListener.Errors);
    }


    [Fact]
    public void TestZipRotateExtraArgs() {
        const string templates = """
            main(x, y) ::= <<
            < x, y : a("#"), b("@"), c("$") : d("RRR") >
            >>
            a(z, x, y) ::= "A(<x>~<y>~<z>)"
            b(z, x, y) ::= "B(<x>+<y>+<z>)"
            c(z, x, y) ::= "C(<x>-<y>-<z>)"
            d(y, x) ::= <%
            D(<x>|<y>)
            %>
            """;
        WriteFile(TmpDir, "t.stg", templates);
        var group = ParseGroup(Path.Combine(TmpDir, "t.stg"));
        var ctx = MakeRuntimeContext(group:group);
        ctx.Add("x", "1");
        ctx.Add("x", "2");
        ctx.Add("x", "3");
        ctx.Add("x", "4");
        ctx.Add("x", "5");
        ctx.Add("x", "6");
        ctx.Add("y", "a");
        ctx.Add("y", "s");
        ctx.Add("y", "d");
        ctx.Add("y", "f");
        const string expected = """
            D(A(1~a~#)|RRR)
            D(B(2+s+@)|RRR)
            D(C(3-d-$)|RRR)
            D(A(4~f~#)|RRR)
            D(B(5++@)|RRR)
            D(C(6--$)|RRR)

            """;
        var st = group.FindTemplate("main");
        Assert.NotNull(st);
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

}
