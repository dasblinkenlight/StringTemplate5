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

// Text writer, Runtime context, iteration number -> number of chars written
using CompiledTemplateDelegate = Func<TextWriter,TemplateRuntimeContext,int,int>;

internal class TemplateCompiler {

    private readonly ITemplateErrorListener _errorListener;
    private readonly string _templateName;
    private bool _isAfterIndent;
    private bool _isIndirect;
    private SymbolTable _symbolTable = new();
    private const string SubtemplatePrefix = "_sub";
    private const string SubtemplateArgI = "i";
    private const string SubtemplateArgI0 = "i0";
    private const string ImplicitParameterName = "it";
    private readonly List<CompiledTemplate> _subTemplates = [];

    public static CompiledTemplate CompileAnonymous(
        string template,
        string sourceName,
        ITemplateErrorListener errorListener,
        char? delimiterStartChar = null,
        char? delimiterStopChar = null,
        bool ignoreNewline = false
    ) => Compile(template, "<anonymous>", sourceName, errorListener, delimiterStartChar, delimiterStopChar, ignoreNewline, []);

    public static CompiledTemplate Compile(
        string template,
        string name,
        string sourceName,
        ITemplateErrorListener errorListener,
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
            delimiterStartChar: delimiterStartChar ?? '<',
            delimiterStopChar: delimiterStopChar ?? '>');
        var tokens = new CommonTokenStream(lexer);
        var parser = new TemplateParser(tokens);
        parser.RemoveErrorListeners();
        parser.AddErrorListener(new ParseErrorListener(errorListener));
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
        var expression = visitor.VisitFullTemplate(parser.fullTemplate());
        var impl = Expression.Lambda<CompiledTemplateDelegate>(expression.Block, lambdaParams).Compile();
        var parametersInOrder = visitor._symbolTable.ToFormalParameters();
        return new CompiledTemplate(
            name,
            fullText.RemoveUnnecessarySlashes(),
            parametersInOrder,
            impl,
            visitor._subTemplates);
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

    private static readonly MethodInfo writeMethodInfo = typeof(ITemplateWritingController).
        GetMethod(nameof(ITemplateWritingController.Write), [typeof(TextWriter), typeof(string), typeof(string)])!;
    private static readonly MethodInfo pushIndentMethodInfo = typeof(ITemplateWritingController).
        GetMethod(nameof(ITemplateWritingController.PushIndentation), [typeof(string)])!;
    private static readonly MethodInfo popIndentMethodInfo = typeof(ITemplateWritingController).
        GetMethod(nameof(ITemplateWritingController.PopIndentation))!;

    private static readonly MethodInfo checkTrueMethodInfo = typeof(Builtin).
        GetMethod(nameof(Builtin.CheckTrue), BindingFlags.NonPublic | BindingFlags.Static)!;
    private static readonly MethodInfo builtinFirstMethodInfo = typeof(Builtin).
        GetMethod(nameof(Builtin.First), BindingFlags.NonPublic | BindingFlags.Static)!;
    private static readonly MethodInfo builtinLastMethodInfo = typeof(Builtin).
        GetMethod(nameof(Builtin.Last), BindingFlags.NonPublic | BindingFlags.Static)!;
    private static readonly MethodInfo builtinRestMethodInfo = typeof(Builtin).
        GetMethod(nameof(Builtin.Rest), BindingFlags.NonPublic | BindingFlags.Static)!;
    private static readonly MethodInfo builtinTruncMethodInfo = typeof(Builtin).
        GetMethod(nameof(Builtin.Trunc), BindingFlags.NonPublic | BindingFlags.Static)!;
    private static readonly MethodInfo builtinStripMethodInfo = typeof(Builtin).
        GetMethod(nameof(Builtin.Strip), BindingFlags.NonPublic | BindingFlags.Static)!;
    private static readonly MethodInfo builtinTrimMethodInfo = typeof(Builtin).
        GetMethod(nameof(Builtin.Trim), BindingFlags.NonPublic | BindingFlags.Static)!;
    private static readonly MethodInfo builtinLengthMethodInfo = typeof(Builtin).
        GetMethod(nameof(Builtin.Length), BindingFlags.NonPublic | BindingFlags.Static)!;
    private static readonly MethodInfo builtinStrlenMethodInfo = typeof(Builtin).
        GetMethod(nameof(Builtin.Strlen), BindingFlags.NonPublic | BindingFlags.Static)!;
    private static readonly MethodInfo builtinReverseMethodInfo = typeof(Builtin).
        GetMethod(nameof(Builtin.Reverse), BindingFlags.NonPublic | BindingFlags.Static)!;

