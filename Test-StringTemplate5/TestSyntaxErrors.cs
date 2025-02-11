using StringTemplate5;
using StringTemplate5.Compiler.ErrorReporting;

namespace Test_StringTemplate5;

public class TestSyntaxErrors : AbstractParserTester {

    public TestSyntaxErrors(ITestOutputHelper output) : base(output) {
    }

    [Fact]
    public void TestEmptyExpr() {
        const string template = " <> ";
        CompileTemplate(template, "test", []);
        const string expected = "test 0:0: mismatched input ' ' expecting <EOF>";
        Assert.Equal([expected], Errors);
    }

    [Fact]
    public void TestRedefineExplicitToImplicit() {
        const string templates = """
            main() ::= <<
            <@r>a<@end>
            <@r()>
            >>
            """;
        var group = ParseGroup(templates);
        var ctx = MakeRuntimeContext().WithTemplatesInGroup(group);
        Assert.Empty(Errors);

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
        Assert.Equal([expected], Errors);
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
        Assert.Equal(expected, Errors);
    }

    [Fact]
    public void TestWeirdChar() {
        const string template = "   <*>";
        CompileTemplate(template, "test", []);
        string[] expected = [
            "test 0:-1: invalid character '*'",
            "test 0:0: mismatched input '   ' expecting <EOF>"
        ];
        Assert.Equal(expected, Errors);
    }

    [Fact]
    public void TestWeirdChar2() {
        const string template = "\n<\\\n";
        CompileTemplate(template, "test", []);
        string[] expected = [
            "test 0:-1: invalid escape sequence '\\\n'",
            "test 0:-1: unexpected character '<EOF>' (was expecting '>')"
        ];
        Assert.Equal(expected, Errors);
    }

    [Fact]
    public void TestValidButOutOfPlaceChar() {
        const string templates = "foo() ::= <<hi <.> mom>>\n";
        ParseGroup(templates);
        const string expected = "<str> 0:3: mismatched input '<' expecting <EOF>";
        Assert.Equal([expected], Errors);
    }

    [Fact]
    public void TestValidButOutOfPlaceCharOnDifferentLine() {
        const string templates = """
            foo() ::= "hi <
            .> mom

            """;
        ParseGroup(templates);
        List<string> expected = [
            "<str> 2:0: mismatched input '.' expecting {STRING, BIGSTRING, BIGSTRING_NO_NL}",
            "<str> 0:-1: line 1:10 token recognition error at: '\"hi <\\n'",
            "<str> 0:-1: line 2:1 token recognition error at: '> '"];
        Assert.Equal(expected, Errors);
    }

    [Fact]
    public void TestErrorInNestedTemplate() {
        const string templates = """
            foo() ::= "hi <name:{[<aaa.bb!>]}> mom"

            """;
        ParseGroup(templates);
        string[] expected = [
            "<str> 0:18: no viable alternative at input ':{[<aaa.bb!'",
            "<str> 0:18: extraneous input '!' expecting {SEMI, RDELIM}",
            "<str> 0:21: mismatched input '}' expecting <EOF>"
        ];
        Assert.Equal(expected, Errors);
    }

    [Fact]
    public void TestEOFInExpr() {
        const string templates = """
           foo() ::= "hi <name:{x|[<aaa.bb>]}"

           """;
        ParseGroup(templates);
        string[] expected = [
            "<str> 0:23: no viable alternative at input ':{x|[<aaa.bb>]}'",
            "<str> 0:22: extraneous input '}' expecting <EOF>"
        ];
        Assert.Equal(expected, Errors);
    }

    [Fact]
    public void TestEOFInExpr2() {
        const string templates = "foo() ::= \"hi <name:{x|[<aaa.bb>]}\"\n";
        ParseGroup(templates);
        string[] expected = [
            "<str> 0:23: no viable alternative at input ':{x|[<aaa.bb>]}'",
            "<str> 0:22: extraneous input '}' expecting <EOF>"
        ];
        Assert.Equal(expected, Errors);
    }

    [Fact]
    public void TestEOFInString() {
        const string templates = "foo() ::= << <f(\"foo>>\n";
        ParseGroup(templates);
        string[] expected = [
            "<str> 0:-1: invalid character '<EOF>'",
            "<str> 0:8: mismatched input '<EOF>' expecting RPAREN"
        ];
        Assert.Equal(expected, Errors);
    }

    [Fact]
    public void TestNonTerminatedComment() {
        const string templates = "foo() ::= << <!foo> >>";
        ParseGroup(templates);
        const string expected =
            "<str> 0:-1: non-terminated comment starting at 0:1: '!>' is missing";
        Assert.Equal([expected], Errors);
    }

    [Fact]
    public void TestMissingRPAREN() {
        const string templates = "foo() ::= \"hi <foo(>\"\n";
        ParseGroup(templates);
        const string expected = "<str> 0:8: missing RPAREN at '>'";
        Assert.Equal([expected], Errors);
    }

    [Fact]
    public void TestRotPar() {
        const string templates = """
            foo(a,b,c) ::= "<a,b,c:t(),u()>"
            t(x,y,z) ::= "[<x>~<y>~<z>]"
            u(x,y,z) ::= "{<x>:<y>:<z>}"
            """;
        var group = ParseGroup(templates);
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(
                ("a", new[] { "quick", "brown", "fox" }),
                ("b", new[] { "jumps", "over", "lazy", "dog" }),
                ("c", new[] { "my", "sphinx", "of", "quartz" })
            )).WithTemplatesInGroup(group);
        var st = group.FindTemplate("foo");
        Assert.NotNull(st);
        const string expected = "[quick~jumps~my]{brown:over:sphinx}[fox~lazy~of]{:dog:quartz}";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestInvalidConstructorError() {
        Assert.Throws<ArgumentException>(() =>
            new GenericTemplateMessage(TemplateErrorType.SyntaxError, null, ["", "", "", ""]));
    }

}
