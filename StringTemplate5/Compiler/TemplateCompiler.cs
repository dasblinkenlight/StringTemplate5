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

internal class TemplateCompiler : TemplateParserBaseVisitor<Expression[]> {

    private readonly ITemplateErrorListener _errorListener;

    protected override Expression[] DefaultResult { get; } = [];

    private bool _isAfterIndent;
    private readonly bool _allowNewFrameVariables;
    private Dictionary<string,FormalArgument> _symbolTable = new();
    private const string SubtemplatePrefix = "_sub";
    private const string SubtemplateArgI = "i";
    private const string SubtemplateArgI0 = "i0";
    private const string ImplicitArgumentName = "it";
    private readonly List<CompiledTemplate> _subTemplates = new();

    public static CompiledTemplate CompileAnonymous(
        string template,
        ITemplateErrorListener errorListener,
        char? delimiterStartChar = null,
        char? delimiterStopChar = null
    ) => Compile(template, "<anonymous>", errorListener, delimiterStartChar, delimiterStopChar, []);

    public static CompiledTemplate Compile(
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
        return Compile(parser.fullTemplate(), name, template, errorListener, parameters);
    }

    internal static CompiledTemplate Compile(
        TemplateParser.FullTemplateContext template,
        string name,
        string fullText,
        ITemplateErrorListener errorListener,
        FormalArgument[]? parameters = null
    ) {
        var visitor = new TemplateCompiler(errorListener, parameters);
        var expression = visitor.VisitFullTemplate(template).Single();
        var impl = Expression.Lambda<CompiledTemplateDelegate>(expression, lambdaParams).Compile();
        var parametersInOrder = visitor._symbolTable.Values.OrderBy(a => a.Index).ToArray();
        return new CompiledTemplate(
            name,
            fullText,
            parametersInOrder,
            parameters?.Length ?? 0,
            impl,
            visitor._subTemplates);
    }

    private TemplateCompiler(ITemplateErrorListener errorListener, FormalArgument[]? parameters) {
        _errorListener = errorListener;
        if (parameters == null) {
            _allowNewFrameVariables = true;
            return;
        }
        foreach (var parameter in parameters) {
            var nextIndex = _symbolTable.Count;
            Debug.Assert(nextIndex == parameter.Index);
            _symbolTable.Add(parameter.Name, parameter);
        }
        _allowNewFrameVariables = false;
    }

