using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Antlr4.Runtime;
using StringTemplate5.Runtime;

namespace StringTemplate5.Compiler;

internal class TemplateGroupReader {

    private readonly string _prefix;

    private readonly string _sourceName;

    private readonly ITemplateErrorListener _errorListener;

    private Delimiters? _delimiters;

    private string[] _imports = [];

    private readonly Dictionary<string,(CompiledTemplate Template, IToken Token)> _templates = new();

    private readonly Dictionary<string,TemplateDictionary> _dictionaries = new();

    public static ITemplateGroup ReadGroup(string prefix, string template, ITemplateErrorListener errorListener) =>
        ReadGroup(prefix, new StringReader(template), "<str>", errorListener);

    public static ITemplateGroup ReadGroup(string prefix, TextReader templateStr, string sourceName, ITemplateErrorListener errorListener) {
        var stream = new AntlrInputStream(templateStr) {
            name = sourceName
        };
        var lexer = new TemplateGroupLexer(stream);
        var tokens = new CommonTokenStream(lexer);
        var parser = new TemplateGroupParser(tokens);
        parser.RemoveErrorListeners();
        parser.AddErrorListener(new ParseErrorListener(errorListener));
        return ReadGroup(prefix, parser, errorListener);
    }

    private static ITemplateGroup ReadGroup(
        string prefix,
        TemplateGroupParser parser,
        ITemplateErrorListener errorListener
    ) {
        var visitor = new TemplateGroupReader(prefix, parser.SourceName, errorListener);
        visitor.VisitGroup(parser.group());
        return visitor.Result;
    }

    private ITemplateGroup Result {
        get {
            // make region templates from templates in the group available for look-up in the group
            var allTemplates = _templates.Values.ToArray();
            foreach (var templateWithSource in allTemplates) {
                foreach (var regionTemplate in templateWithSource.Template.RegionTemplates) {
                    if (_templates.TryGetValue(regionTemplate.Name, out var existing)) {
                        var unmangled =  TemplateGroup.UnmangledRegionName(regionTemplate.Name, out var t, out var r) ?
                            $"{t}.{r}" : templateWithSource.Template.Name;
                        _errorListener.CompileTimeError(
                            TemplateErrorType.HiddenEmbeddedRegionDefinition, _sourceName, existing.Token, null, unmangled);
                        continue;
                    }
                    _templates.Add(regionTemplate.Name, (regionTemplate, templateWithSource.Token));
                }
            }
            return new TemplateGroup(_templates.ToDictionary(t => t.Key, t => t.Value.Template), _dictionaries);
        }
    }

    private TemplateGroupReader(string prefix, string sourceName, ITemplateErrorListener errorListener) {
        _prefix = prefix;
        _sourceName = sourceName;
        _errorListener = errorListener;
    }

