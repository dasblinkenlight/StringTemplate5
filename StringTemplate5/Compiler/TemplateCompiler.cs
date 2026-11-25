using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using Antlr4.Runtime;
using StringTemplate5.Compiler.Parser;
using StringTemplate5.Runtime;

namespace StringTemplate5.Compiler;

// Runtime context, iteration number -> number of chars written
using CompiledTemplateDelegate = Func<TemplateRuntimeContext,int,int>;

internal class TemplateCompiler {

    private readonly ITemplateErrorListener _errorListener;
    private readonly string _templateName;
    private bool _isAfterIndent;
    private bool _isIndirect;
    private bool _hasSyntaxErrors;

    private SymbolTable _symbolTable = new();
    private const string SubtemplateArgI = "i";
    private const string SubtemplateArgI0 = "i0";
    private const string ImplicitParameterName = "it";
    private readonly List<CompiledTemplate> _subTemplates = [];
    // references of the template being compiled; replaced while a region is compiled
    private List<TemplateReference> _references = [];

    public static CompiledTemplate CompileAnonymous(
        string template,
        string sourceName,
        ITemplateErrorListener errorListener,
        IToken? templateToken = null,
        char? delimiterStartChar = null,
        char? delimiterStopChar = null,
        bool ignoreNewLine = false
    ) => Compile(template, "<anonymous>", sourceName, errorListener, templateToken, delimiterStartChar, delimiterStopChar, ignoreNewLine, []);

    public static CompiledTemplate Compile(
        string template,
        string name,
        string sourceName,
        ITemplateErrorListener errorListener,
        IToken? templateToken = null,
        char? delimiterStartChar = null,
        char? delimiterStopChar = null,
        bool ignoreNewLine = false,
        FormalParameter[]? parameters = null
    ) {
        var stream = new AntlrInputStream(new StringReader(template)) { name = sourceName };
        var lexer = new TemplateLexer(
            errorListener,
            stream,
            ignoreNewLine: ignoreNewLine,
            templateToken: templateToken,
            delimiterStartChar: delimiterStartChar ?? '<',
            delimiterStopChar: delimiterStopChar ?? '>');
        var tokens = new CommonTokenStream(lexer);
        var parser = new TemplateParser(tokens);
        return Compile(parser, name, template, errorListener, parameters);
    }

    private static CompiledTemplate Compile(
        TemplateParser parser,
        string name,
        string fullText,
        ITemplateErrorListener errorListener,
        FormalParameter[]? parameters
    ) {
        var visitor = new TemplateCompiler(name, errorListener, parameters);
        parser.RemoveErrorListeners();
        parser.AddErrorListener(new ParseErrorListener(errorListener, visitor));
        var expression = visitor.VisitFullTemplate(parser.fullTemplate());
        var impl = Expression.Lambda<CompiledTemplateDelegate>(expression.Block, lambdaParams).Compile();
        var parametersInOrder = visitor._symbolTable.ToFormalParameters();
        return new CompiledTemplate(
            name,
            fullText.RemoveUnnecessarySlashes(),
            parametersInOrder,
            impl,
            visitor._subTemplates.Where(t => TemplateGroup.IsRegionName(t.Name))) {
            References = visitor._references
        };
    }

    // Only the first reference of a kind to a name is kept: the repeats resolve the same way
    private void AddReference(TemplateReferenceKind kind, string? name, IToken token) {
        if (!_references.Any(r => r.Kind == kind && r.Name == name)) {
            _references.Add(new TemplateReference(kind, name, token));
        }
    }

    private TemplateCompiler(string templateName, ITemplateErrorListener errorListener, FormalParameter[]? parameters) {
        _templateName = templateName;
        _errorListener = errorListener;
        if (parameters == null) {
            return;
        }
        foreach (var parameter in parameters) {
            if (!_symbolTable.AddSymbolForFormalParameter(parameter)) {
                _errorListener.CompileTimeError(TemplateErrorType.DuplicateParameterName,
                    templateName, null, null, parameter.Name);
            }
        }
    }

    private static readonly MethodInfo writeTextMethodInfo =
        typeof(TemplateRuntimeContext).GetMethod(nameof(TemplateRuntimeContext.WriteText))!;
    private static readonly MethodInfo pushIndentMethodInfo = typeof(ITemplateWritingController).
        GetMethod(nameof(ITemplateWritingController.PushIndentation), [typeof(string)])!;
    private static readonly MethodInfo popIndentMethodInfo = typeof(ITemplateWritingController).
        GetMethod(nameof(ITemplateWritingController.PopIndentation))!;

    private static readonly MethodInfo checkTrueMethodInfo = typeof(Builtin).
        GetMethod(nameof(Builtin.CheckTrue))!;
    private static readonly MethodInfo builtinFirstMethodInfo = typeof(Builtin).GetMethod(nameof(Builtin.First))!;
    private static readonly MethodInfo builtinLastMethodInfo = typeof(Builtin).GetMethod(nameof(Builtin.Last))!;
    private static readonly MethodInfo builtinRestMethodInfo = typeof(Builtin).GetMethod(nameof(Builtin.Rest))!;
    private static readonly MethodInfo builtinTruncMethodInfo = typeof(Builtin).GetMethod(nameof(Builtin.Trunc))!;
    private static readonly MethodInfo builtinStripMethodInfo = typeof(Builtin).GetMethod(nameof(Builtin.Strip))!;
    private static readonly MethodInfo builtinTrimMethodInfo = typeof(Builtin).GetMethod(nameof(Builtin.Trim))!;
    private static readonly MethodInfo builtinLengthMethodInfo = typeof(Builtin).GetMethod(nameof(Builtin.Length))!;
    private static readonly MethodInfo builtinStrlenMethodInfo = typeof(Builtin).GetMethod(nameof(Builtin.Strlen))!;
    private static readonly MethodInfo builtinReverseMethodInfo = typeof(Builtin).GetMethod(nameof(Builtin.Reverse))!;

