using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using StringTemplate5.Runtime;

namespace StringTemplate5.Compiler;

// Text writer, Runtime context, iteration number -> number of chars written
using CompiledTemplateDelegate = Func<TextWriter,TemplateRuntimeContext,int,int>;

public class CodeGenerator : TemplateParserBaseVisitor<Expression[]> {

    protected override Expression[] DefaultResult { get; } = [];

    private bool isAfterIndent;
    private Dictionary<string,FormalArgument> _symbolTable = new();
    private const string SubtemplatePrefix = "_sub";
    private const string SubtemplateArgI = "i";
    private const string SubtemplateArgI0 = "i0";
    private const string ImplicitArgumentName = "it";
    private readonly List<CompiledTemplate> _subTemplates = new();

    internal static CompiledTemplate Compile(
        TemplateParser.TemplateContext template,
        string name,
        string[]? parameterNames = null
    ) {
        var visitor = new CodeGenerator(parameterNames ?? []);
        var expression = visitor.VisitTemplate(template).Single();
        var impl = Expression.Lambda<CompiledTemplateDelegate>(expression, lambdaParams).Compile();
        var parameters = visitor._symbolTable.Values.OrderBy(a => a.Index).ToArray();
        return new CompiledTemplate(name, parameters, parameterNames?.Length ?? 0, impl, visitor._subTemplates);
    }

