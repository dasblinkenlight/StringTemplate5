using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Antlr4.Runtime;
using StringTemplate5.Runtime;

namespace StringTemplate5.Compiler;

internal class TemplateGroupReader {

    public record GroupReaderResult(TemplateGroup Group, string[] Imports);

    public record TemplateReaderResult(CompiledTemplate Template, bool IsPublic);

    public record DictionaryReaderResult(TemplateDictionary Dictionary, bool IsPublic);

    private static readonly GroupReaderResult EmptyResult = new (TemplateGroup.InvariantGroup, []);

    private readonly string _sourceName;

    private readonly ITemplateErrorListener _errorListener;

    private Delimiters? _delimiters;

    private string[] _imports = [];

    private bool _hasSyntaxErrors;

    private readonly Dictionary<string,TemplateDefinition> _templates = new();

    private readonly Dictionary<string,DictionaryDefinition> _dictionaries = new();

    // names of templates declared public without a definition
    private readonly HashSet<string> _publicDeclarations = [];

    public static GroupReaderResult ReadGroup(string template, ITemplateErrorListener errorListener) =>
        ReadGroup(new StringReader(template), "<str>", errorListener);

    public static TemplateReaderResult? ReadTemplate(
        TextReader templateReader,
        string sourceName,
        ITemplateErrorListener errorListener) => Read<TemplateReaderResult?>(
            templateReader,
            sourceName,
            errorListener,
            (visitor, parser) => {
                var definition = parser.templateDef();
                return visitor.VisitTemplateDef(definition) is { } template ?
                    new TemplateReaderResult(template, definition.publicModifier() != null) :
                    null;
            },
            null);

    public static DictionaryReaderResult? ReadDictionary(
        TextReader templateReader,
        string sourceName,
        ITemplateErrorListener errorListener) => Read<DictionaryReaderResult?>(
            templateReader,
            sourceName,
            errorListener,
            (visitor, parser) => {
                // a dictionary read on its own cannot be a redefinition, so it is always recorded
                var definition = parser.dictDef();
                visitor.VisitDictDef(definition);
                var dictionary = visitor._dictionaries[definition.ID().GetText()];
                return new DictionaryReaderResult(dictionary.Dictionary, dictionary.IsPublic);
            },
            null);

    public static GroupReaderResult ReadGroup(
        TextReader templateReader,
        string sourceName,
        ITemplateErrorListener errorListener) => Read(
            templateReader,
            sourceName,
            errorListener,
            (visitor, parser) => new GroupReaderResult(visitor.VisitGroup(parser.group()), visitor._imports),
            EmptyResult);

    private static T Read<T>(
        TextReader templateReader,
        string sourceName,
        ITemplateErrorListener errorListener,
        Func<TemplateGroupReader,TemplateGroupParser,T> process,
        T defaultValue) {
        var stream = new AntlrInputStream(templateReader) { name = sourceName };
        var lexerOutput = new StringWriter();
        var lexer = new TemplateGroupLexer(stream, lexerOutput, lexerOutput);
        var tokens = new CommonTokenStream(lexer);
        var parser = new TemplateGroupParser(tokens);
        parser.RemoveErrorListeners();
        var visitor = new TemplateGroupReader(parser.SourceName, errorListener);
        parser.AddErrorListener(new ParseErrorListener(errorListener, visitor));
        var res = process(visitor, parser);
        var lexerErrors = lexerOutput.ToString().Split(Environment.NewLine);
        var hasLexicalErrors = false;
        foreach (var line in lexerErrors.Where(s => !string.IsNullOrWhiteSpace(s))) {
            errorListener.CompileTimeError(TemplateErrorType.LexerError, sourceName, null, null, line);
            hasLexicalErrors = true;
        }
        return !visitor._hasSyntaxErrors && !hasLexicalErrors ? res : defaultValue;
    }