    private static readonly Dictionary<string,(MethodInfo Method, bool RequiresString)> Builtins = new() {
        ["first"] = (builtinFirstMethodInfo, false),
        ["last"] = (builtinLastMethodInfo, false),
        ["rest"] = (builtinRestMethodInfo, false),
        ["trunc"] = (builtinTruncMethodInfo, false),
        ["strip"] = (builtinStripMethodInfo, false),
        ["trim"] = (builtinTrimMethodInfo, true),
        ["length"] = (builtinLengthMethodInfo, false),
        ["strlen"] = (builtinStrlenMethodInfo, true),
        ["reverse"] = (builtinReverseMethodInfo, false)
    };

    private static readonly ConstructorInfo templateArgumentsConstructorInfo = typeof(TemplateArguments).
        GetConstructor([typeof(object[]), typeof(string[]), typeof(bool)])!;

    private static readonly MethodInfo toStringMethodInfo =
        typeof(TemplateRuntimeContext).GetMethod(nameof(TemplateRuntimeContext.ToString), [typeof(object)])!;
    private static readonly MethodInfo getAttrMethodInfo =
        typeof(TemplateRuntimeContext).GetMethod(nameof(TemplateRuntimeContext.GetAttribute))!;
    private static readonly MethodInfo getFrameAttrMethodInfo =
        typeof(TemplateRuntimeContext).GetMethod(nameof(TemplateRuntimeContext.GetFrameAttribute))!;
    private static readonly MethodInfo writeObjectMethodInfo =
        typeof(TemplateRuntimeContext).GetMethod(nameof(TemplateRuntimeContext.WriteObjectWithOptions))!;
    private static readonly MethodInfo getObjectPropertyMethodInfo =
        typeof(TemplateRuntimeContext).GetMethod(nameof(TemplateRuntimeContext.GetObjectProperty))!;
    private static readonly MethodInfo applyTemplateMethodInfo =
        typeof(TemplateRuntimeContext).GetMethod(nameof(TemplateRuntimeContext.ApplyTemplate))!;
    private static readonly MethodInfo getTemplateMethodInfo =
        typeof(TemplateRuntimeContext).GetMethod(nameof(TemplateRuntimeContext.GetTemplate))!;
    private static readonly MethodInfo getImportedTemplateMethodInfo =
        typeof(TemplateRuntimeContext).GetMethod(nameof(TemplateRuntimeContext.GetImportedTemplate))!;
    private static readonly MethodInfo bindSubtemplateMethodInfo =
        typeof(TemplateRuntimeContext).GetMethod(nameof(TemplateRuntimeContext.BindSubtemplate))!;
    private static readonly MethodInfo runTemplateMethodInfo =
        typeof(TemplateRuntimeContext).GetMethod(nameof(TemplateRuntimeContext.RunTemplate))!;
    private static readonly MethodInfo writeTemplateMapMethodInfo =
        typeof(TemplateRuntimeContext).GetMethod(nameof(TemplateRuntimeContext.WriteTemplateMap))!;
    private static readonly MethodInfo writeTemplateCallMethodInfo =
        typeof(TemplateRuntimeContext).GetMethod(nameof(TemplateRuntimeContext.WriteTemplateCall))!;
    private static readonly MethodInfo checkIsStringMethodInfo =
        typeof(TemplateRuntimeContext).GetMethod(nameof(TemplateRuntimeContext.CheckIsString))!;
    private static readonly MethodInfo addToListMethodInfo =
        typeof(Builtin).GetMethod(nameof(Builtin.AddToList))!;
    private static readonly ConstructorInfo objListConstructorInfo =
        typeof(List<object>).GetConstructor(Type.EmptyTypes)!;

    private static readonly ConstantExpression trueExpression = Expression.Constant(true);
    private static readonly ConstantExpression falseExpression = Expression.Constant(false);
    private static readonly ConstantExpression boxedTrueExpression = Expression.Constant(true, typeof(object));
    private static readonly ConstantExpression boxedFalseExpression = Expression.Constant(false, typeof(object));
    private static readonly ParameterExpression contextParam = Expression.Parameter(typeof(TemplateRuntimeContext), "context");
    private static readonly ParameterExpression iterationCountParam = Expression.Parameter(typeof(int), "iterationCount");
    private static readonly Expression iterationCountExpr = Expression.Convert(iterationCountParam, typeof(object));
    private static readonly Expression iterationCountPlusOneExpr = Expression.Convert(
        Expression.Add(iterationCountParam, Expression.Constant(1)), typeof(object));
    private static readonly ParameterExpression[] lambdaParams = [contextParam, iterationCountParam];
    private static readonly ConstantExpression nullStrExpr = Expression.Constant(null, typeof(string));
    private static readonly ConstantExpression nullObjExpr = Expression.Constant(null, typeof(object));
    private static readonly ConstantExpression nullStrArrayExpr = Expression.Constant(null, typeof(string[]));
    private static readonly ConstantExpression emptyObjArrayExpr = Expression.Constant(Array.Empty<object>());
    private static readonly ConstantExpression zeroExpr = Expression.Constant(0);
    private static readonly ParameterExpression totalCharsVar = Expression.Variable(typeof(int), "totalChars");
    private static readonly ParameterExpression charsCurrentLineVar = Expression.Variable(typeof(int), "charsCurrentLine");
    private static readonly ParameterExpression tmpVar = Expression.Variable(typeof(int), "tmp");
    private static readonly ParameterExpression[] blockLocals = [totalCharsVar, charsCurrentLineVar, tmpVar];
    private static readonly ParameterExpression[] branchLocals = [totalCharsVar, tmpVar];
    private static readonly MemberExpression controllerExpr = Expression.Property(contextParam, nameof(TemplateRuntimeContext.Controller));
    private static readonly MemberExpression newLineExpr = Expression.Property(contextParam, nameof(TemplateRuntimeContext.NewLine));
    private static readonly MemberExpression newLineLengthExpr = Expression.Property(newLineExpr, nameof(string.Length));
    private static readonly BlockExpression popIndentationExpr = Expression.Block(
        Expression.Call(controllerExpr, popIndentMethodInfo), zeroExpr);