    private CodeGenerator(string[] parameterNames) {
        foreach (var name in parameterNames) {
            AddFrameVariable(name);
        }
    }
    private static readonly MethodInfo writeMethodInfo = typeof(ITemplateWritingController).
        GetMethod(nameof(ITemplateWritingController.Write), [typeof(TextWriter), typeof(string), typeof(string)])!;
    private static readonly MethodInfo pushIndentMethodInfo = typeof(ITemplateWritingController).
        GetMethod(nameof(ITemplateWritingController.PushIndentation), [typeof(string)])!;
    private static readonly MethodInfo popIndentMethodInfo = typeof(ITemplateWritingController).
        GetMethod(nameof(ITemplateWritingController.PopIndentation))!;
    private static readonly MethodInfo checkTrueMethodInfo = typeof(TemplateRuntimeContext).
        GetMethod(nameof(TemplateRuntimeContext.CheckTrue), BindingFlags.NonPublic | BindingFlags.Static)!;
    private static readonly MethodInfo getAttrMethodInfo =
        typeof(TemplateRuntimeContext).GetMethod(nameof(TemplateRuntimeContext.GetAttribute),
            BindingFlags.NonPublic | BindingFlags.Instance)!;
    private static readonly MethodInfo getFrameAttrMethodInfo =
        typeof(TemplateRuntimeContext).GetMethod(nameof(TemplateRuntimeContext.GetFrameAttribute),
            BindingFlags.NonPublic | BindingFlags.Instance)!;
    private static readonly MethodInfo writeObjectMethodInfo =
        typeof(TemplateRuntimeContext).GetMethod(nameof(TemplateRuntimeContext.WriteObjectCtx),
            BindingFlags.NonPublic | BindingFlags.Instance)!;
    private static readonly MethodInfo writeObjectWithOptsMethodInfo =
        typeof(TemplateRuntimeContext).GetMethod(nameof(TemplateRuntimeContext.WriteObjectWithOptionsCtx),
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
    private static readonly MethodInfo runTemplateMethodInfo =
        typeof(TemplateRuntimeContext).GetMethod(nameof(TemplateRuntimeContext.RunTemplate),
            BindingFlags.NonPublic | BindingFlags.Instance)!;

    private static readonly ParameterExpression writerParam = Expression.Parameter(typeof(TextWriter), "writer");
    private static readonly ParameterExpression contextParam = Expression.Parameter(typeof(TemplateRuntimeContext), "context");
    private static readonly ParameterExpression iterationCountParam = Expression.Parameter(typeof(int), "iterationCount");
    private static readonly Expression iterationCountExpr = Expression.Convert(iterationCountParam, typeof(object));
    private static readonly Expression iterationCountPlusOneExpr = Expression.Convert(
        Expression.Add(iterationCountParam, Expression.Constant(1)), typeof(object));
    private static readonly ParameterExpression[] lambdaParams = [writerParam, contextParam, iterationCountParam];
    private static readonly ConstantExpression nullStrExpr = Expression.Constant(null, typeof(string));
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

    private Expression ExpressionWriteNewline() => isAfterIndent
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

    private Expression ExpressionCheckTrue(Expression expression) =>
        expression.Type == typeof(bool) ? expression : Expression.Call(null, checkTrueMethodInfo, expression);

    private Expression ExpressionWriteObject(Expression objExpr, string?[]? options) =>
        Expression.Call(contextParam, writeObjectMethodInfo, writerParam, objExpr, Expression.Constant(options, typeof(string[])));

    public override Expression[] VisitTemplate(TemplateParser.TemplateContext template) {
        var blockExpressions = new List<Expression> {
            Expression.Assign(totalCharsVar, zeroExpr)
        };
        foreach (var elementContext in template.element()) {
            var elementExpressions = Visit(elementContext);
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
        isAfterIndent = true;
        res.AddRange(base.VisitElement(element));
        isAfterIndent = false;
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
            var expression = Visit(element.expr()).Single();
            if (element.exprOptions() != null) {
                // TODO
            } else {
                res.Add(expression.Type != typeof(int) ?
                    ExpressionWriteObject(expression, null) : // expression that returns a value to be written
                    expression); // expression that returns the number of characters that have been written
            }
        }
        return res.ToArray();
    }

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
                var formalArgument =  new FormalArgument(argName, nextIndex, null /*TODO:*/);
                _symbolTable.Add(argName, formalArgument);
            }
        } else {
            var nextIndex = _symbolTable.Count;
            _symbolTable.Add(ImplicitArgumentName, new FormalArgument(ImplicitArgumentName, nextIndex, null));
        }
        var numExplicitParameters = _symbolTable.Count;
        var expression = VisitTemplate(subTemplate.template()).Single();
        var impl = Expression.Lambda<CompiledTemplateDelegate>(expression, lambdaParams).Compile();
        var arguments = _symbolTable.Values.OrderBy(a => a.Index).ToArray();
        // store new subtemplate
        var subtemplate = new CompiledTemplate(
            $"{SubtemplatePrefix}{_subTemplates.Count}",
            arguments,
            numExplicitParameters,
            impl);
        _subTemplates.Add(subtemplate);
        // restore outer state
        _symbolTable = currentSymTable;
        return [Expression.Constant(subtemplate)];
    }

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

    public override Expression[] VisitExprOptions(TemplateParser.ExprOptionsContext context) {
        return base.VisitExprOptions(context);
    }

    public override Expression[] VisitOption(TemplateParser.OptionContext context) {
        return base.VisitOption(context);
    }

    public override Expression[] VisitMapExpr(TemplateParser.MapExprContext mapExpr) {
        var memberExprs = VisitMemberExpr(mapExpr.memberExpr());
        if (mapExpr.COLON() == null) {
            return memberExprs;
        }
        var memberExpr = memberExprs.Single();
        var templateRef = VisitMapTemplateRef(mapExpr.mapTemplateRef());

        // TODO: apply
        return base.VisitMapExpr(mapExpr);
    }

    public override Expression[] VisitExpr(TemplateParser.ExprContext expr) {
        var memberExprs = expr.memberExpr().Select(VisitMemberExpr).ToList();
        if (expr.COLON().Length == 0) {
            Debug.Assert(memberExprs.Count == 1);
            return memberExprs.Single();
        }
        var templateRefs = expr.mapTemplateRefList().Select(VisitMapTemplateRefList).ToList();
        var argArray = Expression.NewArrayInit(typeof(object), memberExprs.Select(a => a.Single()));
        // TODO: Implement Rotate
        return [Expression.Call(contextParam, applyTemplateMethodInfo, argArray, templateRefs[0][0])];
    }

    public override Expression[] VisitMapTemplateRefList(TemplateParser.MapTemplateRefListContext templateRefList) =>
        templateRefList.mapTemplateRef().SelectMany(Visit).ToArray();

    public override Expression[] VisitMapTemplateRef(TemplateParser.MapTemplateRefContext context) {
        return base.VisitMapTemplateRef(context);
    }

    public override Expression[] VisitMemberExpr(TemplateParser.MemberExprContext memberExpr) {
        var baseExpr = VisitPrimary(memberExpr.primary()).Single();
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

    private int AddFrameVariable(string name, string? defaultValueString = null) {
        var nextIndex = _symbolTable.Count;
        _symbolTable.Add(name, new FormalArgument(name, nextIndex, defaultValueString));
        return nextIndex;
    }

    public override Expression[] VisitPrimary(TemplateParser.PrimaryContext primary) {
        if (primary.STRING() != null) {
            var textInQuotes = primary.STRING().GetText();
            Debug.Assert(textInQuotes.Length >= 2);
            return [Expression.Constant(textInQuotes.Substring(1, textInQuotes.Length - 2))];
        }
        if (primary.TRUE() != null) {
            return [Expression.Constant(true)];
        }
        if (primary.FALSE() != null) {
            return [Expression.Constant(false)];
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
        if (primary.conditional() != null) {
            return VisitConditional(primary.conditional());
        }
        // TODO: any additional cases?
        return base.VisitPrimary(primary);
    }

    public override Expression[] VisitInvoke(TemplateParser.InvokeContext invoke) {
        var name = invoke.ID().GetText();
        if (TemplateCompiler.IsBuiltinFunction(name)) {
            return []; // TODO: do something
        }
        var argExprs = VisitArgs(invoke.args());
        var argArray = Expression.NewArrayInit(typeof(object), argExprs);
        return [Expression.Call(contextParam, runTemplateMethodInfo,
            Expression.Constant(name), writerParam, argArray, iterationCountParam)];
    }

    public override Expression[] VisitArgs(TemplateParser.ArgsContext context) {
        return base.VisitArgs(context);
    }

    public override Expression[] VisitArgExprList(TemplateParser.ArgExprListContext context) {
        return base.VisitArgExprList(context);
    }

    public override Expression[] VisitArg(TemplateParser.ArgContext context) {
        return base.VisitArg(context);
    }

    public override Expression[] VisitNamedArg(TemplateParser.NamedArgContext context) {
        return base.VisitNamedArg(context);
    }

    public override Expression[] VisitList(TemplateParser.ListContext context) {
        return base.VisitList(context);
    }

}