    private TemplateGroupReader(string sourceName, ITemplateErrorListener errorListener) {
        _sourceName = sourceName;
        _errorListener = errorListener;
    }

    private TemplateGroup VisitGroup(TemplateGroupParser.GroupContext group) {
        if (group.delimiters() != null) {
            VisitDelimiters(group.delimiters());
        }
        if (group.imports() != null) {
            VisitImports(group.imports());
        }
        foreach (var def in group.definition()) {
            VisitDefinition(def);
        }
        return new TemplateGroup(
            _templates.ToDictionary(t => t.Key, t => t.Value.Template),
            _dictionaries.ToDictionary(d => d.Key, d => d.Value.Dictionary)) {
            ErrorListener = _errorListener,
            PublicTemplates = _templates.Where(t => t.Value.IsPublic).Select(t => t.Key)
                .Concat(_publicDeclarations).ToHashSet(),
            PublicDictionaries = _dictionaries.Where(d => d.Value.IsPublic).Select(d => d.Key).ToHashSet()
        };
    }

    private void VisitDefinition(TemplateGroupParser.DefinitionContext def) {
        if (def.dictDef() != null) {
            VisitDictDef(def.dictDef());
        }
        if (def.templateDef() != null) {
            VisitTemplateDef(def.templateDef());
        }
        if (def.templateAlias() != null) {
            VisitTemplateAlias(def.templateAlias());
        }
        if (def.publicDeclaration() != null) {
            _publicDeclarations.Add(def.publicDeclaration().name.Text);
        }
    }

    private void VisitDelimiters(TemplateGroupParser.DelimitersContext delimiters) {
        // Parser can recognize delimiters only once:
        Debug.Assert(_delimiters == null);
        var startStr = delimiters.startDelim.Text;
        var stopStr = delimiters.stopDelim.Text;
        // delimiter strings have three characters including quotes, e.g. "<" and ">"
        if (startStr.Length != 3) {
            _errorListener.CompileTimeError(
                TemplateErrorType.InvalidDelimiter, _sourceName, delimiters.startDelim, null, startStr);
            return;
        }
        if (stopStr.Length != 3) {
            _errorListener.CompileTimeError(
                TemplateErrorType.InvalidDelimiter, _sourceName, delimiters.stopDelim, null, stopStr);
            return;
        }
        _delimiters = new Delimiters(startStr[1], stopStr[1]);
    }

    private void VisitImports(TemplateGroupParser.ImportsContext imports) {
        _imports = imports.STRING().Select(import => import.GetText().Unquote()).ToArray();
    }

    private void VisitTemplateAlias(TemplateGroupParser.TemplateAliasContext alias) {
        Debug.Assert(alias.from != null);
        Debug.Assert(alias.to != null);
        if (!_templates.TryGetValue(alias.from.Text, out var template)) {
            _errorListener.CompileTimeError(TemplateErrorType.AliasTargetUndefined,
                _sourceName, alias.Start, null, alias.from.Text, alias.to.Text);
            return;
        }
        AddTemplate(alias.to.Text, template.Template, alias.from, null, isPublic: alias.publicModifier() != null);
    }

