namespace Test_StringTemplate5;

public class TestLexicalErrors : AbstractLexerTester {

    [Fact]
    public void TestInvalidCharacter() {
        const string template = "<?";
        Tokenize(template);
        Assert.Collection(Errors,
            err => Assert.Equal("<unknown> 0:-1: invalid character '?'",  err),
            err => Assert.Equal("<unknown> 0:-1: invalid character '<EOF>'",  err));
    }

    [Fact]
    public void TestInvalidEscapeSequence() {
        const string template = "<\\world>";
        Tokenize(template);
        Assert.Collection(Errors,
            err => Assert.Equal("<unknown> 0:-1: invalid escape sequence '\\w'",  err),
            err => Assert.Equal("<unknown> 0:-1: unexpected character 'o' (was expecting '>')",  err));
    }

    [Fact]
    public void TestUnexpectedCharacter() {
        const string template = "hello<if(a&b)>world";
        Tokenize(template);
        var err = Assert.Single(Errors);
        Assert.Equal("<unknown> 0:-1: unexpected character 'b' (was expecting '&')", err);
    }

    [Fact]
    public void TestInvalidUnicodeCharacter() {
        const string template = "hello <\\u012z>";
        Tokenize(template);
        var err = Assert.Single(Errors);
        Assert.Equal("<unknown> 0:-1: invalid unicode character 'z'", err);
    }

    [Fact]
    public void TestNonTerminatedComment() {
        const string template = "hello<!hello";
        Tokenize(template);
        var err = Assert.Single(Errors);
        Assert.Equal("<unknown> 0:-1: non-terminated comment starting at 0:5: '!>' is missing", err);
    }

    [Fact]
    public void TestMissingNewlineAfterEscape() {
        const string template = @"<\\";
        Tokenize(template);
        Assert.Collection(Errors,
            err => Assert.Equal("<unknown> 0:-1: unexpected character '<EOF>' (was expecting '>')",  err),
            err => Assert.Equal(@"<unknown> 0:-1: missing newline after newline escape <\\>",  err));
    }

    [Fact]
    public void TestUnclosedString() {
        const string template = "<call(a=\"unclosed";
        Tokenize(template);
        var err = Assert.Single(Errors);
        Assert.Equal("<unknown> 0:-1: invalid character '<EOF>'", err);
    }

    [Theory]
    // characters in the gaps between the cases of the expression lexer, including control characters
    [InlineData("#")] [InlineData("%")] [InlineData("'")] [InlineData("+")] [InlineData("-")]
    [InlineData("\\")] [InlineData("^")] [InlineData("`")] [InlineData("~")]
    [InlineData("\v")] [InlineData("\f")] [InlineData("<")]
    public void TestStrayCharacterInsideExpression(string ch) {
        Tokenize($"<a{ch}>");
        var err = Assert.Single(Errors);
        Assert.StartsWith("<unknown> 0:-1: invalid character ", err);
    }

    [Theory]
    // characters below '0', between '9' and 'A', and between 'F' and 'a'
    [InlineData("!")] [InlineData(":")] [InlineData("@")] [InlineData("G")] [InlineData("_")] [InlineData("`")]
    public void TestInvalidUnicodeCharacterBetweenHexRanges(string ch) {
        Tokenize($"hello <\\u012{ch}>");
        var err = Assert.Single(Errors);
        Assert.Equal($"<unknown> 0:-1: invalid unicode character '{ch}'", err);
    }

}