    private static readonly ConstructorInfo templateArgumentsConstructorInfo = typeof(TemplateArguments).
        GetConstructor([typeof(object[]), typeof(string[]), typeof(bool)])!;

    private static readonly MethodInfo toStringMethodInfo =
        typeof(TemplateRuntimeContext).GetMethod(nameof(TemplateRuntimeContext.ToString),
            BindingFlags.NonPublic | BindingFlags.Instance)!;
    private static readonly MethodInfo getAttrMethodInfo =
        typeof(TemplateRuntimeContext).GetMethod(nameof(TemplateRuntimeContext.GetAttribute),
            BindingFlags.NonPublic | BindingFlags.Instance)!;
    private static readonly MethodInfo getFrameAttrMethodInfo =
        typeof(TemplateRuntimeContext).GetMethod(nameof(TemplateRuntimeContext.GetFrameAttribute),
            BindingFlags.NonPublic | BindingFlags.Instance)!;
    private static readonly MethodInfo writeObjectMethodInfo =
        typeof(TemplateRuntimeContext).GetMethod(nameof(TemplateRuntimeContext.WriteObjectWithOptions),
            BindingFlags.NonPublic | BindingFlags.Instance)!;
    private static readonly MethodInfo getObjectPropertyMethodInfo =
        typeof(TemplateRuntimeContext).GetMethod(nameof(TemplateRuntimeContext.GetObjectProperty),
            BindingFlags.NonPublic | BindingFlags.Instance)!;
    private static readonly MethodInfo applyTemplateMethodInfo =
        typeof(TemplateRuntimeContext).GetMethod(nameof(TemplateRuntimeContext.ApplyTemplate),
            BindingFlags.NonPublic | BindingFlags.Instance)!;
    private static readonly MethodInfo getTemplateMethodInfo =
        typeof(TemplateRuntimeContext).GetMethod(nameof(TemplateRuntimeContext.GetTemplate),
            BindingFlags.NonPublic | BindingFlags.Instance)!;
    private static readonly MethodInfo getImportedTemplateMethodInfo =
        typeof(TemplateRuntimeContext).GetMethod(nameof(TemplateRuntimeContext.GetImportedTemplate),
            BindingFlags.NonPublic | BindingFlags.Instance)!;
    private static readonly MethodInfo runTemplateMethodInfo =
        typeof(TemplateRuntimeContext).GetMethod(nameof(TemplateRuntimeContext.RunTemplate),
            BindingFlags.NonPublic | BindingFlags.Instance)!;
    private static readonly MethodInfo checkIsStringMethodInfo =
        typeof(TemplateRuntimeContext).GetMethod(nameof(TemplateRuntimeContext.CheckIsString),
            BindingFlags.NonPublic | BindingFlags.Instance)!;
    private static readonly MethodInfo addToListMethodInfo =
        typeof(Builtin).GetMethod(nameof(Builtin.AddToList),
            BindingFlags.NonPublic | BindingFlags.Static)!;
    private static readonly ConstructorInfo objListConstructorInfo =
        typeof(List<object>).GetConstructor(Type.EmptyTypes)!;

