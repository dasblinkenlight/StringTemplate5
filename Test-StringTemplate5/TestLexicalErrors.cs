namespace Test_StringTemplate5;

public class TestLexicalErrors : AbstractLexerTester {

    [Fact]
    public void TestInvalidCharacter() {
        const string template = "<?";
        Tokenize(template);
        Assert.Collection(ErrorListener.Errors,
            err => Assert.Equal("<unknown> 0:-1: invalid character '?'",  err),
            err => Assert.Equal("<unknown> 0:-1: invalid character '<EOF>'",  err)
        );
    }

    [Fact]
    public void TestInvalidEscapeSequence() {
        const string template = "<\\world>";
        Tokenize(template);
        Assert.Collection(ErrorListener.Errors,
            err => Assert.Equal("<unknown> 0:-1: invalid escape sequence '\\w'",  err),
            err => Assert.Equal("<unknown> 0:-1: unexpected character 'o' (was expecting '>')",  err)
        );
    }

    [Fact]
    public void TestUnexpectedCharacter() {
        const string template = "hello<if(a&b)>world";
        Tokenize(template);
        Assert.Collection(ErrorListener.Errors,
            err => Assert.Equal("<unknown> 0:-1: unexpected character 'b' (was expecting '&')",  err)
        );
    }

    [Fact]
    public void TestInvalidUnicodeCharacter() {
        const string template = "hello <\\u012z>";
        Tokenize(template);
        Assert.Collection(ErrorListener.Errors,
            err => Assert.Equal("<unknown> 0:-1: invalid unicode character 'z'",  err)
        );
    }

    [Fact]
    public void TestNonTerminatedComment() {
        const string template = "hello<!hello";
        Tokenize(template);
        Assert.Collection(ErrorListener.Errors,
            err => Assert.Equal("<unknown> 0:-1: non-terminated comment starting at 0:5: '!>' is missing",  err)
        );
    }

    [Fact]
    public void TestMissingNewlineAfterEscape() {
        const string template = @"<\\";
        Tokenize(template);
        Assert.Collection(ErrorListener.Errors,
            err => Assert.Equal("<unknown> 0:-1: unexpected character '<EOF>' (was expecting '>')",  err),
            err => Assert.Equal(@"<unknown> 0:-1: missing newline after newline escape <\\>",  err)
        );
    }

    [Fact]
    public void TestUnclosedString() {
        const string template = "<call(a=\"unclosed";;
        Tokenize(template);
        Assert.Collection(ErrorListener.Errors,
            err => Assert.Equal("<unknown> 0:-1: invalid character '<EOF>'",  err)
        );
    }

}
