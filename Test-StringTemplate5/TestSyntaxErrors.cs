using Xunit.Abstractions;

namespace Test_StringTemplate5;

public class TestSyntaxErrors : AbstractGroupTester {

    public TestSyntaxErrors(ITestOutputHelper output) : base(output) {
    }

    [Fact]
    public void TestEmptyExpr() {
        const string template = " <> ";
        CompileTemplate(template, "test", []);
        const string expected = "test 0:0: mismatched input ' ' expecting <EOF>";
        Assert.Equal([expected], ErrorListener.Errors);
    }

    [Fact]
    public void TestIt() {
        const string templates = """
            main() ::= <<
            <@r>a<@end>
            <@r()>
            >>
            """;
        WriteFile(TmpDir, "g.stg", templates);
        var group = ParseGroup(Path.Combine(TmpDir, "g.stg"));
        var ctx = MakeRuntimeContext(group: group);
        Assert.Empty(ErrorListener.Errors);

        var template = group.FindTemplate("main");
        Assert.NotNull(template);
        var expected = $"a{Environment.NewLine}a";
        var result = Render(template, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestEmptyExpr2() {
        const string template = "hi <> ";
        CompileTemplate(template, "test", []);
        const string expected = "test 0:3: mismatched input '<' expecting <EOF>";
        Assert.Equal([expected], ErrorListener.Errors);
    }

    [Fact]
    public void TestUnterminatedExpr() {
        const string template = "hi <t()$";
        CompileTemplate(template, "test", []);
        string[] expected = [
            "test 0:-1: invalid character '$'",
            "test 0:-1: invalid character '<EOF>'",
            "test 0:7: mismatched input '$' expecting {SEMI, RDELIM}"
        ];
        Assert.Equal(expected, ErrorListener.Errors);
    }

    [Fact]
    public void TestWeirdChar() {
        const string template = "   <*>";
        CompileTemplate(template, "test", []);
        string[] expected = [
            "test 0:-1: invalid character '*'",
            "test 0:0: mismatched input '   ' expecting <EOF>"
        ];
        Assert.Equal(expected, ErrorListener.Errors);
    }

    [Fact]
    public void TestWeirdChar2() {
        const string template = "\n<\\\n";
        CompileTemplate(template, "test", []);
        string[] expected = [
            "test 0:-1: invalid escape sequence '\\\n'",
            "test 0:-1: unexpected character '<EOF>' (was expecting '>')"
        ];
        Assert.Equal(expected, ErrorListener.Errors);
    }

    [Fact]
    public void TestValidButOutOfPlaceChar() {
        const string templates = "foo() ::= <<hi <.> mom>>\n";
        WriteFile(TmpDir, "g.stg", templates);
        ParseGroup(Path.Combine(TmpDir, "g.stg"));
        const string expected = "g.stg 0:3: mismatched input '<' expecting <EOF>";
        Assert.Equal([expected], ErrorListener.Errors);
    }

    [Fact]
    public void TestValidButOutOfPlaceCharOnDifferentLine() {
        const string templates = """
            foo() ::= "hi <
            .> mom

            """;
        WriteFile(TmpDir, "g.stg", templates);
        ParseGroup(Path.Combine(TmpDir, "g.stg"));
        const string expected = "g.stg 3:0: missing {STRING, BIGSTRING, BIGSTRING_NO_NL} at '<EOF>'";
        Assert.Equal([expected], ErrorListener.Errors);
    }

    [Fact]
    public void TestErrorInNestedTemplate() {
        const string templates = """
            foo() ::= "hi <name:{[<aaa.bb!>]}> mom"

            """;
        WriteFile(TmpDir, "g.stg", templates);
        ParseGroup(Path.Combine(TmpDir, "g.stg"));
        string[] expected = [
            "g.stg 0:18: no viable alternative at input ':{[<aaa.bb!'",
            "g.stg 0:18: extraneous input '!' expecting {SEMI, RDELIM}",
            "g.stg 0:21: mismatched input '}' expecting <EOF>"
        ];
        Assert.Equal(expected, ErrorListener.Errors);
    }

    [Fact]
    public void TestEOFInExpr() {
        const string templates = """
           foo() ::= "hi <name:{x|[<aaa.bb>]}"

           """;
        WriteFile(TmpDir, "g.stg", templates);
        ParseGroup(Path.Combine(TmpDir, "g.stg"));
        string[] expected = [
            "g.stg 0:23: no viable alternative at input ':{x|[<aaa.bb>]}'",
            "g.stg 0:22: extraneous input '}' expecting <EOF>"
        ];
        Assert.Equal(expected, ErrorListener.Errors);
    }

    [Fact]
    public void TestEOFInExpr2() {
        const string templates = "foo() ::= \"hi <name:{x|[<aaa.bb>]}\"\n";
        WriteFile(TmpDir, "g.stg", templates);
        ParseGroup(Path.Combine(TmpDir, "g.stg"));
        string[] expected = [
            "g.stg 0:23: no viable alternative at input ':{x|[<aaa.bb>]}'",
            "g.stg 0:22: extraneous input '}' expecting <EOF>"
        ];
        Assert.Equal(expected, ErrorListener.Errors);
    }

    [Fact]
    public void TestEOFInString() {
        const string templates = "foo() ::= << <f(\"foo>>\n";
        WriteFile(TmpDir, "g.stg", templates);
        ParseGroup(Path.Combine(TmpDir, "g.stg"));
        string[] expected = [
            "g.stg 0:-1: invalid character '<EOF>'",
            "g.stg 0:8: mismatched input '<EOF>' expecting RPAREN"
        ];
        Assert.Equal(expected, ErrorListener.Errors);
    }

    [Fact]
    public void TestNonTerminatedComment() {
        const string templates = "foo() ::= << <!foo> >>";
        WriteFile(TmpDir, "g.stg", templates);
        ParseGroup(Path.Combine(TmpDir, "g.stg"));
        const string expected =
            "g.stg 0:-1: non-terminated comment starting at 0:1: '!>' is missing";
        Assert.Equal([expected], ErrorListener.Errors);
    }

    [Fact]
    public void TestMissingRPAREN() {
        const string templates = "foo() ::= \"hi <foo(>\"\n";
        WriteFile(TmpDir, "g.stg", templates);
        ParseGroup(Path.Combine(TmpDir, "g.stg"));
        const string expected = "g.stg 0:8: missing RPAREN at '>'";
        Assert.Equal([expected], ErrorListener.Errors);
    }

    [Fact]
    public void TestRotPar() {
        const string templates = """
            foo() ::= "<a,b,c:t(),u()>"
            t(x,y,z) ::= "[<x>~<y>~<z>]"
            u(x,y,z) ::= "{<x>:<y>:<z>}"
            """;
        WriteFile(TmpDir, "g.stg", templates);
        var group = ParseGroup(Path.Combine(TmpDir, "g.stg"));
        var ctx = MakeRuntimeContext(group: group, attr:[
            ("a", new [] {"quick", "brown", "fox"}),
            ("b", new [] {"jumps", "over", "lazy", "dog"}),
            ("c", new [] {"my", "sphinx", "of", "quartz"})
        ]);
        var st = group.FindTemplate("foo");
        Assert.NotNull(st);
        const string expected = "[quick~jumps~my]{brown:over:sphinx}[fox~lazy~of]{:dog:quartz}";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

}
