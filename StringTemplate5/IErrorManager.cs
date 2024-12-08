using Antlr4.Runtime;

namespace StringTemplate5;

public interface IErrorManager {

    void LexerError(string srcName, string msg, IToken? templateToken, RecognitionException e);

}