    private void VisitGroup(TemplateGroupParser.GroupContext group) {
        //delimiters? imports? (templateDef | dictDef
        if (group.delimiters() != null) {
            VisitDelimiters(group.delimiters());
        }
        if (group.imports() != null) {
            VisitImports(group.imports());
        }
        if (group.dictDef() != null) {
            foreach (var dict in group.dictDef()) {
                VisitDictDef(dict);
            }
        }
        if (group.templateDef() != null) {
            foreach (var template in group.templateDef()) {
                VisitTemplateDef(template);
            }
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
                TemplateErrorType.InvalidDelimiter, startStr, delimiters.Start, null, startStr);
            return;
        }
        if (stopStr.Length != 3) {
            _errorListener.CompileTimeError(
                TemplateErrorType.InvalidDelimiter, stopStr, delimiters.Stop, null, stopStr);
            return;
        }
        _delimiters = new Delimiters(startStr[1], stopStr[1]);
    }

    private void VisitImports(TemplateGroupParser.ImportsContext imports) {
        _imports = imports.STRING().Select(import => import.GetText().Unquote()).ToArray();
    }

    private void VisitTemplateDef(TemplateGroupParser.TemplateDefContext templateDef) {
        if (templateDef.aliasFrom != null) {
            Debug.Assert(templateDef.aliasTo != null);
            // TODO: Actually define the alias
            return;
        }
        if (templateDef.name != null) {
            var name = templateDef.name.Text;
            string templateContent;
            var ignoreNewLine = false;
            if (templateDef.STRING() != null) {
                templateContent = templateDef.STRING().GetText().Unquote();
            } else if (templateDef.BIGSTRING_NO_NL() != null) {
                templateContent = templateDef.BIGSTRING_NO_NL().GetText().Unquote(2).Replace(@"\%\>", "\\%>");
                ignoreNewLine = true;
            } else if (templateDef.BIGSTRING() != null) {
                templateContent = templateDef.BIGSTRING().GetText().Unquote(2).TrimOneNewLineOnBothEnds().ReplaceEscapedRightAngle();
            } else {
                return;
            }
            if (templateDef.enclosing == null) {
                // this is a definition of a template
                var args = templateDef.formalArgs() != null ? VisitFormalArgs(templateDef.formalArgs()).Arguments : [];
                var fullyQualifiedTemplateName = $"{_prefix}{templateDef.name.Text}";
                var compiledTemplate = TemplateCompiler.Compile(
                    templateContent,
                    fullyQualifiedTemplateName,
                    templateDef.Start.TokenSource.SourceName,
                    _errorListener,
                    _delimiters?.StartChar,
                    _delimiters?.StopChar,
                    ignoreNewLine,
                    args);
                _templates.Add(fullyQualifiedTemplateName, (compiledTemplate, templateDef.name));
            } else {
                // this is a definition of a region
                var regionSurroundingTemplateName = $"{_prefix}{templateDef.enclosing.Text}";
                var templateName = TemplateGroup.MangledRegionName(regionSurroundingTemplateName, name);
                var compiledTemplate = TemplateCompiler.Compile(
                    templateContent,
                    templateDef.enclosing.Text,
                    templateDef.Start.TokenSource.SourceName,
                    _errorListener,
                    _delimiters?.StartChar,
                    _delimiters?.StopChar,
                    ignoreNewLine);
                _templates.Add(templateName, (compiledTemplate, templateDef.name));
            }
            return;
        }
        _errorListener.InternalError(TemplateErrorType.InternalError, null,
            "VisitTemplateDef parser does not cover all cases.");
        throw new InvalidOperationException();
    }

    private FormalArgumentListResult VisitFormalArgs(TemplateGroupParser.FormalArgsContext args) {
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
                    res.Add(new FormalParameter(faTemplate.Name, index, faTemplate.TemplateText, faTemplate.Template));
                    hasOptionalParameter = true;
                    break;
                default:
                    if (hasOptionalParameter) {
                        _errorListener.CompileTimeError(
                            TemplateErrorType.RequiredParameterAfterOptional, fa.Name, args.Start, null);
                    }
                    res.Add(new FormalParameter(fa.Name, index));
                    break;
            }
        }
        return new FormalArgumentListResult(res.ToArray());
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
            var templateText = arg.ANON_TEMPLATE().GetText();
            var startDelim = _delimiters?.StartChar ?? '<';
            var stopDelim = _delimiters?.StopChar ?? '>';
            var templateAsExpr = $"{startDelim}{templateText}{stopDelim}";
            return new FormalArgTemplateResult(name, Compile(templateAsExpr, arg.Start.TokenSource.SourceName), templateText);
        }
        return new FormalArgResult(name);
    }

    private void VisitDictDef(TemplateGroupParser.DictDefContext dict) {
        var dictName = dict.ID().GetText();
        if (_dictionaries.ContainsKey(dictName)) {
            _errorListener.CompileTimeError(
                TemplateErrorType.MapRedefinition, dictName, dict.Start, null, dictName);
            return;
        }
        if (_templates.ContainsKey(dictName)) {
            _errorListener.CompileTimeError(
                TemplateErrorType.TemplateRedefinitionAsMap, dictName, dict.Start, null, dictName);
            return;
        }
        if (dict.dictPairs() == null) {
            _dictionaries.Add(dictName, TemplateDictionary.Empty);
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
                case DictionaryEmptyResult:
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
                case DictionaryKeyResult:
                    res.SetDefaultMappingToKey();
                    break;
            }
        }
        _dictionaries.Add(dictName, res);
    }

    private DictPairsResult VisitDictPairs(TemplateGroupParser.DictPairsContext pairs) =>
        new (pairs.keyValuePair().Select(VisitKeyValuePair).ToArray(),
            pairs.defaultKvp != null ? VisitDefaultValuePair(pairs.defaultKvp) : null);

    private KeyValueResult VisitKeyValuePair(TemplateGroupParser.KeyValuePairContext kvp) =>
        new (kvp.STRING().GetText().Unquote(), VisitKeyValue(kvp.keyValue()));

    private DictionaryDefaultResult VisitDefaultValuePair(TemplateGroupParser.DefaultValuePairContext dkv) =>
        new (VisitKeyValue(dkv.keyValue()));

    private DictionaryResult VisitKeyValue(TemplateGroupParser.KeyValueContext kv) {
        if (kv.KEY() != null) {
            return new DictionaryKeyResult();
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
                Compile(kv.BIGSTRING().GetText().Unquote(2).ReplaceEscapedRightAngle(), kv.Start.TokenSource.SourceName));
        }
        if (kv.BIGSTRING_NO_NL() != null) {
            return new DictionaryValueResult(
                Compile(kv.BIGSTRING_NO_NL().GetText().Unquote(2), kv.Start.TokenSource.SourceName, ignoreNewLine: true));
        }
        if (kv.ANON_TEMPLATE() != null) {
            return new DictionaryValueResult(
                Compile(kv.ANON_TEMPLATE().GetText().Unquote(), kv.Start.TokenSource.SourceName));
        }
        return new DictionaryEmptyResult();
    }

    private CompiledTemplate Compile(string template, string sourceName, bool ignoreNewLine = false) =>
        TemplateCompiler.CompileAnonymous(template, sourceName, _errorListener, _delimiters?.StartChar, _delimiters?.StopChar, ignoreNewLine);

    private class ParseErrorListener : BaseErrorListener {
        private readonly ITemplateErrorListener _listener;
        public ParseErrorListener(ITemplateErrorListener listener) {
            _listener = listener;
        }
        public override void SyntaxError(TextWriter output, IRecognizer recognizer, IToken offendingSymbol, int line, int charPositionInLine,
            string msg, RecognitionException? e) {
            _listener.CompileTimeError(TemplateErrorType.SyntaxError, offendingSymbol.TokenSource.SourceName, offendingSymbol, e, msg);
        }
    }

    private abstract record ReaderResult;
    private record FormalArgumentListResult(FormalParameter[] Arguments) : ReaderResult;
    private record FormalArgResult(string Name) : ReaderResult;
    private record FormalArgValueResult(string Name, object Value, string ValueText) : FormalArgResult(Name);
    private record FormalArgTemplateResult(string Name, CompiledTemplate Template, string TemplateText) : FormalArgResult(Name);
    private record DictPairsResult(KeyValueResult[] Kvp, DictionaryDefaultResult? Default) : ReaderResult;
    private record KeyValueResult(string Key, DictionaryResult Value) : ReaderResult;
    private record DictionaryDefaultResult(DictionaryResult Value) : ReaderResult;
    private abstract record DictionaryResult : ReaderResult;
    private record DictionaryKeyResult : DictionaryResult;
    private record DictionaryEmptyResult : DictionaryResult;
    private record DictionaryValueResult(object Value) : DictionaryResult;
    private record Delimiters(char StartChar, char StopChar);
}
