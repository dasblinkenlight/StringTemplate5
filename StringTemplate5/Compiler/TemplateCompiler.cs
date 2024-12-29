using System.IO;
using Antlr4.Runtime;
using StringTemplate5.Compiler.Parser;

namespace StringTemplate5.Compiler;

internal static class TemplateCompiler {

    internal static CompiledTemplate CompileAnonymous(
        string template,
        ITemplateErrorListener errorListener,
        char? delimiterStartChar = null,
        char? delimiterStopChar = null
    ) => Compile(template, "<anonymous>", errorListener, delimiterStartChar, delimiterStopChar, []);

    internal static CompiledTemplate Compile(
        string template,
        string name,
        ITemplateErrorListener errorListener,
        char? delimiterStartChar = null,
        char? delimiterStopChar = null,
        FormalArgument[]? parameters = null
     ) {
        var stream = new AntlrInputStream(new StringReader(template));
        var lexer = new TemplateLexer(
            errorListener,
            stream,
            delimiterStartChar: delimiterStartChar ?? '<',
            delimiterStopChar: delimiterStopChar ?? '>');
        var tokens = new CommonTokenStream(lexer);
        var parser = new TemplateParser(tokens);
        return CodeGenerator.Compile(
            parser.fullTemplate(),
            name,
            template,
            errorListener,
            parameters);
    }

    internal static ITemplateGroup ReadGroup(string prefix, string template, ITemplateErrorListener errorListener) =>
        ReadGroup(prefix, new StringReader(template), errorListener);

    internal static ITemplateGroup ReadGroup(string prefix, TextReader templateStr, ITemplateErrorListener errorListener) {
        var stream = new AntlrInputStream(templateStr);
        var lexer = new TemplateGroupLexer(stream);
        var tokens = new CommonTokenStream(lexer);
        var parser = new TemplateGroupParser(tokens);
        return TemplateGroupReader.ReadGroup(prefix, parser.group(), errorListener);
    }

}