    private static ConstantExpression BoolExpression(bool value) => value ? trueExpression : falseExpression;

    private static readonly Dictionary<string,RenderOption> _supportedOptions = new() {
        { "anchor", RenderOption.Anchor },
        { "format", RenderOption.Format },
        { "null", RenderOption.Null },
        { "output", RenderOption.Output },
        { "separator", RenderOption.Separator },
        { "wrap", RenderOption.Wrap }
    };

    private static readonly BlockExpression writeNewlineExpr = Expression.Block(
        Expression.Call(contextParam, writeTextMethodInfo, newLineExpr),
        Expression.Assign(charsCurrentLineVar, Expression.Negate(newLineLengthExpr)),
        newLineLengthExpr
    );

    // makes a block entry from an expression X:
    // tmp = X,
    // totalChars += tmp,
    // charsCurrentLine += tmp,
    // tmp /* the return value from the block */
    private static Expression BlockEntry(Expression expression) => Expression.Block(
        Expression.Assign(tmpVar, expression),
        Expression.AddAssign(totalCharsVar, tmpVar),
        Expression.AddAssign(charsCurrentLineVar, tmpVar),
        tmpVar);

    private static MethodCallExpression ExpressionWriteString(string text) =>
        Expression.Call(contextParam, writeTextMethodInfo, Expression.Constant(text));

    private static BlockExpression ExpressionIndent(string text) => Expression.Block(
        Expression.Call(
        controllerExpr,
        pushIndentMethodInfo,
        Expression.Constant(text)), zeroExpr);

    private static NewExpression ConstructTemplateArgs(ArgsResult argsRes) {
        var (args, argNames, hasPassThrough) = argsRes.Arguments;
        return Expression.New(templateArgumentsConstructorInfo,
            Expression.NewArrayInit(typeof(object), args),
            Expression.Constant(argNames, typeof(string[])),
            BoolExpression(hasPassThrough));
    }

    private Expression ExpressionWriteNewline() => _isAfterIndent
        ? writeNewlineExpr
        : Expression.Condition(
            Expression.MakeBinary(
                ExpressionType.NotEqual,
                charsCurrentLineVar,
                zeroExpr
            ),
            writeNewlineExpr,
            zeroExpr
        );

    private static MethodCallExpression ExpressionGetFrameAttribute(int index) =>
        Expression.Call(contextParam, getFrameAttrMethodInfo, Expression.Constant(index));

    private static MethodCallExpression ExpressionGetAttribute(string attributeName) =>
        Expression.Call(contextParam, getAttrMethodInfo, Expression.Constant(attributeName), falseExpression);

    private static MethodCallExpression ExpressionToString(Expression arg) =>
        Expression.Call(contextParam, toStringMethodInfo, arg);

    private static Expression ExpressionCheckTrue(Expression expression) =>
        expression.Type == typeof(bool) ? expression : Expression.Call(null, checkTrueMethodInfo, expression);

    private static MethodCallExpression ExpressionWriteObject(Expression objExpr, Expression options) =>
        Expression.Call(contextParam, writeObjectMethodInfo, objExpr, options);

    // A template call can be used as a value, which is the text the template writes, or written where it is,
    // which runs the template straight into the output
    private static TemplateCallResult TemplateCall(Expression templateExpr, ArgsResult argsResult, bool preserveIndentation) {
        var args = ConstructTemplateArgs(argsResult);
        var preserve = BoolExpression(preserveIndentation);
        return new TemplateCallResult(
            Expression.Call(contextParam, runTemplateMethodInfo, templateExpr, args, preserve, iterationCountParam),
            templateExpr, args, preserve);
    }

    private TemplateCallResult TemplateCallByName(Expression nameExpr, ArgsResult argsResult) =>
        TemplateCall(Expression.Call(contextParam, getTemplateMethodInfo, nameExpr), argsResult, !_isIndirect);

    private TemplateCallResult SuperTemplateCallByName(string name, ArgsResult argsResult, bool isRegion) {
        var effectiveName = isRegion ? TemplateGroup.MangledRegionName(_templateName, name) : name;
        return TemplateCall(
            Expression.Call(contextParam, getImportedTemplateMethodInfo, Expression.Constant(effectiveName)),
            argsResult,
            preserveIndentation: false);
    }

    private TemplateGenResult VisitFullTemplate(TemplateParser.FullTemplateContext templateAndEof) =>
        VisitTemplate(templateAndEof.template());