    private CompiledTemplate? VisitTemplateDef(TemplateGroupParser.TemplateDefContext templateDef) {
        Debug.Assert(templateDef.name != null);
        var name = templateDef.name.Text;
        if (_templates.ContainsKey(name)) {
            _errorListener.CompileTimeError(
                TemplateErrorType.TemplateRedefinition,
                _sourceName,
                templateDef.Start,
                null,
                name);
            return null;
        }
        if (_dictionaries.ContainsKey(name)) {
            _errorListener.CompileTimeError(
                TemplateErrorType.MapRedefinitionAsTemplate, _sourceName, templateDef.Start, null, name);
            return null;
        }
        string templateContent;
        var ignoreNewLine = false;
        if (templateDef.STRING() != null) {
            templateContent = templateDef.STRING().GetText().Unquote();
        } else if (templateDef.BIGSTRING_NO_NL() != null) {
            templateContent = templateDef.BIGSTRING_NO_NL().GetText().Unquote(2).Replace(@"\%\>", "\\%>");
            ignoreNewLine = true;
        } else if (templateDef.BIGSTRING() != null) {
            templateContent = templateDef.BIGSTRING().GetText().Unquote(2)
                .TrimOneNewLineOnBothEnds()
                .ReplaceEscapedRightAngle();
        } else {
            return null;
        }
        FormalParameter[]? args = null;
        string templateName;
        string fullyQualifiedTemplateName;
        RegionType? regionType = null;
        if (templateDef.enclosing == null) {
            // this is a definition of a template
            fullyQualifiedTemplateName = templateDef.name.Text;
            templateName = fullyQualifiedTemplateName;
            if (templateDef.formalArgs() != null) {
                args = VisitFormalArgs(templateDef.formalArgs()).Arguments;
            }
        } else {
            // this is a definition of a region
            var regionSurroundingTemplateName = templateDef.enclosing.Text;
            fullyQualifiedTemplateName = TemplateGroup.MangledRegionName(regionSurroundingTemplateName, name);
            templateName = templateDef.enclosing.Text;
            regionType = RegionType.Explicit;
        }
        if (_hasSyntaxErrors) {
            // do not continue to parsing the inner template
            return null;
        }
        var compiledTemplate = TemplateCompiler.Compile(
            templateContent,
            templateName,
            templateDef.Start.TokenSource.SourceName,
            _errorListener,
            templateDef.Start,
            _delimiters?.StartChar,
            _delimiters?.StopChar,
            ignoreNewLine,
            args);
        // the grammar allows the modifier on templates only, not on regions
        AddTemplate(fullyQualifiedTemplateName, compiledTemplate, templateDef.name, regionType,
            isPublic: templateDef.publicModifier() != null);
        // make regions from this template available for look-up in the group
        foreach (var regionTemplate in compiledTemplate.RegionTemplates) {
            AddTemplate(regionTemplate.Name, regionTemplate, templateDef.name,
                regionTemplate.IsEmpty ? RegionType.Implicit : RegionType.Embedded, isPublic: false);
        }
        return compiledTemplate;
    }

    private FormalArgumentListResult VisitFormalArgs(TemplateGroupParser.FormalArgsContext args) {
        var toCompile = new List<(FormalParameter, string, IToken)>();
        var res = new List<FormalParameter>();
        var hasOptionalParameter = false;
        foreach (var fa in args.formalArg().Select(VisitFormalArg)) {
            var index = res.Count;
            switch (fa) {
                case FormalArgValueResult faValue:
                    res.Add(new FormalParameter(faValue.Name, index, faValue.ValueText, faValue.Value));
                    hasOptionalParameter = true;
                    break;
                case FormalArgTemplateResult faTemplate:
                    var param = new FormalParameter(faTemplate.Name, index);
                    toCompile.Add((param, faTemplate.TemplateText, faTemplate.Token));
                    res.Add(param);
                    hasOptionalParameter = true;
                    break;
                default:
                    if (hasOptionalParameter) {
                        _errorListener.CompileTimeError(
                            TemplateErrorType.RequiredParameterAfterOptional, _sourceName, args.Start, null);
                    }
                    res.Add(new FormalParameter(fa.Name, index));
                    break;
            }
        }
        var formalArgs = res.ToArray();
        foreach (var (paramWithTemplateDefault, templateText, templateToken) in toCompile) {
            Debug.Assert(templateText.Length >= 2);
            Debug.Assert(templateText[0] == '{');
            Debug.Assert(templateText[^1] == '}');
            var templateAsExpr = templateText.Unquote().TrimStart();
            var compiledTemplate = TemplateCompiler.Compile(templateAsExpr, "<anonymous>",
                templateToken.TokenSource.SourceName, _errorListener, templateToken,
                _delimiters?.StartChar, _delimiters?.StopChar, ignoreNewLine: false, formalArgs);
            paramWithTemplateDefault.SetTemplateDefault(compiledTemplate, templateText);
        }
        return new FormalArgumentListResult(formalArgs);
    }

