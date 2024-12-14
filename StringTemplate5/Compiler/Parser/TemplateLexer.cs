using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Antlr4.Runtime;
using Antlr4.Runtime.Misc;

namespace StringTemplate5.Compiler.Parser;

public sealed class TemplateLexer : ITokenSource {

    private const char EOF = char.MaxValue; // EOF char

    private static readonly IToken SkipToken = new TemplateToken(-1, "<skip>");

    // IMPORTANT: Token Constants must follow TemplateLexer.tokens
    // that TemplateParser.g4 loads
    #region Token Constants

    private const int RBRACK = 17;
    private const int LBRACK = 16;
    private const int ELSE = 5;
    private const int ELLIPSIS = 11;
    private const int LCURLY = 20;
    private const int BANG = 10;
    private const int EQUALS = 12;
    private const int TEXT = 22;
    private const int ID = 25;
    private const int SEMI = 9;
    private const int LPAREN = 14;
    private const int IF = 4;
    private const int ELSEIF = 6;
    private const int COLON = 13;
    private const int RPAREN = 15;
    private const int COMMA = 18;
    private const int RCURLY = 21;
    private const int ENDIF = 7;
    private const int RDELIM = 24;
    private const int SUPER = 8;
    private const int DOT = 19;
    private const int LDELIM = 23;
    private const int STRING = 26;
    private const int PIPE = 28;
    private const int OR = 29;
    private const int AND = 30;
    private const int INDENT = 31;
    private const int NEWLINE = 32;
    private const int AT = 33;
    private const int REGION_END = 34;
    private const int TRUE = 35;
    private const int FALSE = 36;
    private const int COMMENT = 37;

    #endregion

    public int Line { get; private set; }
    public int Column { get; private set; }
    public ICharStream InputStream { get; }
    public string SourceName => InputStream.SourceName;
    public ITokenFactory TokenFactory { get; set; }
    private char c; // current character
    private readonly Queue<IToken> _tokens = new();
    private readonly Tuple<ITokenSource,ICharStream> _tokenFactorySourcePair;
    private readonly IErrorManager _errMgr;
    private readonly IToken? _templateToken;
    private readonly char _delimiterStartChar;
    private readonly char _delimiterStopChar;
    private bool _scanningInsideExpr;
    private int _subtemplateDepth;
    private int _startCharIndex;
    private int _startLine;
    private int _startCharPositionInLine;

    public TemplateLexer(
        IErrorManager errMgr,
        ICharStream inputStream,
        bool copyTokenText = false,
        IToken? templateToken = null,
        char delimiterStartChar = '<',
        char delimiterStopChar = '>'
    ) {
        _errMgr = errMgr;
        InputStream = inputStream;
        _templateToken = templateToken;
        _delimiterStartChar = delimiterStartChar;
        _delimiterStopChar = delimiterStopChar;
        TokenFactory = new TemplateTokenFactory(copyTokenText);
        _tokenFactorySourcePair = Tuple.Create((ITokenSource)this, inputStream);
        c = (char)inputStream.LA(1);
    }

    public IToken NextToken() => _tokens.Count != 0 ? _tokens.Dequeue() : NextTokenImpl();

    private void Emit(IToken token) => _tokens.Enqueue(token);

    private IToken NextTokenImpl() {
        while (true) {
            // lets us avoid recursion when skipping stuff
            _startCharIndex = InputStream.Index;
            _startLine = Line;
            _startCharPositionInLine = Column;
            if (c == EOF) {
                return NewToken(TokenConstants.EOF);
            }
            var t = _scanningInsideExpr ? NextTokenInside() : NextTokenOutside();
            if (t != SkipToken) {
                return t;
            }
        }
    }

    /** Ensure x is next character on the InputStream stream */
    private void Match(char x) {
        if (c != x) {
            // IRecognizer recognizer, ITokenStream input, IToken startToken, IToken offendingToken, ATNConfigSet deadEndConfigs, ParserRuleContext ctx
// TODO:            var e = new NoViableAltException(recognizer:null, this, null, null, Line, Column);
// TODO:            _errMgr.LexerError(InputStream.SourceName, $"expecting '{x}', found '{GetCharString(c)}'", _templateToken, e);
        }
        Consume();
    }

