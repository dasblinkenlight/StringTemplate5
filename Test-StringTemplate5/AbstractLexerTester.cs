using Antlr4.Runtime;
using StringTemplate5.Compiler;
using StringTemplate5.Compiler.Parser;

namespace Test_StringTemplate5;

public class AbstractLexerTester {

    protected BufferedErrorListener ErrorListener { get; } = new ();

    protected List<IToken> Tokenize(string template, char delimiterStartChar = '<', char delimiterStopChar = '>') {
        var lexer = new TemplateLexer(
            new ErrorManager(ErrorListener),
            new AntlrInputStream(template),
            false,
            null,
            delimiterStartChar,
            delimiterStopChar);
        var tokenStream = new CommonTokenStream(lexer);
        var i = 1;
        var t = tokenStream.LT(i);
        var tokens = new List<IToken>();
        if (t.Type == TokenConstants.EOF && tokenStream.Size > tokenStream.GetNumberOfOnChannelTokens()) {
            // special case when the stream has only a hidden channel
            var hiddenAtEof = tokenStream.GetHiddenTokensToLeft(i);
            if (hiddenAtEof != null) {
                tokens.AddRange(hiddenAtEof);
            }
        }
        while (t.Type != TokenConstants.EOF) {
            tokens.Add(t);
            var h = tokenStream.GetHiddenTokensToRight(i-1);
            if (h != null) {
                tokens.AddRange(h);
            }
            i++;
            t = tokenStream.LT(i);
        }
        return tokens;
    }

    protected void CheckTokens(string template, string expected, char delimiterStartChar = '<', char delimiterStopChar = '>') {
        var tokens = Tokenize(template, delimiterStartChar, delimiterStopChar);
        var result = $"[{string.Join(", ", tokens)}]";
        Assert.Equal(expected, result);
    }

}