    private static readonly MethodInfo writeMethodInfo = typeof(ITemplateWritingController).
        GetMethod(nameof(ITemplateWritingController.Write), [typeof(TextWriter), typeof(string), typeof(string)])!;
    private static readonly MethodInfo pushIndentMethodInfo = typeof(ITemplateWritingController).
        GetMethod(nameof(ITemplateWritingController.PushIndentation), [typeof(string)])!;
    private static readonly MethodInfo popIndentMethodInfo = typeof(ITemplateWritingController).
        GetMethod(nameof(ITemplateWritingController.PopIndentation))!;
    private static readonly MethodInfo checkTrueMethodInfo = typeof(TemplateRuntimeContext).
        GetMethod(nameof(TemplateRuntimeContext.CheckTrue), BindingFlags.NonPublic | BindingFlags.Static)!;
    private static readonly MethodInfo builtinFirstMethodInfo = typeof(TemplateRuntimeContext).
        GetMethod(nameof(TemplateRuntimeContext.BuiltinFirst), BindingFlags.NonPublic | BindingFlags.Static)!;
    private static readonly MethodInfo builtinLastMethodInfo = typeof(TemplateRuntimeContext).
        GetMethod(nameof(TemplateRuntimeContext.BuiltinLast), BindingFlags.NonPublic | BindingFlags.Static)!;
    private static readonly MethodInfo builtinRestMethodInfo = typeof(TemplateRuntimeContext).
        GetMethod(nameof(TemplateRuntimeContext.BuiltinRest), BindingFlags.NonPublic | BindingFlags.Static)!;
    private static readonly MethodInfo builtinTruncMethodInfo = typeof(TemplateRuntimeContext).
        GetMethod(nameof(TemplateRuntimeContext.BuiltinTrunc), BindingFlags.NonPublic | BindingFlags.Static)!;
    private static readonly MethodInfo builtinStripMethodInfo = typeof(TemplateRuntimeContext).
        GetMethod(nameof(TemplateRuntimeContext.BuiltinStrip), BindingFlags.NonPublic | BindingFlags.Static)!;
    private static readonly MethodInfo builtinTrimMethodInfo = typeof(TemplateRuntimeContext).
        GetMethod(nameof(TemplateRuntimeContext.BuiltinTrim), BindingFlags.NonPublic | BindingFlags.Static)!;
    private static readonly MethodInfo builtinLengthMethodInfo = typeof(TemplateRuntimeContext).
        GetMethod(nameof(TemplateRuntimeContext.BuiltinLength), BindingFlags.NonPublic | BindingFlags.Static)!;
    private static readonly MethodInfo builtinStrlenMethodInfo = typeof(TemplateRuntimeContext).
        GetMethod(nameof(TemplateRuntimeContext.BuiltinStrlen), BindingFlags.NonPublic | BindingFlags.Static)!;
    private static readonly MethodInfo builtinReverseMethodInfo = typeof(TemplateRuntimeContext).
        GetMethod(nameof(TemplateRuntimeContext.BuiltinReverse), BindingFlags.NonPublic | BindingFlags.Static)!;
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
        typeof(TemplateRuntimeContext).GetMethod(nameof(TemplateRuntimeContext.WriteObjectCtx),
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
    private static readonly MethodInfo runTemplateByNameMethodInfo =
        typeof(TemplateRuntimeContext).GetMethod(nameof(TemplateRuntimeContext.RunTemplateByName),
            BindingFlags.NonPublic | BindingFlags.Instance)!;
    private static readonly MethodInfo runTemplateMethodInfo =
        typeof(TemplateRuntimeContext).GetMethod(nameof(TemplateRuntimeContext.RunTemplate),
            BindingFlags.NonPublic | BindingFlags.Instance)!;
    private static readonly MethodInfo addToListMethodInfo =
        typeof(TemplateRuntimeContext).GetMethod(nameof(TemplateRuntimeContext.AddToList),
            BindingFlags.NonPublic | BindingFlags.Static)!;
    private static readonly ConstructorInfo objListConstructorInfo =
        typeof(List<object>).GetConstructor(Type.EmptyTypes)!;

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

    private static readonly Dictionary<string,MethodInfo> _builtInFunctions = new() {
        {"first", builtinFirstMethodInfo },
        {"last", builtinLastMethodInfo },
        {"rest", builtinRestMethodInfo },
        {"trunc", builtinTruncMethodInfo},
        {"strip", builtinStripMethodInfo},
        {"trim", builtinTrimMethodInfo},
        {"length", builtinLengthMethodInfo},
        {"strlen", builtinStrlenMethodInfo},
        {"reverse", builtinReverseMethodInfo},
    };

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

    private static Expression ExpressionWriteString(string text) => Expression.Call(
        controllerExpr,
        writeMethodInfo,
        writerParam,
        Expression.Constant(text),
        nullStrExpr);

    private static Expression ExpressionIndent(string text) => Expression.Block(
        Expression.Call(
        controllerExpr,
        pushIndentMethodInfo,
        Expression.Constant(text)), zeroExpr);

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

    private Expression ExpressionGetFrameAttribute(int index) =>
        Expression.Call(contextParam, getFrameAttrMethodInfo, Expression.Constant(index));

    private Expression ExpressionGetAttribute(string attributeName) =>
        Expression.Call(contextParam, getAttrMethodInfo, Expression.Constant(attributeName));

    private Expression ExpressionGetAttributeIndirect(Expression attributeIndirect) =>
        Expression.Call(contextParam, getAttrMethodInfo, attributeIndirect);

    private Expression ExpressionToString(Expression arg) => Expression.Call(contextParam, toStringMethodInfo, arg);

    private static Expression ExpressionCheckTrue(Expression expression) =>
        expression.Type == typeof(bool) ? expression : Expression.Call(null, checkTrueMethodInfo, expression);

    private static Expression ExpressionWriteObject(Expression objExpr, Expression options) =>
        Expression.Call(contextParam, writeObjectMethodInfo, writerParam, objExpr, options);

    public override Expression[] VisitFullTemplate(TemplateParser.FullTemplateContext templateAndEof) {
        return VisitTemplate(templateAndEof.template());
    }

    public override Expression[] VisitTemplate(TemplateParser.TemplateContext template) {
        var blockExpressions = new List<Expression> {
            Expression.Assign(totalCharsVar, zeroExpr)
        };
        var elements = template.element();
        foreach (var elementContext in template.element()) {
            var elementExpressions = VisitElement(elementContext);
            blockExpressions.AddRange(elementExpressions.Select(BlockEntry));
        }
        blockExpressions.Add(totalCharsVar);
        return [Expression.Block(blockLocals, blockExpressions)];
    }

    public override Expression[] VisitElement(TemplateParser.ElementContext element) {
        var res = new List<Expression>();
        var indent = element.elemIndent?.Text;
        if (indent != null) {
            res.Add(ExpressionIndent(indent));
        }
        var oldIsAfterIndent = _isAfterIndent;
        _isAfterIndent = true;
        res.AddRange(base.VisitElement(element));
        _isAfterIndent = oldIsAfterIndent;
        if (indent != null) {
            res.Add(popIndentationExpr);
        }
        return res.ToArray();
    }

    public override Expression[] VisitSingleElement(TemplateParser.SingleElementContext element) {
        var res = new List<Expression>();
        if (element.TEXT() != null) {
            res.Add(ExpressionWriteString(element.TEXT().GetText()));
        } else if (element.NEWLINE() != null) {
            res.Add(ExpressionWriteNewline());
        } else if (element.expr() != null) {
            var expression = VisitExpr(element.expr()).Single();
            Expression options = nullStrArrayExpr;
            if (element.option() != null && element.option().Length != 0) {
                var initializers = Enum.GetNames(typeof(RenderOption)).Select(Expression (_) => nullStrExpr).ToArray();
                var optionExps = element.option().Select(VisitOption).ToArray();
                foreach (var optExpr in optionExps.Where(o => o.Length != 0)) {
                    if (optExpr.Length != 2) {
                        _errorListener.InternalError(
                            TemplateErrorType.InternalError, null,
                            $"Option visitor must return two expressions; got {optExpr.Length}");
                        Debug.Fail("Internal error always throws");
                    }
                    if (optExpr[0] is ConstantExpression indexExpr && indexExpr.Type == typeof(RenderOption)) {
                        initializers[(int)indexExpr.Value!] = ExpressionToString(optExpr[1]);
                    } else {
                        _errorListener.InternalError(
                            TemplateErrorType.InternalError, null,
                            $"First expression returned from opt must be a {nameof(RenderOption)} constant");
                        Debug.Fail("Internal error always throws");
                    }
                }
                options = Expression.NewArrayInit(typeof(string), initializers);
            }
            res.Add(ExpressionWriteObject(expression, options));
        }
        return res.ToArray();
    }

    public override Expression[] VisitRegionOptIndent(TemplateParser.RegionOptIndentContext indentedRegion) =>
        VisitRegion(indentedRegion.region());

    public override Expression[] VisitRegion(TemplateParser.RegionContext context) {
        return base.VisitRegion(context);
    }

    public override Expression[] VisitSubtemplate(TemplateParser.SubtemplateContext subTemplate) {
        // preserve outer state
        var currentSymTable = _symbolTable;
        _symbolTable = new ();
        var formalArgNames = subTemplate.ID();
        if (formalArgNames?.Length > 0) {
            foreach (var argName in formalArgNames.Select(id => id.GetText())) {
                var nextIndex = _symbolTable.Count;
                var formalArgument =  new FormalArgument(argName, nextIndex /*TODO: deal with defaults */);
                _symbolTable.Add(argName, formalArgument);
            }
        } else {
            var nextIndex = _symbolTable.Count;
            _symbolTable.Add(ImplicitArgumentName, new FormalArgument(ImplicitArgumentName, nextIndex));
        }
        var numExplicitParameters = _symbolTable.Count;
        var expression = VisitTemplate(subTemplate.template()).Single();
        var impl = Expression.Lambda<CompiledTemplateDelegate>(expression, lambdaParams).Compile();
        var arguments = _symbolTable.Values.OrderBy(a => a.Index).ToArray();
        // store new subtemplate
        var subtemplate = new CompiledTemplate(
            $"{SubtemplatePrefix}{_subTemplates.Count}",
            subTemplate.template().GetText(),
            arguments,
            numExplicitParameters,
            impl);
        _subTemplates.Add(subtemplate);
        // restore outer state
        _symbolTable = currentSymTable;
        return [Expression.Constant(subtemplate)];
    }

    public override Expression[] VisitIfstatOptIndent(TemplateParser.IfstatOptIndentContext indentedIfStat) =>
        VisitIfstat(indentedIfStat.ifstat());

    public override Expression[] VisitIfstat(TemplateParser.IfstatContext ifStat) {
        // build if-then-else chain starting from the back
        Expression elseExpr = zeroExpr;
        if (ifStat.elsestat() != null) {
            elseExpr = VisitElsestat(ifStat.elsestat()).Single();
        }
        if (ifStat.elseifstat() != null) {
            foreach (var elseIf in ifStat.elseifstat().Reverse()) {
                var elseIfExprs = VisitElseifstat(elseIf);
                if (elseIfExprs.Length != 2) {
                    throw new InvalidOperationException(
                        $"elseif is expected to return 2 elements; got {elseIfExprs.Length}");
                }
                elseExpr = Expression.Condition(elseIfExprs[0], elseIfExprs[1], elseExpr);
            }
        }
        var conditionExpr = VisitConditional(ifStat.conditional()).Single();
        var ifTrueBranch = VisitTemplate(ifStat.template()).Single();
        return [Expression.Condition(conditionExpr, ifTrueBranch, elseExpr)];
    }

    public override Expression[] VisitElseifstat(TemplateParser.ElseifstatContext elseIf) {
        return [
            VisitConditional(elseIf.conditional()).Single(),
            VisitTemplate(elseIf.template()).Single()
        ];
    }

    public override Expression[] VisitElsestat(TemplateParser.ElsestatContext elseStat) =>
        VisitTemplate(elseStat.template());

    public override Expression[] VisitConditional(TemplateParser.ConditionalContext cond) {
        if (cond.memberExpr() != null) {
            var condExpr = VisitMemberExpr(cond.memberExpr()).Single();
            return [ExpressionCheckTrue(condExpr)];
        }
        if (cond.BANG() != null) {
            var operandExpr = VisitConditional(cond.op).Single();
            var invertedExpr = Expression.Not(operandExpr);
            return [ExpressionCheckTrue(invertedExpr)];
        }
        var lhsExpr = ExpressionCheckTrue(VisitConditional(cond.lhs).Single());
        var rhsExpr = ExpressionCheckTrue(VisitConditional(cond.rhs).Single());
        var res = cond.AND() != null ?
            Expression.AndAlso(lhsExpr, rhsExpr) :
            Expression.OrElse(lhsExpr, rhsExpr);
        return [res];
    }

    public override Expression[] VisitOption(TemplateParser.OptionContext optCtx) {
        var optName = optCtx.ID().GetText();
        var optLookup = _supportedOptions.TryGetValue(optName, out var opt);
        if (!optLookup) {
            _errorListener.CompileTimeError(TemplateErrorType.NoSuchOption, optName, optCtx.ID().Symbol, null, optName);
            return [];
        }
        Expression optValue = nullStrExpr;
        if (optCtx.mapExpr() != null) {
            optValue = VisitMapExpr(optCtx.mapExpr()).Single();
        }
        return [Expression.Constant(opt, typeof(RenderOption)), optValue];
    }

    public override Expression[] VisitMapExpr(TemplateParser.MapExprContext mapExpr) {
        var memberExprs = VisitMemberExpr(mapExpr.memberExpr());
        if (mapExpr.COLON() == null) {
            return memberExprs;
        }
        var templateRefs = Expression.NewArrayInit(
            typeof(CompiledTemplate),
            VisitMapTemplateRef(mapExpr.mapTemplateRef()));
        var templateArgs = Expression.NewArrayInit(typeof(object), memberExprs);
        return [Expression.Call(contextParam, applyTemplateMethodInfo, templateArgs, templateRefs)];
    }

    public override Expression[] VisitExpr(TemplateParser.ExprContext expr) {
        var memberExprs = expr.memberExpr().Select(VisitMemberExpr).ToList();
        if (expr.COLON().Length == 0) {
            if (memberExprs.Count != 1) {
                _errorListener.InternalError(
                    TemplateErrorType.InternalError, null,
                    $"Member expression visitor must return 1 item; returned: {memberExprs.Count}");
                Debug.Fail("Internal error always throws");
            }
            return memberExprs.Single();
        }
        var templateRefGroup = expr.mapTemplateRefList().Select(VisitMapTemplateRefList).ToArray();
        var argArray = Expression.NewArrayInit(typeof(object), memberExprs.SelectMany(a => a));
        Expression res;
        var i = 0;
        do {
            var templateRefs = Expression.NewArrayInit(typeof(CompiledTemplate), templateRefGroup[i++]);
            res = Expression.Call(contextParam, applyTemplateMethodInfo, argArray, templateRefs);
            argArray = Expression.NewArrayInit(typeof(object), res);
        } while (i != templateRefGroup.Length);
        return [res];
    }

    public override Expression[] VisitMapTemplateRefList(TemplateParser.MapTemplateRefListContext templateRefList) =>
        templateRefList.mapTemplateRef().SelectMany(VisitMapTemplateRef).ToArray();

    public override Expression[] VisitMapTemplateRef(TemplateParser.MapTemplateRefContext templateRef) {
        if (templateRef.invoke() != null) {
            var inv = VisitInvoke(templateRef.invoke());
            if (inv.Length == 1) {
                // Built-in function
                return inv;
            }
            if (inv.Length != 2) {
                _errorListener.InternalError(
                    TemplateErrorType.InternalError, null,
                    $"Invocation expression visitor must return 2 items; returned: {inv.Length}");
                Debug.Fail("Internal error always throws");
            }
            return [Expression.Call(contextParam, getTemplateMethodInfo, inv[0])];
        }
        if (templateRef.expr() != null) {
            var templateNameExpr = VisitExpr(templateRef.expr()).Single();
            return [Expression.Call(contextParam, getTemplateMethodInfo, templateNameExpr)];
        }
        return base.VisitMapTemplateRef(templateRef);
    }

    /// <returns>Single Expression that produces an object</returns>
    public override Expression[] VisitMemberExpr(TemplateParser.MemberExprContext memberExpr) {
        var tmp = VisitPrimary(memberExpr.primary()).ToArray();
        var baseExpr = tmp.Single();
        foreach (var memberRef in memberExpr.memberRef()) {
            var refExpr = VisitMemberRef(memberRef).Single();
            baseExpr = Expression.Call(contextParam, getObjectPropertyMethodInfo, baseExpr, refExpr);
        }
        return [baseExpr];
    }

    public override Expression[] VisitMemberRef(TemplateParser.MemberRefContext memberRef) {
        if (memberRef.ID() != null) {
            return [Expression.Constant(memberRef.ID().GetText())];
        }
        if (memberRef.expr() != null) {
            return VisitExpr(memberRef.expr());
        }
        return base.VisitMemberRef(memberRef);
    }

    private int AddFrameVariable(string name) {
        if (!_allowNewFrameVariables) {
            _errorListener.CompileTimeError(TemplateErrorType.NoSuchAttribute, name, null, null, name);
        }
        var nextIndex = _symbolTable.Count;
        _symbolTable.Add(name, new FormalArgument(name, nextIndex));
        return nextIndex;
    }

    public override Expression[] VisitPrimary(TemplateParser.PrimaryContext primary) {
        if (primary.subtemplate() != null) {
            Console.WriteLine("Subtemplate");
        }
        if (primary.FALSE() != null) {
            return [Expression.Constant(false)];
        }
        if (primary.TRUE() != null) {
            return [Expression.Constant(true)];
        }
        if (primary.STRING() != null) {
            var textInQuotes = primary.STRING().GetText();
            if (textInQuotes.Length < 2) {
                _errorListener.InternalError(
                    TemplateErrorType.InternalError, null,
                    $"Parser ensures that quoted string is at least 2 char long; actual length: {textInQuotes.Length}");
                Debug.Fail("Internal error always throws");
            }
            return [Expression.Constant(textInQuotes.Unquote())];
        }
        if (primary.ID() != null) {
            var attrName = primary.ID().GetText();
            return [attrName switch  {
                _ when _symbolTable.TryGetValue(attrName, out var frameVar) => ExpressionGetFrameAttribute(frameVar.Index),
                SubtemplateArgI0 => iterationCountExpr,
                SubtemplateArgI => iterationCountPlusOneExpr,
                _ =>  ExpressionGetFrameAttribute(AddFrameVariable(attrName))
            }];
        }
        if (primary.invoke() != null) {
            var inv = VisitInvoke(primary.invoke());
            if (inv.Length == 1) {
                // Built-in function
                return inv;
            }
            if (inv.Length == 2) {
                return [Expression.Call(contextParam, runTemplateByNameMethodInfo, inv[0], inv[1], iterationCountParam)];
            }
            _errorListener.InternalError(
                TemplateErrorType.InternalError, null,
                $"Invocation visitor must return 2 expressions; actual: {inv.Length}");
            Debug.Fail("Internal error always throws");
        }
        if (primary.conditional() != null) {
            return VisitConditional(primary.conditional());
        }
        if (primary.subtemplate() != null) {
            var sub = VisitSubtemplate(primary.subtemplate()).Single();
            return [Expression.Call(contextParam, runTemplateMethodInfo, sub, emptyObjArrayExpr, iterationCountParam)];
        }
        if (primary.expr() != null) {
            // indirect reference
            var indirect = VisitExpr(primary.expr()).Single();
            if (primary.hasArgs == null) {
                return [ExpressionToString(indirect)];
            }
            Expression args = primary.argExprList() != null ?
                Expression.NewArrayInit(typeof(object), VisitArgExprList(primary.argExprList())):
                emptyObjArrayExpr;
            return [Expression.Call(
                contextParam,
                runTemplateByNameMethodInfo,
                ExpressionToString(indirect),
                args,
                iterationCountParam)];
        }
        if (primary.list() != null) {
            return VisitList(primary.list());
        }
        _errorListener.InternalError(
            TemplateErrorType.InternalError, null,
            "Primary expression visitor detected an unexpected case.");
        Debug.Fail("Internal error always throws");
        return [];
    }

    public override Expression[] VisitInvoke(TemplateParser.InvokeContext invoke) {
        var name = invoke.ID().GetText();
        var argExprs = VisitArgs(invoke.args());
        if (_builtInFunctions.TryGetValue(name, out var builtin)) {
            return [Expression.Call(builtin, argExprs)];
        }
        var argArray = Expression.NewArrayInit(typeof(object), argExprs);
        return [Expression.Constant(name), argArray];
    }

    public override Expression[] VisitArgs(TemplateParser.ArgsContext context) {
        return base.VisitArgs(context);
    }

    public override Expression[] VisitArgExprList(TemplateParser.ArgExprListContext argList) =>
        argList.mapExpr().SelectMany(VisitMapExpr).ToArray();

    public override Expression[] VisitNamedArgList(TemplateParser.NamedArgListContext context) {
        return base.VisitNamedArgList(context);
    }

    public override Expression[] VisitNamedArg(TemplateParser.NamedArgContext context) {
        return base.VisitNamedArg(context);
    }

    public override Expression[] VisitList(TemplateParser.ListContext listCtx) {
        var exprs = listCtx.mapExpr().SelectMany(VisitMapExpr).ToArray();
        if (exprs.Length == 0) {
            return [emptyObjArrayExpr];
        }
        var retVar = Expression.Variable(typeof(List<object>), "ret");
        var blockExprs = new List<Expression>() {
            retVar,
            Expression.Assign(retVar, Expression.New(objListConstructorInfo))
        };
        blockExprs.AddRange(exprs.Select(e => Expression.Call(addToListMethodInfo, retVar, e)));
        blockExprs.Add(retVar);
        return [Expression.Block([retVar], blockExprs)];
    }

}