    private void Consume() {
        InputStream.Consume();
        c = (char)InputStream.LA(1);
        if (c == '\n') {
            Line++;
            Column = 0;
        } else {
            Column++;
        }
    }

    private IToken NextTokenOutside() {
        if (Column == 0 && (c == ' ' || c == '\t')) {
            while (c == ' ' || c == '\t') {
                Consume(); // scarf indent
            }
            return NewToken(c != EOF ? INDENT : TEXT);
        }
        if (c == _delimiterStartChar) {
            Consume();
            switch (c) {
                case '!':
                    return MatchComment();
                case '\\':
                    return MatchEscape(); // <\\> <\uFFFF> <\n> etc...
                default:
                    _scanningInsideExpr = true;
                    return NewToken(LDELIM);
            }
        }

        switch (c) {
            case '\r':
                Consume();
                Consume();
                return NewToken(NEWLINE); // \r\n -> \n
            case '\n':
                Consume();
                return NewToken(NEWLINE);
            case '}' when _subtemplateDepth > 0:
                _scanningInsideExpr = true;
                _subtemplateDepth--;
                Consume();
                return NewTokenFromPreviousChar(RCURLY);
            default:
                return MatchText();
        }
    }

    private IToken NextTokenInside() {
        while (true) {
            switch (c) {
                case ' ':
                case '\t':
                case '\n':
                case '\r':
                    Consume();
                    return SkipToken;

                case '.':
                    Consume();
                    if (InputStream.LA(1) == '.' && InputStream.LA(2) == '.') {
                        Consume();
                        Match('.');
                        return NewToken(ELLIPSIS);
                    }
                    return NewToken(DOT);

                case ',':
                    Consume();
                    return NewToken(COMMA);

                case ':':
                    Consume();
                    return NewToken(COLON);

                case ';':
                    Consume();
                    return NewToken(SEMI);

                case '(':
                    Consume();
                    return NewToken(LPAREN);

                case ')':
                    Consume();
                    return NewToken(RPAREN);

                case '[':
                    Consume();
                    return NewToken(LBRACK);

                case ']':
                    Consume();
                    return NewToken(RBRACK);

                case '=':
                    Consume();
                    return NewToken(EQUALS);

                case '!':
                    Consume();
                    return NewToken(BANG);

                case '@':
                    Consume();
                    if (c == 'e' && InputStream.LA(2) == 'n' && InputStream.LA(3) == 'd')
                    {
                        Consume();
                        Consume();
                        Consume();
                        return NewToken(REGION_END);
                    }
                    return NewToken(AT);

                case '"':
                    return MatchString();

                case '&':
                    Consume();
                    Match('&');
                    return NewToken(AND); // &&

                case '|':
                    Consume();
                    Match('|');
                    return NewToken(OR); // ||

                case '{':
                    return MatchSubTemplate();

                default:
                    if (c == _delimiterStopChar) {
                        Consume();
                        _scanningInsideExpr = false;
                        return NewToken(RDELIM);
                    }

                    if (IsIDStartLetter(c)) {
                        var id = MatchIdentifier();
                        return (id.Text ?? string.Empty) switch {
                            "if" => NewToken(IF),
                            "endif" => NewToken(ENDIF),
                            "else" => NewToken(ELSE),
                            "elseif" => NewToken(ELSEIF),
                            "super" => NewToken(SUPER),
                            "true" => NewToken(TRUE),
                            "false" => NewToken(FALSE),
                            _ => id
                        };
                    }

                    RecognitionException re = null;
// TODO:                    new NoViableAltException(string.Empty, 0, 0, InputStream);
                    _errMgr.LexerError(InputStream.SourceName, $"invalid character '{GetCharString(c)}'", _templateToken, re);
                    if (c == EOF) {
                        return NewToken(TokenConstants.EOF);
                    }
                    Consume();
                    break;
            }
        }
    }

