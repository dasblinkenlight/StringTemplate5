using Xunit.Abstractions;

namespace Test_StringTemplate5;

public class TestGroupSyntaxErrors : AbstractParserTester {

    public TestGroupSyntaxErrors(ITestOutputHelper output) : base(output) {
    }

    [Fact]
    public void TestMissingImportString() {
        const string templates = """
            import
            foo() ::= <<>>

            """;
        var group = ParseGroup(templates);
        Assert.NotNull(group);
        const string expected = "<str> 2:0: missing STRING at 'foo'";
        Assert.Equal([expected], Errors);
    }

    [Fact]
    public void TestInvalidOpeningDelimiter() {
        const string templates = """
            delimiters "$$", "$"
            """;
        var group = ParseGroup(templates);
        Assert.NotNull(group);
        const string expected = """
            <str> 1:11: Invalid template delimiter "$$", must be single-character string
            """;
        Assert.Equal([expected], Errors);
    }
    [Fact]
    public void TestInvalidClosingDelimiter() {
        const string templates = """
            delimiters "$", ""
            """;
        var group = ParseGroup(templates);
        Assert.NotNull(group);
        const string expected = """
            <str> 1:16: Invalid template delimiter "", must be single-character string
            """;
        Assert.Equal([expected], Errors);
    }

    [Fact]
    public void TestImportNotString() {
        const string templates =
            "import Super.stg\n" +
            "foo() ::= <<>>\n";
        var group = ParseGroup(templates);
        Assert.NotNull(group);
        const string expected = "<str> 1:7: missing STRING at 'Super'";
        Assert.Equal([expected], Errors);
    }

    [Fact]
    public void TestMissingTemplate() {
        const string templates = "foo() ::= \n";
        var group = ParseGroup(templates);
        Assert.NotNull(group);
        const string expected = "<str> 2:0: missing {STRING, BIGSTRING, BIGSTRING_NO_NL} at '<EOF>'";
        Assert.Equal([expected], Errors);
    }

    [Fact]
    public void TestUnclosedTemplate() {
        const string templates = "foo() ::= {";
        var group = ParseGroup(templates);
        Assert.NotNull(group);
        const string expected1 = "<str> 1:11: missing {STRING, BIGSTRING, BIGSTRING_NO_NL} at '<EOF>'";
        const string expected2 = "<str> 0:-1: line 1:10 token recognition error at: '{'";
        Assert.Equal([expected1, expected2], Errors);
    }

    [Fact]
    public void TestMissingCloseParen() {
        const string templates = "foo( ::= << >>\n";
        var group = ParseGroup(templates);
        Assert.NotNull(group);
        const string expected = "<str> 1:5: mismatched input '::=' expecting {')', ID}";
        Assert.Equal([expected], Errors);
    }

    [Fact]
    public void TestNewlineInString() {
        const string templates = "foo() ::= \"\nfoo\"\n";
        var group = ParseGroup(templates);
        Assert.NotNull(group);
        List<string> expected = [
            "<str> 2:0: missing {STRING, BIGSTRING, BIGSTRING_NO_NL} at 'foo'",
            "<str> 0:-1: line 1:10 token recognition error at: '\"\\n'",
            "<str> 0:-1: line 2:3 token recognition error at: '\"\\n'"
        ];
        Assert.Equal(expected, Errors);
    }

    [Fact]
    public void TestMissingOpenParen() {
        const string templates = """
            foo) ::= << >>
            bar() ::= <<bar>>
            """;
        var group = ParseGroup(templates);
        Assert.NotNull(group);
        const string expected = "<str> 1:3: no viable alternative at input 'foo)'";
        Assert.Equal([expected], Errors);
    }

    [Fact]
    public void TestArg() {
        const string templates = "foo(a,) ::= << >>";
        var group = ParseGroup(templates);
        Assert.NotNull(group);
        const string expected = "<str> 1:6: missing ID at ')'";
        Assert.Equal([expected], Errors);
    }

    [Fact]
    public void TestArg2() {
        const string templates = "foo(a,,) ::= << >>";
        var group = ParseGroup(templates);
        Assert.NotNull(group);
        List<string> expected = [
            "<str> 1:6: missing ID at ','",
            "<str> 1:7: missing ID at ')'"];
        Assert.Equal(expected, Errors);
    }