    private TemplateGenResult VisitTemplate(TemplateParser.TemplateContext template, bool isBranch = false) {
        var blockExpressions = new List<Expression> {
            Expression.Assign(totalCharsVar, zeroExpr)
        };
        foreach (var elementContext in template.element()) {
            var elementExpressions = VisitElement(elementContext);
            blockExpressions.AddRange(elementExpressions.Exprs.Select(BlockEntry));
        }
        if (isBranch) {
            // subtract to prevent double-counting of characters written to the current line
            blockExpressions.Add(Expression.SubtractAssign(charsCurrentLineVar, totalCharsVar));
        }
        blockExpressions.Add(totalCharsVar);
        return new TemplateGenResult(Expression.Block(isBranch ? branchLocals : blockLocals, blockExpressions));
    }

    private ElementResult VisitElement(TemplateParser.ElementContext element) {
        var res = new List<Expression>();
        var indent = element.elemIndent?.Text;
        if (indent != null) {
            res.Add(ExpressionIndent(indent));
            _isAfterIndent = true;
        }
        if (element.newLineByItself != null) {
            // unconditionally write newline that comes on a line by itself
            res.Add(writeNewlineExpr);
        } else if (element.singleElement() != null) {
            res.Add(VisitSingleElement(element.singleElement()).Expr);
        } else if (element.ifstatOptIndent() != null) {
            var ifStat = VisitIfstatOptIndent(element.ifstatOptIndent());
            if (ifStat.Indent != null) {
                res.Add(ExpressionIndent(ifStat.Indent));
            }
            // build if-then-else chain starting from the back
            Expression ultimateElse;
            if (ifStat.Else != null) {
                ultimateElse = ifStat.Else.Block;
            } else {
                ultimateElse = zeroExpr;
            }
            var ifExpr = ifStat.Ifs.Reverse().Aggregate(
                ultimateElse,
                (current, guarded) => Expression.Condition(
                    guarded.Conditional.Expr,
                    guarded.Template.Block,
                    current));
            res.Add(ifExpr);
            if (ifStat.Indent != null) {
                res.Add(popIndentationExpr);
            }
        } else if (element.regionOptIndent() != null) {
            var region = VisitRegionOptIndent(element.regionOptIndent());
            if (region.Indent != null) {
                res.Add(ExpressionIndent(region.Indent));
            }
            var regionCall = TemplateCallByName(Expression.Constant(region.Name), EmptyArgs);
            res.Add(ExpressionWriteTemplateCall(regionCall, nullStrArrayExpr));
            if (region.Indent != null) {
                res.Add(popIndentationExpr);
            }
        }
        _isAfterIndent = false;
        if (indent != null) {
            res.Add(popIndentationExpr);
        }
        return new ElementResult(res.ToArray());
    }

    private SingleElementResult VisitSingleElement(TemplateParser.SingleElementContext element) {
        Expression res;
        if (element.TEXT() != null) {
            res = ExpressionWriteString(element.TEXT().GetText().Unescape());
        } else if (element.NEWLINE() != null) {
            res = ExpressionWriteNewline();
        } else {
            Debug.Assert(element.expr() != null);
            var exprResult = VisitExpr(element.expr());
            // invalid options have been reported, and are left out
            var options = element.option().Select(VisitOption).OfType<OptionResult>().ToArray();
            if (exprResult is TemplateCallResult call && options.All(IsCallWriteOption)) {
                // a template written where it is runs straight into the output, with the options it applies itself
                res = ExpressionWriteTemplateCall(call, OptionsExpression(options));
            } else if (exprResult is TemplateMapResult map && options.All(IsMapWriteOption)) {
                // so does a map, with the options that it applies itself
                res = ExpressionWriteTemplateMap(map, OptionsExpression(options));
            } else {
                res = ExpressionWriteObject(exprResult.Expr, OptionsExpression(options));
            }
        }
        return new SingleElementResult(res);
    }

    // Runs the called template straight into the output it is written to
    private static MethodCallExpression ExpressionWriteTemplateCall(TemplateCallResult call, Expression options) =>
        Expression.Call(contextParam, writeTemplateCallMethodInfo,
            call.Template, call.Args, call.PreserveIndentation, iterationCountParam, options);

    // Runs the mapped templates straight into the output they are written to
    private static MethodCallExpression ExpressionWriteTemplateMap(TemplateMapResult map, Expression options) =>
        Expression.Call(contextParam, writeTemplateMapMethodInfo, map.Inputs, map.Templates, map.ExtraArgs, options);

    private static bool IsCallWriteOption(OptionResult option) =>
        option.Option is RenderOption.Anchor or RenderOption.Wrap;

    // a map streams unless an option needs the text it writes: format renders it, output writes it elsewhere
    private static bool IsMapWriteOption(OptionResult option) =>
        option.Option != RenderOption.Format && option.Option != RenderOption.Output;

    // The values of the options by RenderOption, or null for an element without options
    private static Expression OptionsExpression(OptionResult[] options) {
        if (options.Length == 0) {
            return nullStrArrayExpr;
        }
        var initializers = Enum.GetNames(typeof(RenderOption)).Select(Expression (_) => nullStrExpr).ToArray();
        foreach (var option in options) {
            initializers[(int)option.Option] = ExpressionToString(option.Expr);
        }
        return Expression.NewArrayInit(typeof(string), initializers);
    }

    private RegionResult VisitRegionOptIndent(TemplateParser.RegionOptIndentContext indentedRegion) =>
        VisitRegion(indentedRegion.region(), indentedRegion.INDENT()?.GetText());

