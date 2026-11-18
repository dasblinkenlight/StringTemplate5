using Antlr4.Runtime;
using StringTemplate5;
using StringTemplate5.Compiler.Parser;

namespace Test_StringTemplate5;

public class AbstractLexerTester {

    protected readonly CollectingErrorListener _errorListener = new ();

    protected IReadOnlyList<string> Errors => _errorListener.Errors.Select(m => m.Message).ToList();

    protected List<IToken> Tokenize(
        string template,
        char delimiterStartChar = '<', char delimiterStopChar = '>',
        bool ignoreNewLine = false,
        bool copyTokenText = false) {
        var lexer = new TemplateLexer(
            _errorListener,
            new AntlrInputStream(template),
            copyTokenText,
            ignoreNewLine,
            templateToken:null,
            delimiterStartChar,
            delimiterStopChar);
        var tokenStream = new CommonTokenStream(lexer);
        var i = 1;
        var t = tokenStream.LT(i);
        var tokens = new List<IToken>();
        while (t.Type != TokenConstants.EOF) {
            tokens.Add(t);
            i++;
            t = tokenStream.LT(i);
        }
        return tokens;
    }

    protected void CheckTokens(
        string template, string expected,
        char delimiterStartChar = '<', char delimiterStopChar = '>',
        bool ignoreNewLine = false,
        bool copyTokenText = false) {
        var tokens = Tokenize(template, delimiterStartChar, delimiterStopChar, ignoreNewLine, copyTokenText);
        var result = $"[{string.Join(", ", tokens)}]";
        Assert.Equal(expected, result);
    }

}
