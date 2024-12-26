using System.Collections.Generic;
using System.IO;
using Antlr4.Runtime;
using StringTemplate5.Compiler.Parser;
using StringTemplate5.Runtime;

namespace StringTemplate5.Compiler;

internal static class TemplateCompiler {

    private static readonly Dictionary<string,RenderOption> SupportedOptions = new() {
        { "anchor", RenderOption.Anchor },
        { "format", RenderOption.Format },
        { "null", RenderOption.Null },
        { "separator", RenderOption.Separator },
        { "wrap", RenderOption.Wrap }
    };

    public static bool IsSupportedOption(string name) => SupportedOptions.ContainsKey(name);

    public static bool TryGetOptionByName(string name, out RenderOption option) =>
        SupportedOptions.TryGetValue(name, out option);

    internal static CompiledTemplate Compile(
        string template,
        string name,
        ITemplateErrorListener errorListener,
        string[]? parameterNames = null
     ) => Compile(new StringReader(template), name, errorListener, parameterNames);

    private static CompiledTemplate Compile(
        TextReader templateStr,
        string name,
        ITemplateErrorListener errorListener,
        string[]? parameterNames = null
    ) {
        var stream = new AntlrInputStream(templateStr);
        var lexer = new TemplateLexer(errorListener, stream);
        var tokens = new CommonTokenStream(lexer);
        var parser = new TemplateParser(tokens);
        return CodeGenerator.Compile(parser.fullTemplate(), name, errorListener, parameterNames);
    }

}