    [Fact]
    public void TestArg3() {
        const string templates = "foo(a b) ::= << >>";
        var group = ParseGroup(templates);
        Assert.NotNull(group);
        const string expected = "<str> 1:6: extraneous input 'b' expecting ')'";
        Assert.Equal([expected], Errors);
    }

    [Fact]
    public void TestArg4() {
        const string templates = "foo(a,a) ::= << >>";
        var group = ParseGroup(templates);
        Assert.NotNull(group);
        const string expected =
            "foo 0:-1: Template already has a parameter called a";
        Assert.Equal([expected], Errors);
    }

    [Fact]
    public void TestOptionalParameterBeforeRequired() {
        const string templates = "foo(a={hi}, b) ::= << >>";
        var group = ParseGroup(templates);
        Assert.NotNull(group);
        const string expected =
            "<str> 1:4: Optional parameters must appear after all required parameters";
        Assert.Equal([expected], Errors);
    }

    [Fact]
    public void TestErrorWithinTemplate() {
        const string templates = """
            foo(a) ::= "<a b>"
            """;
        var group = ParseGroup(templates);
        Assert.NotNull(group);
        const string expected = "<str> 0:3: extraneous input 'b' expecting {SEMI, RDELIM}";
        Assert.Equal([expected], Errors);
    }

    [Fact]
    public void TestMap2() {
        const string templates = """
            d ::= ["k":]
            """;
        var group = ParseGroup(templates);
        Assert.NotNull(group);
        const string expected = "<str> 1:11: missing value for key 'k'";
        Assert.Equal([expected], Errors);
    }

    [Fact]
    public void TestMap3() {
        const string templates = "d ::= [\"k\":{abcd}}]\n"; // extra }
        var group = ParseGroup(templates);
        Assert.NotNull(group);
        const string expected = "<str> 0:-1: line 1:17 token recognition error at: '}'";
        Assert.Equal([expected], Errors);
    }

    [Fact]
    public void TestMap4() {
        const string templates = "d ::= [\"k\":{abcd}@]\n"; // unexpected @
        var group = ParseGroup(templates);
        Assert.NotNull(group);
        const string expected = "<str> 1:17: extraneous input '@' expecting ']'";
        Assert.Equal([expected], Errors);
    }

    [Fact]
    public void TestUnterminatedString() {
        const string templates = """
            f() ::= "
            """;
        var group = ParseGroup(templates);
        Assert.NotNull(group);
        const string expected1 = "<str> 1:9: missing {STRING, BIGSTRING, BIGSTRING_NO_NL} at '<EOF>'";
        const string expected2 = "<str> 0:-1: line 1:8 token recognition error at: '\"'";
        Assert.Equal([expected1, expected2], Errors);
    }

    [Fact]
    public void TestRedefineTemplateAsMap() {
        const string templates = """
            f() ::= ""
            f ::= []
            """;
        var group = ParseGroup(templates);
        Assert.NotNull(group);
        const string expected = "<str> 2:0: redefinition of template f as a map";
        Assert.Equal([expected], Errors);
    }

    [Fact]
    public void TestRedefineMapAsTemplate() {
        const string templates = """
            f ::= []
            f() ::= ""
            """;
        var group = ParseGroup(templates);
        Assert.NotNull(group);
        const string expected = "<str> 2:0: redefinition of map f as a template";
        Assert.Equal([expected], Errors);
    }

    [Fact]
    public void TestRedefineMap() {
        const string templates = """
            f ::= []
            f ::= []
            """;
        var group = ParseGroup(templates);
        Assert.NotNull(group);
        const string expected = "<str> 2:0: redefinition of dictionary f";
        Assert.Equal([expected], Errors);
    }

    [Fact]
    public void TestRedefineTemplate() {
        const string templates = """
            f() ::= ""
            f() ::= ""
            """;
        var group = ParseGroup(templates);
        Assert.NotNull(group);
        const string expected = "<str> 2:0: redefinition of template f";
        Assert.Equal([expected], Errors);
    }

}