    private static readonly ConstantExpression trueExpression = Expression.Constant(true);
    private static readonly ConstantExpression falseExpression = Expression.Constant(false);
    private static readonly ParameterExpression writerParam = Expression.Parameter(typeof(TextWriter), "writer");
    private static readonly ParameterExpression contextParam = Expression.Parameter(typeof(TemplateRuntimeContext), "context");
    private static readonly ParameterExpression iterationCountParam = Expression.Parameter(typeof(int), "iterationCount");
    private static readonly Expression iterationCountExpr = Expression.Convert(iterationCountParam, typeof(object));
    private static readonly Expression iterationCountPlusOneExpr = Expression.Convert(
        Expression.Add(iterationCountParam, Expression.Constant(1)), typeof(object));
    private static readonly ParameterExpression[] lambdaParams = [writerParam, contextParam, iterationCountParam];
    private static readonly ConstantExpression nullStrExpr = Expression.Constant(null, typeof(string));
    private static readonly ConstantExpression nullStrArrayExpr = Expression.Constant(null, typeof(string[]));
    private static readonly ConstantExpression emptyObjArrayExpr = Expression.Constant(Array.Empty<object>());
    private static readonly ConstantExpression zeroExpr = Expression.Constant(0);
    private static readonly ParameterExpression totalCharsVar = Expression.Variable(typeof(int), "totalChars");
    private static readonly ParameterExpression charsCurrentLineVar = Expression.Variable(typeof(int), "charsCurrentLine");
    private static readonly ParameterExpression tmpVar = Expression.Variable(typeof(int), "tmp");
    private static readonly ParameterExpression[] blockLocals = [totalCharsVar, charsCurrentLineVar, tmpVar];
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
        { "separator", RenderOption.Separator },
        { "wrap", RenderOption.Wrap }
    };

    private static readonly BlockExpression writeNewlineExpr = Expression.Block(
        Expression.Call(controllerExpr, writeMethodInfo, writerParam, newLineExpr, nullStrExpr),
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

    private static MethodCallExpression ExpressionWriteString(string text) => Expression.Call(
        controllerExpr,
        writeMethodInfo,
        writerParam,
        Expression.Constant(text),
        nullStrExpr);

    private static BlockExpression ExpressionIndent(string text) => Expression.Block(
        Expression.Call(
        controllerExpr,
        pushIndentMethodInfo,
        Expression.Constant(text)), zeroExpr);

    private static NewExpression ConstructTemplateArgs(ArgsResult argsRes) {
        (Expression[] args, string[]? argNames, var hasPassThrough) = argsRes switch {
            EmptyArgsResult _ => ([], null, false),
            PassThroughArgsResult _ => ([], [], true),
            ArgListResult argList => (argList.Exprs, null, false),
            NamedArgsResult namedArgs => (
                namedArgs.NamedArgs.Select(a => a.Expr).ToArray(),
                namedArgs.NamedArgs.Select(a => a.Name).ToArray(), namedArgs.HasPassThrough),
            _ => throw new InvalidOperationException()
        };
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
        Expression.Call(contextParam, writeObjectMethodInfo, writerParam, objExpr, options);

    private MethodCallExpression RunTemplateByNameExpression(Expression nameExpr, ArgsResult argsResult) =>
        Expression.Call(
            contextParam,
            runTemplateMethodInfo,
            Expression.Call(contextParam, getTemplateMethodInfo, nameExpr),
            ConstructTemplateArgs(argsResult),
            BoolExpression(!_isIndirect), // preserveIndentation
            falseExpression, // allowMissingVars
            iterationCountParam);

    private MethodCallExpression RunTemplateSuperByNameExpression(string name, ArgsResult argsResult, bool isRegion) {
        var effectiveName = isRegion ? TemplateGroup.MangledRegionName(_templateName, name) : name;
        return Expression.Call(
            contextParam,
            runTemplateMethodInfo,
            Expression.Call(
                contextParam,
                getImportedTemplateMethodInfo,
                Expression.Constant(effectiveName)),
            ConstructTemplateArgs(argsResult),
            falseExpression, // preserveIndentation
            falseExpression, // allowMissingVars
            iterationCountParam);
    }

    private TemplateGenResult VisitFullTemplate(TemplateParser.FullTemplateContext templateAndEof) =>
        VisitTemplate(templateAndEof.template());

    private TemplateGenResult VisitTemplate(TemplateParser.TemplateContext template) {
        var blockExpressions = new List<Expression> {
            Expression.Assign(totalCharsVar, zeroExpr)
        };
        foreach (var elementContext in template.element()) {
            var elementExpressions = VisitElement(elementContext);
            blockExpressions.AddRange(elementExpressions.Exprs.Select(BlockEntry));
        }
        blockExpressions.Add(totalCharsVar);
        return new TemplateGenResult(Expression.Block(blockLocals, blockExpressions));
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
            res.Add(ExpressionWriteObject(
                RunTemplateByNameExpression(Expression.Constant(region.Name), EmptyArgs),
                nullStrArrayExpr));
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
        } else if (element.expr() != null) {
            var expression = VisitExpr(element.expr()).Expr;
            Expression options = nullStrArrayExpr;
            if (element.option() != null && element.option().Length != 0) {
                var initializers = Enum.GetNames(typeof(RenderOption)).Select(Expression (_) => nullStrExpr).ToArray();
                foreach (var optExpr in element.option().Select(VisitOption).OfType<OptionResult>()) {
                    initializers[(int)optExpr.Option] = ExpressionToString(optExpr.Expr);
                }
                options = Expression.NewArrayInit(typeof(string), initializers);
            }
            res = ExpressionWriteObject(expression, options);
        } else {
            throw new InvalidOperationException("VisitSingleElement does not cover all cases");
        }
        return new SingleElementResult(res);
    }

    private RegionResult VisitRegionOptIndent(TemplateParser.RegionOptIndentContext indentedRegion) =>
        VisitRegion(indentedRegion.region(), indentedRegion.INDENT()?.GetText());

    private RegionResult VisitRegion(TemplateParser.RegionContext region, string? indent) {
        var mangledName = TemplateGroup.MangledRegionName(_templateName, region.ID().GetText());
        // preserve outer state
        _symbolTable = new SymbolTable(_symbolTable);
        var expression = VisitTemplate(region.template()).Block;
        var impl = Expression.Lambda<CompiledTemplateDelegate>(expression, lambdaParams).Compile();
        // store new anonymous template for this region
        var regionTemplate = new CompiledTemplate(
            mangledName,
            region.template().GetText(), [], impl);
        // restore outer state
        _symbolTable = _symbolTable.Parent!;
        _subTemplates.Add(regionTemplate);
        return new RegionResult(regionTemplate.Name, region.indentedIfNull == null ? indent : null);
    }

    private SubtemplateResult VisitSubtemplate(TemplateParser.SubtemplateContext subTemplate) {
        // preserve outer state
        _symbolTable = new SymbolTable(_symbolTable);
        var formalArgNames = subTemplate.ID();
        if (formalArgNames?.Length > 0) {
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
            $"{SubtemplatePrefix}{_subTemplates.Count}",
            subTemplate.template().GetText(),
            parameters,
            impl);
        _subTemplates.Add(subtemplate);
        // restore outer state
        _symbolTable = _symbolTable.Parent!;
        return new SubtemplateResult(Expression.Constant(subtemplate));
    }

    private IfStatResult VisitIfstatOptIndent(TemplateParser.IfstatOptIndentContext indentedIfStat) =>
        VisitIfstat(indentedIfStat.ifstat(), indentedIfStat.INDENT()?.GetText());

    private IfStatResult VisitIfstat(TemplateParser.IfstatContext ifStat, string? indent) {
        var guarded = new List<GuardedTemplateResult> {
            new (VisitConditional(ifStat.conditional()), VisitTemplate(ifStat.template()))
        };
        if (ifStat.elseifstat() != null) {
            guarded.AddRange(ifStat.elseifstat().Select(VisitElseifstat));
        }
        var elseStat = ifStat.elsestat() != null ? VisitElsestat(ifStat.elsestat()) : null;
        return new IfStatResult(guarded.ToArray(), elseStat, ifStat.indentedIfNull == null ? indent : null);
    }

    private GuardedTemplateResult VisitElseifstat(TemplateParser.ElseifstatContext elseIf) =>
        new (VisitConditional(elseIf.conditional()), VisitTemplate(elseIf.template()));

    private TemplateGenResult VisitElsestat(TemplateParser.ElsestatContext elseStat) =>
        VisitTemplate(elseStat.template());

    private ConditionalResult VisitConditional(TemplateParser.ConditionalContext cond) {
        if (cond.memberExpr() != null) {
            var condExpr = VisitMemberExpr(cond.memberExpr()).Expr;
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

    private CodeGenResult VisitOption(TemplateParser.OptionContext optCtx) {
        var optName = optCtx.ID().GetText();
        var optLookup = _supportedOptions.TryGetValue(optName, out var opt);
        if (!optLookup) {
            _errorListener.CompileTimeError(TemplateErrorType.NoSuchOption,
                optCtx.Start.TokenSource.SourceName, optCtx.ID().Symbol, null, optName);
            return DefaultResult;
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
        var templateRefs = Expression.NewArrayInit(typeof(CompiledTemplate), mapRef.TemplateExpr);
        var mappedArgs = Expression.NewArrayInit(typeof(object), memberExpr.Expr);
        var extraArgs = Expression.NewArrayInit(typeof(TemplateArguments), ConstructTemplateArgs(mapRef.Args));
        return new ExpressionResult(Expression.Call(
            contextParam, applyTemplateMethodInfo, mappedArgs, templateRefs, extraArgs, BoolExpression(!_isIndirect)));
    }

    private ExpressionResult VisitExpr(TemplateParser.ExprContext expr) {
        var memberExprs = expr.memberExpr().Select(VisitMemberExpr).ToList();
        if (expr.COLON().Length == 0) {
            if (memberExprs.Count != 1) {
                throw new InvalidOperationException(
                    $"Member expression visitor must return 1 item; returned: {memberExprs.Count}");
            }
            return memberExprs.Single();
        }
        var templateRefGroups = expr.mapTemplateRefList().Select(VisitMapTemplateRefList).ToArray();
        var argArray = Expression.NewArrayInit(typeof(object), memberExprs.Select(a => a.Expr));
        Expression res = nullStrArrayExpr;
        foreach (var refGroup in templateRefGroups) {
            var templateRefs = Expression.NewArrayInit(typeof(CompiledTemplate), refGroup.Refs.Select(r => r.TemplateExpr));
            var extraArgs = Expression.NewArrayInit(
                typeof(TemplateArguments), refGroup.Refs.Select(r => ConstructTemplateArgs(r.Args)));
            res = Expression.Call(contextParam, applyTemplateMethodInfo, argArray, templateRefs, extraArgs, BoolExpression(!_isIndirect));
            argArray = Expression.NewArrayInit(typeof(object), res);
        }
        return new ExpressionResult(res);
    }

    private MapTemplateRefListResult VisitMapTemplateRefList(TemplateParser.MapTemplateRefListContext templateRefList) =>
        new (templateRefList.mapTemplateRef().Select(VisitMapTemplateRef).ToArray());

    private MapTemplateRefResult VisitMapTemplateRef(TemplateParser.MapTemplateRefContext templateRef) {
        if (templateRef.invoke() != null) {
            var invoke = VisitInvoke(templateRef.invoke());
            return new MapTemplateRefResult(
                Expression.Call(contextParam, getTemplateMethodInfo, Expression.Constant(invoke.Name)),
                invoke.Args);
        }
        if (templateRef.subtemplate() != null) {
            return new MapTemplateRefResult(VisitSubtemplate(templateRef.subtemplate()).Expr, EmptyArgs);
        }
        if (templateRef.expr() != null) {
            var oldIndirect = _isIndirect;
            try {
                // indirect template reference inside parentheses
                _isIndirect = true;
                var templateNameExpr = VisitExpr(templateRef.expr()).Expr;
                var args = VisitArgs(templateRef.args());
                return new MapTemplateRefResult(Expression.Call(contextParam, getTemplateMethodInfo, templateNameExpr), args);
            } finally {
                _isIndirect = oldIndirect;
            }
        }
        throw new InvalidOperationException("MapTemplateRefResult does not cover all cases");
    }

    private ExpressionResult VisitMemberExpr(TemplateParser.MemberExprContext memberExpr) {
        var baseExpr = VisitPrimary(memberExpr.primary()).Expr;
        foreach (var memberRef in memberExpr.memberRef()) {
            var refExpr = VisitMemberRef(memberRef) switch {
                IndirectMemberRefResult indirectMemberRef => indirectMemberRef.MemberExpr,
                DirectMemberRefResult directMemberRef => Expression.Constant(directMemberRef.Name),
                _ => throw new InvalidOperationException()
            };
            baseExpr = Expression.Call(contextParam, getObjectPropertyMethodInfo, baseExpr, refExpr);
        }
        return new ExpressionResult(baseExpr);
    }

    private MemberRefResult VisitMemberRef(TemplateParser.MemberRefContext memberRef) {
        if (memberRef.ID() != null) {
            return new DirectMemberRefResult(memberRef.ID().GetText());
        }
        if (memberRef.expr() != null) {
            var oldIndirect = _isIndirect;
            try {
                // indirect member reference
                _isIndirect = true;
                return new IndirectMemberRefResult(VisitExpr(memberRef.expr()).Expr);
            } finally {
                _isIndirect = oldIndirect;
            }
        }
        throw new InvalidOperationException("MemberRefResult does not cover all cases");
    }

    private ExpressionResult VisitPrimary(TemplateParser.PrimaryContext primary) {
        if (primary.TRUE() != null) {
            return new ExpressionResult(trueExpression);
        }
        if (primary.FALSE() != null) {
            return new ExpressionResult(falseExpression);
        }
        if (primary.STRING() != null) {
            var textInQuotes = primary.STRING().GetText();
            if (textInQuotes.Length < 2) {
                throw new InvalidOperationException(
                    $"Parser ensures that quoted string is at least 2 char long; actual length: {textInQuotes.Length}");
            }
            return new ExpressionResult(Expression.Constant(textInQuotes.Unquote()));
        }
        if (primary.includeRegion != null) {
            var regionName = primary.includeRegion.Text;
            var mangledName = TemplateGroup.MangledRegionName(_templateName, regionName);
            _subTemplates.Add(CompiledTemplate.MakeEmpty(mangledName));
            Expression expr = primary.SUPER() != null ?
                RunTemplateSuperByNameExpression(regionName, EmptyArgs, isRegion: true) :
                RunTemplateByNameExpression(Expression.Constant(mangledName), EmptyArgs);
            return new ExpressionResult(expr);
        }
        if (primary.invoke() != null) {
            var invoke = VisitInvoke(primary.invoke());
            if (primary.invokeSuper != null) {
                return new ExpressionResult(RunTemplateSuperByNameExpression(invoke.Name, invoke.Args, isRegion: false));
            }
            var expr = invoke.Name switch {
                "first" => Expression.Call(builtinFirstMethodInfo, GetSingleArg(invoke.Args)),
                "last" => Expression.Call(builtinLastMethodInfo,   GetSingleArg(invoke.Args)),
                "rest" => Expression.Call(builtinRestMethodInfo,   GetSingleArg(invoke.Args)),
                "trunc" => Expression.Call(builtinTruncMethodInfo, GetSingleArg(invoke.Args)),
                "strip" => Expression.Call(builtinStripMethodInfo, GetSingleArg(invoke.Args)),
                "trim" => Expression.Call(builtinTrimMethodInfo,
                    Expression.Call(
                        contextParam,
                        checkIsStringMethodInfo,
                        GetSingleArg(invoke.Args),
                        Expression.Constant(invoke.Name))),
                "length" => Expression.Call(builtinLengthMethodInfo, GetSingleArg(invoke.Args)),
                "strlen" => Expression.Call(builtinStrlenMethodInfo,
                    Expression.Call(
                        contextParam,
                        checkIsStringMethodInfo,
                        GetSingleArg(invoke.Args),
                        Expression.Constant(invoke.Name))),
                "reverse" => Expression.Call(builtinReverseMethodInfo, GetSingleArg(invoke.Args)),
                _ => RunTemplateByNameExpression(Expression.Constant(invoke.Name), invoke.Args)
            };
            return new ExpressionResult(expr);
        }
        if (primary.ID() != null) {
            var attrName = primary.ID().GetText();
            var res = attrName switch  {
                _ when _symbolTable.TryGetSymbol(attrName, out var varIndex) => ExpressionGetFrameAttribute(varIndex),
                SubtemplateArgI0 => iterationCountExpr,
                SubtemplateArgI => iterationCountPlusOneExpr,
                _ =>  ExpressionGetAttribute(attrName)
            };
            return new AttributeRefResult(res);
        }
        if (primary.conditional() != null) {
            return VisitConditional(primary.conditional());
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
            var res = primary.indirect != null
                ? RunTemplateByNameExpression(indirect, primary.args() != null ? VisitArgs(primary.args()) : EmptyArgs)
                : indirect;
            return new ExpressionResult(res);
        }
        if (primary.list() != null) {
            return VisitList(primary.list());
        }
        throw new InvalidOperationException("Internal error always throws");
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
        if (listCtx.listEntry()?.Length == 0 ||
            (listCtx.listEntry()?.Length == 1 && listCtx.listEntry().Single().GetText().Length == 0 )) {
            return new ListExpressionResult(emptyObjArrayExpr);
        }
        var exprs =  listCtx.listEntry().Select(e => e != null ? VisitListEntry(e).Expr : nullStrExpr).ToArray();
        var retVar = Expression.Variable(typeof(List<object>), "ret");
        var blockExprs = new List<Expression> {
            retVar,
            Expression.Assign(retVar, Expression.New(objListConstructorInfo))
        };
        blockExprs.AddRange(exprs.Select(e => Expression.Call(addToListMethodInfo, retVar, e)));
        blockExprs.Add(retVar);
        return new ListExpressionResult(Expression.Block([retVar], blockExprs));
    }

    private Expression GetSingleArg(ArgsResult args) => args switch {
        ArgListResult argList => argList.Exprs.Length == 1 ? argList.Exprs[0] : throw new InvalidOperationException(),
        _ => throw new InvalidOperationException()
    };

    private static CodeGenResult DefaultResult { get; } = new NullResult();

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
    private record NullResult : CodeGenResult;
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
    private abstract record ArgsResult : CodeGenResult;
    private record EmptyArgsResult : ArgsResult;
    private record PassThroughArgsResult : ArgsResult;
    private record ArgListResult(Expression[] Exprs) : ArgsResult;
    private record NamedArgsResult(NamedArgResult[] NamedArgs, bool HasPassThrough) : ArgsResult;
    private record NamedArgListResult(NamedArgResult[] NamedArgs) : CodeGenResult;
    private record NamedArgResult(string Name, Expression Expr) : CodeGenResult;
    private record MapTemplateRefResult(Expression TemplateExpr, ArgsResult Args) : ExpressionResult(TemplateExpr);
    private record MapTemplateRefListResult(MapTemplateRefResult[] Refs) : CodeGenResult;
    private abstract record MemberRefResult : CodeGenResult;
    private record DirectMemberRefResult(string Name) : MemberRefResult;
    private record IndirectMemberRefResult(Expression MemberExpr) : MemberRefResult;

    private static readonly EmptyArgsResult EmptyArgs = new ();
    private static readonly PassThroughArgsResult PassThroughArgsRes = new ();
 }