    private FormalArgResult VisitFormalArg(TemplateGroupParser.FormalArgContext arg) {
        var name = arg.ID().GetText();
        if (arg.STRING() != null) {
            var stringText = arg.STRING().GetText();
            return new FormalArgValueResult(name, stringText.Unquote(), stringText);
        }
        if (arg.TRUE() != null) {
            return new FormalArgValueResult(name, true, arg.TRUE().GetText());
        }
        if (arg.FALSE() != null) {
            return new FormalArgValueResult(name, false, arg.FALSE().GetText());
        }
        if (arg.LBRACK() != null) {
            return new FormalArgValueResult(name, Array.Empty<object>(), "[]");
        }
        if (arg.ANON_TEMPLATE() != null) {
            var template = arg.ANON_TEMPLATE();
            return new FormalArgTemplateResult(name, template.Symbol, template.GetText());
        }
        return new FormalArgResult(name);
    }

    private void VisitDictDef(TemplateGroupParser.DictDefContext dict) {
        var dictName = dict.ID().GetText();
        var isPublic = dict.publicModifier() != null;
        if (_dictionaries.ContainsKey(dictName)) {
            _errorListener.CompileTimeError(
                TemplateErrorType.MapRedefinition, _sourceName, dict.Start, null, dictName);
            return;
        }
        if (_templates.ContainsKey(dictName)) {
            _errorListener.CompileTimeError(
                TemplateErrorType.TemplateRedefinitionAsMap, _sourceName, dict.Start, null, dictName);
            return;
        }
        if (dict.dictPairs() == null) {
            _dictionaries.Add(dictName, new DictionaryDefinition(TemplateDictionary.Empty, isPublic));
            return;
        }
        var res = new TemplateDictionary();
        var pairs = VisitDictPairs(dict.dictPairs());
        foreach (var kvp in pairs.Kvp) {
            switch (kvp.Value) {
                case DictionaryKeyResult:
                    res.AddMappingToKey(kvp.Key);
                    break;
                case DictionaryValueResult val:
                    res.Add(kvp.Key, val.Value);
                    break;
                default: // DictionaryEmptyResult
                    res.Add(kvp.Key, null);
                    break;
            }
        }
        if (pairs.Default != null) {
            switch (pairs.Default.Value) {
                case DictionaryEmptyResult:
                    res.DefaultValue = null;
                    break;
                case DictionaryValueResult valueResult:
                    res.DefaultValue = valueResult.Value;
                    break;
                default: // DictionaryKeyResult
                    res.SetDefaultMappingToKey();
                    break;
            }
        }
        _dictionaries.Add(dictName, new DictionaryDefinition(res, isPublic));
    }

    private DictPairsResult VisitDictPairs(TemplateGroupParser.DictPairsContext pairs) =>
        new (pairs.keyValuePair().Select(VisitKeyValuePair).ToArray(),
            pairs.defaultKvp != null ? VisitDefaultValuePair(pairs.defaultKvp) : null);

    private KeyValueResult VisitKeyValuePair(TemplateGroupParser.KeyValuePairContext kvp) {
        var key = kvp.STRING().GetText().Unquote();
        return new KeyValueResult(key, VisitKeyValue(kvp.keyValue(), key));
    }

    private DictionaryDefaultResult VisitDefaultValuePair(TemplateGroupParser.DefaultValuePairContext dkv) =>
        new (VisitKeyValue(dkv.keyValue(), "default"));