    private IToken MatchSubTemplate() {
        // look for "{ args ID (',' ID)* '|' ..."
        _subtemplateDepth++;
        var m = InputStream.Mark();
        var pos = InputStream.Index;
        var savedColumn = Column;
        var curlyStartChar = _startCharIndex;
        var curlyLine = _startLine;
        var curlyPos = _startCharPositionInLine;
        var argTokens = new List<IToken>();
        Consume();
        var curly = NewTokenFromPreviousChar(LCURLY);
        ConsumeWhitespace();
        argTokens.Add(MatchIdentifier());
        ConsumeWhitespace();
        while (c == ',') {
            Consume();
            argTokens.Add(NewTokenFromPreviousChar(COMMA));
            ConsumeWhitespace();
            argTokens.Add(MatchIdentifier());
            ConsumeWhitespace();
        }

        ConsumeWhitespace();
        if (c == '|') {
            Consume();
            argTokens.Add(NewTokenFromPreviousChar(PIPE));
            if (IsWS(c)) {
                Consume(); // ignore a single whitespace after |
            }
            //System.out.println("matched args: "+argTokens);
            foreach (var t in argTokens) {
                Emit(t);
            }
            InputStream.Release(m);
            _scanningInsideExpr = false;
            _startCharIndex = curlyStartChar; // reset state
            _startLine = curlyLine;
            _startCharPositionInLine = curlyPos;
            return curly;
        }
        InputStream.Seek(pos);
        Column = savedColumn;
        InputStream.Release(m);
        _startCharIndex = curlyStartChar; // reset state
        _startLine = curlyLine;
        _startCharPositionInLine = curlyPos;
        Consume();
        _scanningInsideExpr = false;
        return curly;
    }

    private IToken MatchEscape() {
        _startCharIndex = InputStream.Index;
        _startCharPositionInLine = Column;
        Consume(); // kill \\
        if (c == 'u') {
            return MatchUnicode();
        }
        string text;
        switch (c) {
            case '\\':
                ConsumeLineBreak();
                return SkipToken;
            case 'n':
                text = "\n";
                break;
            case 't':
                text = "\t";
                break;
            case ' ':
                text = " ";
                break;
            default:
                RecognitionException e = null;
// TODO:                var e = new NoViableAltException(string.Empty, 0, 0, InputStream);
                _errMgr.LexerError(InputStream.SourceName, $"invalid escaped char: '{GetCharString(c)}'", _templateToken, e);
                Consume();
                Match(_delimiterStopChar);
                return SkipToken;
        }
        Consume();
        var t = NewToken(TEXT, text, Column - 2);
        Match(_delimiterStopChar);
        return t;
    }

    private IToken MatchUnicode() {
        Consume();
        var chars = new char[4];
        if (!IsUnicodeLetter(c)) {
            RecognitionException e = null;
// TODO: new NoViableAltException(string.Empty, 0, 0, InputStream);
            _errMgr.LexerError(InputStream.SourceName, $"invalid unicode char: '{GetCharString(c)}'", _templateToken, e);
        }
        chars[0] = c;
        Consume();
        if (!IsUnicodeLetter(c)) {
            RecognitionException e = null;
// TODO: new NoViableAltException(string.Empty, 0, 0, InputStream);
            _errMgr.LexerError(InputStream.SourceName, $"invalid unicode char: '{GetCharString(c)}'", _templateToken, e);
        }
        chars[1] = c;
        Consume();
        if (!IsUnicodeLetter(c)) {
            RecognitionException e = null;
// TODO: new NoViableAltException(string.Empty, 0, 0, InputStream);
            _errMgr.LexerError(InputStream.SourceName, $"invalid unicode char: '{GetCharString(c)}'", _templateToken, e);
        }
        chars[2] = c;
        Consume();
        if (!IsUnicodeLetter(c)) {
            RecognitionException e = null;
// TODO: = new NoViableAltException(string.Empty, 0, 0, InputStream);
            _errMgr.LexerError(InputStream.SourceName, $"invalid unicode char: '{GetCharString(c)}'", _templateToken, e);
        }
        chars[3] = c;
        // ESCAPE kills >
        var uc = (char)int.Parse(new string(chars), NumberStyles.HexNumber);
        var t = NewToken(TEXT, uc.ToString(), Column - 6);
        Consume();
        Match(_delimiterStopChar);
        return t;
    }