    private RegionResult VisitRegion(TemplateParser.RegionContext region, string? indent) {
        var mangledName = TemplateGroup.MangledRegionName(_templateName, region.ID().GetText());
        // preserve outer state; the region collects its own references, because it can be overridden
        _symbolTable = new SymbolTable(_symbolTable);
        var outerReferences = _references;
        _references = [];
        var expression = VisitTemplate(region.template()).Block;
        var impl = Expression.Lambda<CompiledTemplateDelegate>(expression, lambdaParams).Compile();
        // store new anonymous template for this region
        var regionTemplate = new CompiledTemplate(
            mangledName,
            region.template().GetText(), [], impl) {
            References = _references
        };
        // restore outer state
        _symbolTable = _symbolTable.Parent!;
        _references = outerReferences;
        _subTemplates.Add(regionTemplate);
        return new RegionResult(regionTemplate.Name, region.indentedIfNull == null ? indent : null);
    }

    private SubtemplateResult VisitSubtemplate(TemplateParser.SubtemplateContext subTemplate) {
        // preserve outer state
        _symbolTable = new SymbolTable(_symbolTable);
        var formalArgNames = subTemplate.ID();
        if (formalArgNames.Length > 0) {
            foreach (var argName in formalArgNames.Select(id => id.GetText())) {
                _symbolTable.AddSymbol(argName);
            }
        } else {
            _symbolTable.AddSymbol(ImplicitParameterName, isImplicit: true);
        }
        var expression = VisitTemplate(subTemplate.template()).Block;
        var impl = Expression.Lambda<CompiledTemplateDelegate>(expression, lambdaParams).Compile();
        var parameters = _symbolTable.ToFormalParameters();
        // store new subtemplate
        var subtemplate = new CompiledTemplate(
            $"{CompiledTemplate.AnonymousSubtemplatePrefix}{_subTemplates.Count}",
            subTemplate.template().GetText(),
            parameters,
            impl);
        _subTemplates.Add(subtemplate);
        // restore outer state
        _symbolTable = _symbolTable.Parent!;
        return new SubtemplateResult(
            Expression.Call(contextParam, bindSubtemplateMethodInfo, Expression.Constant(subtemplate)));
    }

    private IfStatResult VisitIfstatOptIndent(TemplateParser.IfstatOptIndentContext indentedIfStat) =>
        VisitIfstat(indentedIfStat.ifstat(), indentedIfStat.INDENT()?.GetText());

    private IfStatResult VisitIfstat(TemplateParser.IfstatContext ifStat, string? indent) {
        var guarded = new List<GuardedTemplateResult> {
            new (VisitConditional(ifStat.conditional()), VisitTemplate(ifStat.template(), isBranch: true))
        };
        if (ifStat.elseifstat() != null) {
            guarded.AddRange(ifStat.elseifstat().Select(VisitElseifstat));
        }
        var elseStat = ifStat.elsestat() != null ? VisitElsestat(ifStat.elsestat()) : null;
        return new IfStatResult(guarded.ToArray(), elseStat, ifStat.indentedIfNull == null ? indent : null);
    }

    private GuardedTemplateResult VisitElseifstat(TemplateParser.ElseifstatContext elseIf) =>
        new (VisitConditional(elseIf.conditional()), VisitTemplate(elseIf.template(), isBranch: true));

    private TemplateGenResult VisitElsestat(TemplateParser.ElsestatContext elseStat) =>
        VisitTemplate(elseStat.template(), isBranch: true);

    private ConditionalResult VisitConditional(TemplateParser.ConditionalContext cond) {
        if (cond.memberExpr() != null) {
            var condExpr = VisitMemberExpr(cond.memberExpr(), isCondition: true).Expr;
            return new ConditionalResult(ExpressionCheckTrue(condExpr));
        }
        if (cond.BANG() != null) {
            var operandExpr = VisitConditional(cond.op).Expr;
            var invertedExpr = Expression.Not(operandExpr);
            return new ConditionalResult(ExpressionCheckTrue(invertedExpr));
        }
        var lhsExpr = ExpressionCheckTrue(VisitConditional(cond.lhs).Expr);
        var rhsExpr = ExpressionCheckTrue(VisitConditional(cond.rhs).Expr);
        var res = cond.AND() != null ?
            Expression.AndAlso(lhsExpr, rhsExpr) :
            Expression.OrElse(lhsExpr, rhsExpr);
        return new ConditionalResult(res);
    }

    private OptionResult? VisitOption(TemplateParser.OptionContext optCtx) {
        var optName = optCtx.ID().GetText();
        var optLookup = _supportedOptions.TryGetValue(optName, out var opt);
        if (!optLookup) {
            _errorListener.CompileTimeError(TemplateErrorType.NoSuchOption,
                optCtx.Start.TokenSource.SourceName, optCtx.ID().Symbol, null, optName);
            return null;
        }
        var oldIndirect = _isIndirect;
        try {
            // render options the same way as attributes for indirect references, i.e. no indentation
            _isIndirect = true;
            Expression optValue;
            if (optCtx.mapExpr() != null) {
                optValue = VisitMapExpr(optCtx.mapExpr()).Expr;
            } else {
                var defaultOptVal = opt.GetRenderOptionDefault();
                if (defaultOptVal != null) {
                    optValue =Expression.Constant(defaultOptVal);
                } else {
                    _errorListener.CompileTimeError(TemplateErrorType.NoDefaultOptionValue,
                        optCtx.Start.TokenSource.SourceName, optCtx.ID().Symbol, null, optName);
                    optValue = nullStrExpr;
                }
            }
            return new OptionResult(opt, optValue);
        } finally {
            _isIndirect = oldIndirect;
        }
    }