    private DictionaryResult VisitKeyValue(TemplateGroupParser.KeyValueContext kv, string keyName) {
        if (kv.ID() != null) {
            // the grammar admits only "key" and "null" here
            return kv.ID().GetText() == "key" ? DictionaryKeyRes : DictionaryNullValueRes;
        }
        if (kv.STRING() != null) {
            return new DictionaryValueResult(kv.STRING().GetText().Unquote().ReplaceEscapes());
        }
        if (kv.TRUE() != null || kv.FALSE() != null) {
            return new DictionaryValueResult(kv.TRUE() != null);
        }
        if (kv.LBRACK() != null) {
            return new DictionaryValueResult(Array.Empty<object>());
        }
        if (kv.BIGSTRING() != null) {
            return new DictionaryValueResult(
                CompileAnonymous(
                    kv.BIGSTRING().GetText().Unquote(2).ReplaceEscapedRightAngle(), kv.Start));
        }
        if (kv.BIGSTRING_NO_NL() != null) {
            return new DictionaryValueResult(
                CompileAnonymous(kv.BIGSTRING_NO_NL().GetText().Unquote(2), kv.Start, ignoreNewLine: true));
        }
        if (kv.ANON_TEMPLATE() != null) {
            return new DictionaryValueResult(
                CompileAnonymous(kv.ANON_TEMPLATE().GetText().Unquote(), kv.Start));
        }
        _errorListener.CompileTimeError(TemplateErrorType.MissingValueForKey, _sourceName, kv.Start, kv.exception, keyName);
        return DictionaryEmptyRes;
    }

    private CompiledTemplate CompileAnonymous(string template, IToken token, bool ignoreNewLine = false) =>
        TemplateCompiler.CompileAnonymous(template, token.TokenSource.SourceName, _errorListener, token, _delimiters?.StartChar, _delimiters?.StopChar, ignoreNewLine);

    /* If this region was previously defined, the following actions should be taken:
     *
     *      Previous type   Current type   Result   Applied     Reason
     *      -------------   ------------   ------   -------     ------
     *      Implicit   ->   Implicit       Success  Previous    A rule may make multiple implicit references to the same region.
     *                                                          Keeping either has the same semantics, so the existing one is
     *                                                          used for slightly less overhead.
     *      Implicit   ->   Explicit       Success  Current     A region with previous implicit references is now being explicitly
     *                                                          defined.
     *      Implicit   ->   Embedded       Success  Current     A region with previous implicit references is now being defined
     *                                                          with an embedded region.
     *      Explicit   ->   Implicit       Success  Previous    An explicitly defined region is now being implicitly referenced.
     *                                                          Make sure to keep the previous explicit definition as the actual
     *                                                          definition.
     *      Explicit   ->   Explicit       Error    Previous    Multiple explicit definitions exist for the same region (template
     *                                                          redefinition error). Give an error and use the previous one.
     *      Explicit   ->   Embedded       Warning  Previous    An explicit region definition already exists for the current
     *                                                          embedded region definition. The explicit definition overrides the
     *                                                          embedded definition and a warning is given since the embedded
     *                                                          definition is hidden.
     *      Embedded   ->   Implicit       Success  Previous    A region with an embedded definition is now being implicitly
     *                                                          referenced. The embedded definition should be used.
     *      Embedded   ->   Explicit       Warning  Current     A region with an embedded definition is now being explicitly
     *                                                          defined. The explicit definition overrides the embedded
     *                                                          definition and a warning is given since the embedded definition
     *                                                          is hidden.
     *      Embedded   ->   Embedded       Error    Previous    Multiple embedded definitions of the same region were given in a
     *                                                          template. Give an error and use the previous one.
     */
    private void AddTemplate(string fullName, CompiledTemplate template, IToken token, RegionType? regionType, bool isPublic) {
        var unmangled =  TemplateGroup.UnmangledRegionName(fullName, out var t, out var r) ? $"{t}.{r}" : fullName;
        if (_templates.TryGetValue(fullName, out var existing)) {
            if (!existing.RegionType.HasValue) {
                _errorListener.CompileTimeError(TemplateErrorType.TemplateRedefinition, _sourceName, token, null, fullName);
                return;
            }
            if (regionType != RegionType.Implicit && regionType == existing.RegionType) {
                _errorListener.CompileTimeError(
                    regionType == RegionType.Embedded
                        ? TemplateErrorType.EmbeddedRegionRedefinition
                        : TemplateErrorType.RegionRedefinition, _sourceName, token, null, unmangled);
                // keep the previous region definition
                return;
            }
            switch (regionType) {
                // handle the Explicit/Embedded and Embedded/Explicit warning cases
                case RegionType.Embedded when existing.RegionType == RegionType.Explicit:
                case RegionType.Explicit when existing.RegionType == RegionType.Embedded: {
                    _errorListener.Warning(TemplateErrorType.HiddenEmbeddedRegionDefinition,
                        _sourceName, token, unmangled);
                    // keep the previous one only if that's the explicit definition
                    if (regionType == RegionType.Explicit) {
                        return;
                    }
                    break;
                }
                // else if the current definition type is implicit, keep the previous one
                case RegionType.Implicit: {
                    return;
                }
            }
        } else if (regionType == RegionType.Explicit && _templates.ContainsKey(t!)) {
            _errorListener.CompileTimeError(TemplateErrorType.NoSuchRegion, _sourceName, token, null, t!, r!);
            return;
        }
        _templates[fullName] = new (template, regionType, isPublic);
    }