    private IToken MatchText() {
        var modifiedText = false;
        var buf = new StringBuilder();
        while (c != EOF && c != _delimiterStartChar) {
            if (c is '\r' or '\n') {
                break;
            }
            if (c == '}' && _subtemplateDepth > 0) {
                break;
            }
            if (c == '\\') {
                if (InputStream.LA(2) == '\\') {
                    // convert \\ to \
                    Consume();
                    Consume();
                    buf.Append('\\');
                    modifiedText = true;
                    continue;
                }
                if (InputStream.LA(2) == _delimiterStartChar || InputStream.LA(2) == '}') {
                    modifiedText = true;
                    // toss out \ char
                    Consume();
                    buf.Append(c);
                    Consume();
                } else {
                    buf.Append(c);
                    Consume();
                }
                continue;
            }
            buf.Append(c);
            Consume();
        }
        return modifiedText ? NewToken(TEXT, buf.ToString()) : NewToken(TEXT);
    }

    /** ID  :   ('a'..'z'|'A'..'Z'|'_'|'/') ('a'..'z'|'A'..'Z'|'0'..'9'|'_'|'/')* ; */
    private IToken MatchIdentifier() {
        // called from subTemplate; so keep resetting position during speculation
        _startCharIndex = InputStream.Index;
        _startLine = Line;
        _startCharPositionInLine = Column;
        Consume();
        while (IsIDLetter(c)) {
            Consume();
        }
        return NewToken(ID);
    }

    /** STRING : '"' ( '\\' '"' | '\\' ~'"' | ~('\\'|'"') )* '"' ; */
    private IToken MatchString() {
        //{setText(getText().substring(1, getText().length()-1));}
        var sawEscape = false;
        var buf = new StringBuilder();
        buf.Append(c);
        Consume();
        while (c != '"') {
            if (c == '\\') {
                sawEscape = true;
                Consume();
                switch (c) {
                    case 'n':
                        buf.Append('\n');
                        break;

                    case 'r':
                        buf.Append('\r');
                        break;

                    case 't':
                        buf.Append('\t');
                        break;

                    default:
                        buf.Append(c);
                        break;
                }

                Consume();
                continue;
            }
            buf.Append(c);
            Consume();
            if (c == EOF) {
                RecognitionException re = null;
// TODO: new MismatchedTokenException('"', InputStream);
                _errMgr.LexerError(InputStream.SourceName, "EOF in string", _templateToken, re);
                break;
            }
        }
        buf.Append(c);
        Consume();
        return sawEscape ? NewToken(STRING, buf.ToString()) : NewToken(STRING);
    }

    private void ConsumeWhitespace() {
        while (c is ' ' or '\t' or '\n' or '\r') {
            Consume();
        }
    }

    private IToken MatchComment() {
        Match('!');
        while (!(c == '!' && InputStream.LA(2) == _delimiterStopChar)) {
            if (c == EOF) {
                RecognitionException re = null;
// TODO: new MismatchedTokenException('!', InputStream);
                var message =
                    $"Non-terminated comment starting at {_startLine}:{_startCharPositionInLine}: '!{_delimiterStopChar}' missing";
                _errMgr.LexerError(InputStream.SourceName, message, _templateToken, re);
                break;
            }
            Consume();
        }
        Consume();
        Consume(); // grab !>
        return NewToken(COMMENT, TokenConstants.HiddenChannel);
    }