    private ExpressionResult VisitMapExpr(TemplateParser.MapExprContext mapExpr) {
        var memberExpr = VisitMemberExpr(mapExpr.memberExpr());
        if (mapExpr.COLON() == null) {
            return memberExpr;
        }
        var mapRef = VisitMapTemplateRef(mapExpr.mapTemplateRef());
        var templateRefs = Expression.NewArrayInit(typeof(CompiledTemplateInfo), mapRef.TemplateExpr);
        var mappedArgs = Expression.NewArrayInit(typeof(object), memberExpr.Expr);
        var extraArgs = Expression.NewArrayInit(typeof(TemplateArguments), ConstructTemplateArgs(mapRef.Args));
        return new ExpressionResult(Expression.Call(
            contextParam, applyTemplateMethodInfo, mappedArgs, templateRefs, extraArgs, BoolExpression(!_isIndirect)));
    }

    private ExpressionResult VisitExpr(TemplateParser.ExprContext expr) {
        var memberExprs = expr.memberExpr().Select(e => VisitMemberExpr(e)).ToList();
        Debug.Assert(memberExprs.Count != 0);
        if (expr.COLON().Length == 0) {
            if (memberExprs.Count == 1) {
                return memberExprs.Single();
            }
            Debug.Assert(_hasSyntaxErrors);
            var priorTok = expr.memberExpr().Last().Stop;
            _errorListener.CompileTimeError(TemplateErrorType.ZipGroupRequiresTemplate,
                priorTok.TokenSource.SourceName, priorTok, null, memberExprs.Count);
            return memberExprs.Last();
        }
        var templateRefGroups = expr.mapTemplateRefList().Select(VisitMapTemplateRefList).ToArray();
        var argArray = Expression.NewArrayInit(typeof(object), memberExprs.Select(a => a.Expr));
        var res = new ExpressionResult(nullStrArrayExpr);
        foreach (var refGroup in templateRefGroups) {
            var templateRefs = Expression.NewArrayInit(typeof(CompiledTemplateInfo), refGroup.Refs.Select(r => r.TemplateExpr));
            var extraArgs = Expression.NewArrayInit(
                typeof(TemplateArguments), refGroup.Refs.Select(r => ConstructTemplateArgs(r.Args)));
            var applied = Expression.Call(
                contextParam, applyTemplateMethodInfo, argArray, templateRefs, extraArgs, BoolExpression(!_isIndirect));
            // the last map of a chain can also be written where it is
            res = new TemplateMapResult(applied, argArray, templateRefs, extraArgs);
            argArray = Expression.NewArrayInit(typeof(object), applied);
        }
        return res;
    }

    private MapTemplateRefListResult VisitMapTemplateRefList(TemplateParser.MapTemplateRefListContext templateRefList) =>
        new (templateRefList.mapTemplateRef().Select(VisitMapTemplateRef).ToArray());

    private MapTemplateRefResult VisitMapTemplateRef(TemplateParser.MapTemplateRefContext templateRef) {
        if (templateRef.invoke() != null) {
            var invoke = VisitInvoke(templateRef.invoke());
            AddReference(TemplateReferenceKind.Template, invoke.Name, templateRef.invoke().ID().Symbol);
            return new MapTemplateRefResult(
                Expression.Call(contextParam, getTemplateMethodInfo, Expression.Constant(invoke.Name)),
                invoke.Args);
        }
        if (templateRef.subtemplate() != null) {
            return new MapTemplateRefResult(VisitSubtemplate(templateRef.subtemplate()).Expr, EmptyArgs);
        }
        Debug.Assert(templateRef.expr() != null);
        var oldIndirect = _isIndirect;
        try {
            // indirect template reference inside parentheses
            _isIndirect = true;
            var templateNameExpr = VisitExpr(templateRef.expr()).Expr;
            var args = VisitArgs(templateRef.args());
            AddReference(TemplateReferenceKind.IndirectTemplate, null, templateRef.Start);
            return new MapTemplateRefResult(Expression.Call(contextParam, getTemplateMethodInfo, templateNameExpr), args);
        } finally {
            _isIndirect = oldIndirect;
        }
    }

    private ExpressionResult VisitMemberExpr(TemplateParser.MemberExprContext memberExpr, bool isCondition = false) {
        // with members after it, the primary is an object whose property is read, so it is boxed
        var primaryResult = VisitPrimary(memberExpr.primary(), isCondition && memberExpr.memberRef().Length == 0);
        if (memberExpr.memberRef().Length == 0) {
            // the primary keeps what it is, such as a template call that can be written where it is
            return primaryResult;
        }
        var baseExpr = primaryResult.Expr;
        foreach (var memberRef in memberExpr.memberRef()) {
            baseExpr = Expression.Call(contextParam, getObjectPropertyMethodInfo, baseExpr, VisitMemberRef(memberRef));
        }
        return new ExpressionResult(baseExpr);
    }

    // The name of the referenced member: a constant for a direct reference, or the expression of an indirect one
    private Expression VisitMemberRef(TemplateParser.MemberRefContext memberRef) {
        if (memberRef.ID() != null) {
            return Expression.Constant(memberRef.ID().GetText());
        }
        Debug.Assert(memberRef.expr() != null);
        var oldIndirect = _isIndirect;
        try {
            // indirect member reference
            _isIndirect = true;
            return VisitExpr(memberRef.expr()).Expr;
        } finally {
            _isIndirect = oldIndirect;
        }
    }