    private class ParseErrorListener : BaseErrorListener {
        private readonly ITemplateErrorListener _listener;
        private readonly TemplateGroupReader _groupReaderVisitor;
        public ParseErrorListener(ITemplateErrorListener listener, TemplateGroupReader groupReaderVisitor) {
            _listener = listener;
            _groupReaderVisitor = groupReaderVisitor;
        }
        public override void SyntaxError(TextWriter output, IRecognizer recognizer, IToken offendingSymbol, int line, int charPositionInLine,
            string msg, RecognitionException? e) {
            _listener.CompileTimeError(TemplateErrorType.SyntaxError, offendingSymbol.TokenSource.SourceName, offendingSymbol, e, msg);
            _groupReaderVisitor._hasSyntaxErrors = true;
        }
    }

    private record TemplateDefinition(CompiledTemplate Template, RegionType? RegionType, bool IsPublic);
    private record DictionaryDefinition(TemplateDictionary Dictionary, bool IsPublic);

    private abstract record ReaderResult;
    private record FormalArgumentListResult(FormalParameter[] Arguments) : ReaderResult;
    private record FormalArgResult(string Name) : ReaderResult;
    private record FormalArgValueResult(string Name, object Value, string ValueText) : FormalArgResult(Name);
    private record FormalArgTemplateResult(string Name, IToken Token, string TemplateText) : FormalArgResult(Name);
    private record DictPairsResult(KeyValueResult[] Kvp, DictionaryDefaultResult? Default) : ReaderResult;
    private record KeyValueResult(string Key, DictionaryResult Value) : ReaderResult;
    private record DictionaryDefaultResult(DictionaryResult Value) : ReaderResult;
    private abstract record DictionaryResult : ReaderResult;
    private record DictionaryKeyResult : DictionaryResult;
    private record DictionaryEmptyResult : DictionaryResult;
    private record DictionaryValueResult(object? Value) : DictionaryResult;
    private record DictionaryNullValueResult() : DictionaryValueResult(Value:null);
    private record Delimiters(char StartChar, char StopChar);

    private static readonly DictionaryEmptyResult DictionaryEmptyRes = new ();
    private static readonly DictionaryKeyResult DictionaryKeyRes = new ();
    private static readonly DictionaryNullValueResult DictionaryNullValueRes = new ();
}