    private void ConsumeLineBreak() {
        Match('\\'); // only kill 2nd \ as MatchEscape() kills first one
        Match(_delimiterStopChar);
        while (c is ' ' or '\t') {
            Consume(); // scarf WS after <\\>
        }
        if (c == EOF) {
            RecognitionException re = null;
// TODO: = new RecognitionException(InputStream);
            _errMgr.LexerError(InputStream.SourceName, "Missing newline after newline escape <\\\\>",
                _templateToken, re);
            return;
        }
        if (c == '\r') {
            Consume();
        }
        Match('\n');
        while (c is ' ' or '\t') {
            Consume(); // scarf any indent
        }
    }

    private static bool IsIDStartLetter(char c) {
        return IsIDLetter(c);
    }

    private static bool IsIDLetter(char c) {
        return c is >= 'a' and <= 'z' or >= 'A' and <= 'Z' or >= '0' and <= '9' or '_' or '/';
    }

    private static bool IsWS(char c) {
        return c is ' ' or '\t' or '\n' or '\r';
    }

    private static bool IsUnicodeLetter(char c) {
        return c is >= 'a' and <= 'f' or >= 'A' and <= 'F' or >= '0' and <= '9';
    }

    private IToken NewToken(int tType, int channel = TokenConstants.DefaultChannel) =>
        TokenFactory.Create(_tokenFactorySourcePair, tType, text:null, channel,
           _startCharIndex, InputStream.Index - 1, Line, Column);

    private IToken NewTokenFromPreviousChar(int tType) => TokenFactory.Create(
        _tokenFactorySourcePair, tType, text:null, TokenConstants.DefaultChannel,
        InputStream.Index - 1, InputStream.Index - 1, Line, Column);

    private IToken NewToken(int tType, string text, int pos) => TokenFactory.Create(
        _tokenFactorySourcePair, tType, text, TokenConstants.DefaultChannel,
        _startCharIndex, InputStream.Index - 1, Line, pos);

    private IToken NewToken(int tType, string text) => TokenFactory.Create(
        _tokenFactorySourcePair, tType, text, TokenConstants.DefaultChannel,
        _startCharIndex, InputStream.Index - 1, Line, Column);

    private static string GetCharString(char c) => c == EOF ? "<EOF>" : c.ToString();

    private class TemplateTokenFactory : ITokenFactory {

        private readonly bool _copyTokenText;

        public TemplateTokenFactory(bool copyTokenText) {
            _copyTokenText = copyTokenText;
        }

        public IToken Create(
            Tuple<ITokenSource?,ICharStream?> source, int type, string? text, int channel,
            int start, int stop, int line, int charPositionInLine
        ) {
            var res = new TemplateToken(source, type, channel, start, stop);
            if (text != null) {
                res.Text = text;
            } else if (_copyTokenText && source.Item2 != null){
                res.Text = source.Item2.GetText(Interval.Of(start, stop));
            }
            return res;
        }

        public IToken Create(int type, string text) => new TemplateToken(type, text);
    }

    private class TemplateToken : CommonToken {

        public TemplateToken(Tuple<ITokenSource?,ICharStream?> source, int type, int channel, int start, int stop)
        : base(source, type, channel, start, stop) {
        }

        public TemplateToken(int type, string text)
        : base(type, text) {
        }

        public override string ToString() {
            var channelStr = string.Empty;
            if (Channel > 0) {
                channelStr = ",channel=" + Channel;
            }
            var txt = Text;
            txt = txt != null ? Utils.EscapeWhitespace(txt, escapeSpaces:false) : "<no text>";
            var tokenName = Type == TokenConstants.EOF ? "EOF" : TemplateParser.DefaultVocabulary.GetSymbolicName(Type);
            var startColumn = Column + StartIndex - StopIndex - 1;
            return $"[@{TokenIndex},{StartIndex}:{StopIndex}='{txt}',<{tokenName}>{channelStr},{Line+1}:{startColumn}]";
        }
    }

}