    // Boolean values stay unboxed only when they are the condition itself
    private ExpressionResult VisitPrimary(TemplateParser.PrimaryContext primary, bool isCondition = false) {
        if (primary.TRUE() != null) {
            return new ExpressionResult(isCondition ? trueExpression : boxedTrueExpression);
        }
        if (primary.FALSE() != null) {
            return new ExpressionResult(isCondition ? falseExpression : boxedFalseExpression);
        }
        if (primary.STRING() != null) {
            var textInQuotes = primary.STRING().GetText();
            Debug.Assert(textInQuotes.Length >= 2);
            return new ExpressionResult(Expression.Constant(textInQuotes.Unquote()));
        }
        if (primary.includeRegion != null) {
            var regionName = primary.includeRegion.Text;
            var mangledName = TemplateGroup.MangledRegionName(_templateName, regionName);
            _subTemplates.Add(CompiledTemplate.MakeEmpty(mangledName));
            return primary.SUPER() != null ?
                SuperTemplateCallByName(regionName, EmptyArgs, isRegion: true) :
                TemplateCallByName(Expression.Constant(mangledName), EmptyArgs);
        }
        if (primary.invoke() != null) {
            var invoke = VisitInvoke(primary.invoke());
            var nameToken = primary.invoke().ID().Symbol;
            if (primary.invokeSuper != null) {
                AddReference(TemplateReferenceKind.SuperTemplate, invoke.Name, nameToken);
                return SuperTemplateCallByName(invoke.Name, invoke.Args, isRegion: false);
            }
            if (!Builtins.TryGetValue(invoke.Name, out var builtin)) {
                AddReference(TemplateReferenceKind.Template, invoke.Name, nameToken);
                return TemplateCallByName(Expression.Constant(invoke.Name), invoke.Args);
            }
            if (invoke.Args is not ArgListResult argList || argList.Exprs.Length != 1) {
                _errorListener.CompileTimeError(TemplateErrorType.FunctionArgumentCountMismatch,
                    nameToken.TokenSource.SourceName, nameToken, null, invoke.Name);
                return new ExpressionResult(nullObjExpr);
            }
            var arg = argList.Exprs[0];
            if (builtin.RequiresString) {
                arg = Expression.Call(contextParam, checkIsStringMethodInfo, arg, Expression.Constant(invoke.Name));
            }
            return new ExpressionResult(Expression.Call(builtin.Method, arg));
        }
        if (primary.ID() != null) {
            var attrName = primary.ID().GetText();
            var res = attrName switch  {
                _ when _symbolTable.TryGetSymbol(attrName, out var varIndex) => ExpressionGetFrameAttribute(varIndex),
                SubtemplateArgI0 => iterationCountExpr,
                SubtemplateArgI => iterationCountPlusOneExpr,
                _ => ExpressionGetFreeAttribute(primary.ID().Symbol)
            };
            return new AttributeRefResult(res);
        }
        if (primary.conditional() != null) {
            var condExpr = VisitConditional(primary.conditional()).Expr;
            return new ConditionalResult(isCondition ? condExpr : Expression.Convert(condExpr, typeof(object)));
        }
        if (primary.subtemplate() != null) {
            return VisitSubtemplate(primary.subtemplate());
        }
        if (primary.expr() != null) {
            // indirect reference; force no-indentation
            Expression indirect;
            var oldIndirect = _isIndirect;
            try {
                _isIndirect = true;
                indirect = ExpressionToString(VisitExpr(primary.expr()).Expr);
            } finally {
                _isIndirect = oldIndirect;
            }
            if (primary.indirect == null) {
                return new ExpressionResult(indirect);
            }
            AddReference(TemplateReferenceKind.IndirectTemplate, null, primary.Start);
            return TemplateCallByName(indirect, VisitArgs(primary.args()));
        }
        Debug.Assert(primary.list() != null);
        return VisitList(primary.list());
    }

    // A name that is not a parameter is looked up at run time among the callers' attributes and the dictionaries
    private MethodCallExpression ExpressionGetFreeAttribute(IToken name) {
        AddReference(TemplateReferenceKind.DictionaryOrAttribute, name.Text, name);
        return ExpressionGetAttribute(name.Text);
    }

    private InvokeResult VisitInvoke(TemplateParser.InvokeContext invoke) =>
        new (invoke.ID().GetText(), VisitArgs(invoke.args()));

    private ArgsResult VisitArgs(TemplateParser.ArgsContext args) {
        if (args.argExprList() != null) {
            return VisitArgExprList(args.argExprList());
        }
        if (args.namedArgList() != null) {
            return new NamedArgsResult(VisitNamedArgList(args.namedArgList()).NamedArgs, HasPassThrough: args.ELLIPSIS() != null);
        }
        if (args.ELLIPSIS() != null) {
            return PassThroughArgsRes;
        }
        return EmptyArgs;
    }

    private ArgListResult VisitArgExprList(TemplateParser.ArgExprListContext argList) =>
        new (argList.mapExpr().Select(e => VisitMapExpr(e).Expr).ToArray());

    private NamedArgListResult VisitNamedArgList(TemplateParser.NamedArgListContext argList) =>
        new (argList.namedArg().Select(VisitNamedArg).ToArray());

    private NamedArgResult VisitNamedArg(TemplateParser.NamedArgContext namedArg) =>
        new (namedArg.ID().GetText(), VisitMapExpr(namedArg.mapExpr()).Expr);

    private ExpressionResult VisitListEntry(TemplateParser.ListEntryContext listEntry) =>
        listEntry.mapExpr() != null ? VisitMapExpr(listEntry.mapExpr()) : new ExpressionResult(nullStrExpr);

    private ListExpressionResult VisitList(TemplateParser.ListContext listCtx) {
        // the grammar gives a list at least one entry, which is empty in []
        var entries = listCtx.listEntry();
        if (entries.Length == 1 && entries[0].GetText().Length == 0) {
            return new ListExpressionResult(emptyObjArrayExpr);
        }
        var exprs = entries.Select(e => VisitListEntry(e).Expr).ToArray();
        var retVar = Expression.Variable(typeof(List<object>), "ret");
        var blockExprs = new List<Expression> {
            retVar,
            Expression.Assign(retVar, Expression.New(objListConstructorInfo))
        };
        blockExprs.AddRange(exprs.Select(e => Expression.Call(addToListMethodInfo, retVar, e)));
        blockExprs.Add(retVar);
        return new ListExpressionResult(Expression.Block([retVar], blockExprs));
    }

    private class ParseErrorListener : BaseErrorListener {
        private readonly ITemplateErrorListener _listener;
        private readonly TemplateCompiler _compilerVisitor;
        public ParseErrorListener(ITemplateErrorListener listener, TemplateCompiler compilerVisitor) {
            _listener = listener;
            _compilerVisitor = compilerVisitor;
        }
        public override void SyntaxError(TextWriter output, IRecognizer recognizer, IToken offendingSymbol, int line, int charPositionInLine,
            string msg, RecognitionException? e) {
            _listener.CompileTimeError(TemplateErrorType.SyntaxError, offendingSymbol.TokenSource.SourceName, offendingSymbol, e, msg);
            _compilerVisitor._hasSyntaxErrors = true;
        }
    }

    private sealed class SymbolTable (SymbolTable? parent = null) {

        public SymbolTable? Parent { get; } = parent;

        public void AddSymbol(string name, bool isImplicit = false) {
            var nextIndex = _entries.Count;
            _entries.Add(name, new FormalParameter(name, nextIndex, isImplicit));
        }

        public bool AddSymbolForFormalParameter(FormalParameter parameter) {
            Debug.Assert(parameter.Index == _entries.Count);
            return _entries.TryAdd(parameter.Name, parameter);
        }

        public bool TryGetSymbol(string name, out int index) {
            if (_entries.TryGetValue(name, out var formalParameter)) {
                index = formalParameter.Index;
                return true;
            }
            index = -1;
            return false;
        }

        public FormalParameter[] ToFormalParameters() => _entries.Select(e => e.Value).ToArray();

        private readonly Dictionary<string,FormalParameter> _entries = new ();

    }

    private abstract record CodeGenResult;
    private record TemplateGenResult(BlockExpression Block) : CodeGenResult;
    private record ElementResult(Expression[] Exprs) : CodeGenResult;
    private record SingleElementResult(Expression Expr) : CodeGenResult;
    private record IfStatResult(GuardedTemplateResult[] Ifs, TemplateGenResult? Else, string? Indent) : CodeGenResult;
    private record GuardedTemplateResult(ConditionalResult Conditional, TemplateGenResult Template) : CodeGenResult;
    private record RegionResult(string Name, string? Indent) : CodeGenResult;
    private record SubtemplateResult(Expression Expr) : ExpressionResult(Expr);
    private record OptionResult(RenderOption Option, Expression Expr) : CodeGenResult;
    private record ExpressionResult(Expression Expr) : CodeGenResult;
    private record ConditionalResult(Expression Expr) : ExpressionResult(Expr);
    private record ListExpressionResult(Expression Expr) : ExpressionResult(Expr);
    private record AttributeRefResult(Expression Expr) : ExpressionResult(Expr);
    private record InvokeResult(string Name, ArgsResult Args) : CodeGenResult;
    private abstract record ArgsResult : CodeGenResult {
        // the argument expressions, their names (null for positional arguments),
        // and whether the remaining arguments are passed through
        public abstract (Expression[] Args, string[]? Names, bool HasPassThrough) Arguments { get; }
    }
    private record EmptyArgsResult : ArgsResult {
        public override (Expression[] Args, string[]? Names, bool HasPassThrough) Arguments => ([], null, false);
    }
    private record PassThroughArgsResult : ArgsResult {
        public override (Expression[] Args, string[]? Names, bool HasPassThrough) Arguments => ([], [], true);
    }
    private record ArgListResult(Expression[] Exprs) : ArgsResult {
        public override (Expression[] Args, string[]? Names, bool HasPassThrough) Arguments => (Exprs, null, false);
    }
    private record NamedArgsResult(NamedArgResult[] NamedArgs, bool HasPassThrough) : ArgsResult {
        public override (Expression[] Args, string[]? Names, bool HasPassThrough) Arguments => (
            NamedArgs.Select(a => a.Expr).ToArray(),
            NamedArgs.Select(a => a.Name).ToArray(),
            HasPassThrough);
    }
    private record NamedArgListResult(NamedArgResult[] NamedArgs) : CodeGenResult;
    private record NamedArgResult(string Name, Expression Expr) : CodeGenResult;
    private record TemplateCallResult(Expression Expr, Expression Template, Expression Args, Expression PreserveIndentation) : ExpressionResult(Expr);
    private record TemplateMapResult(Expression Expr, Expression Inputs, Expression Templates, Expression ExtraArgs) : ExpressionResult(Expr);
    private record MapTemplateRefResult(Expression TemplateExpr, ArgsResult Args) : ExpressionResult(TemplateExpr);
    private record MapTemplateRefListResult(MapTemplateRefResult[] Refs) : CodeGenResult;

    private static readonly EmptyArgsResult EmptyArgs = new ();
    private static readonly PassThroughArgsResult PassThroughArgsRes = new ();
 }
