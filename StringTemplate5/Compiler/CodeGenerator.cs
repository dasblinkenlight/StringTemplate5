using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using StringTemplate5.Runtime;

namespace StringTemplate5.Compiler;

using CompiledTemplateDelegate = Func<TemplateRuntimeContext,int,int>;

public class CodeGenerator : TemplateParserBaseVisitor<Expression[]> {

    protected override Expression[] DefaultResult { get; } = [];

    private bool isAfterIndent;
    private Dictionary<string,FormalArgument> _symbolTable = new();

    internal static CompiledTemplate Compile(TemplateParser.TemplateContext template, string name) {
        var visitor = new CodeGenerator();
        var expression = visitor.VisitTemplate(template).Single();
        var impl = Expression.Lambda<CompiledTemplateDelegate>(expression, lambdaParams).Compile();
        var arguments = visitor._symbolTable.Values.OrderBy(a => a.Index).ToArray();
        Debug.Assert(arguments.Length == visitor._symbolTable.Count);
        return new CompiledTemplate(name, arguments, impl);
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

    private static readonly ParameterExpression contextParam = Expression.Parameter(typeof(TemplateRuntimeContext), "context");
    private static readonly ParameterExpression depthParam = Expression.Parameter(typeof(int), "invocationDepth");
    private static readonly ParameterExpression[] lambdaParams = [contextParam, depthParam];
    private static readonly ConstantExpression nullStrExpr = Expression.Constant(null, typeof(string));
    private static readonly ConstantExpression zeroExpr = Expression.Constant(0);
    private static readonly ParameterExpression totalCharsVar = Expression.Variable(typeof(int), "totalChars");
    private static readonly ParameterExpression charsCurrentLineVar = Expression.Variable(typeof(int), "charsCurrentLine");
    private static readonly ParameterExpression tmpVar = Expression.Variable(typeof(int), "tmp");
    private static readonly ParameterExpression[] blockLocals = [totalCharsVar, charsCurrentLineVar, tmpVar];
    private static readonly MemberExpression writerExpr = Expression.Property(contextParam, nameof(TemplateRuntimeContext.Writer));
    private static readonly MemberExpression controllerExpr = Expression.Property(contextParam, nameof(TemplateRuntimeContext.Controller));
    private static readonly MemberExpression newLineExpr = Expression.Property(contextParam, nameof(TemplateRuntimeContext.NewLine));
    private static readonly MemberExpression newLineLengthExpr = Expression.Property(newLineExpr, nameof(string.Length));
    private static readonly BlockExpression popIndentationExpr = Expression.Block(
        Expression.Call(controllerExpr, popIndentMethodInfo), zeroExpr);

    private static readonly BlockExpression writeNewlineExpr = Expression.Block(
        Expression.Call(controllerExpr, writeMethodInfo, writerExpr, newLineExpr, nullStrExpr),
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
        writerExpr,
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

    private Expression ExpressionWriteObject(Expression getObject, string?[]? options) =>
        Expression.Call(contextParam, writeObjectMethodInfo, getObject, Expression.Constant(options, typeof(string[])));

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
                res.Add(ExpressionWriteObject(expression, null));
            }
        }
        return res.ToArray();
    }

    public override Expression[] VisitRegion(TemplateParser.RegionContext context) {
        return base.VisitRegion(context);
    }

    public override Expression[] VisitSubtemplate(TemplateParser.SubtemplateContext context) {
        return base.VisitSubtemplate(context);
    }

    public override Expression[] VisitSubtemplateargs(TemplateParser.SubtemplateargsContext context) {
        return base.VisitSubtemplateargs(context);
    }

    public override Expression[] VisitIfstat(TemplateParser.IfstatContext ifStat) {
        // build if-then-else chain starting from the back
        Expression elseExpr = Expression.Constant(1);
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

    public override Expression[] VisitExprNoComma(TemplateParser.ExprNoCommaContext context) {
        return base.VisitExprNoComma(context);
    }

    public override Expression[] VisitExpr(TemplateParser.ExprContext context) {
        return base.VisitExpr(context);
    }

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

    public override Expression[] VisitPrimary(TemplateParser.PrimaryContext primary) {
        if (primary.STRING() != null) {
            return [Expression.Constant(primary.STRING().GetText())];
        }
        if (primary.TRUE() != null) {
            return [Expression.Constant(true)];
        }
        if (primary.FALSE() != null) {
            return [Expression.Constant(false)];
        }
        if (primary.ID() != null) {
            var attrName = primary.ID().GetText();
            if (!_symbolTable.TryGetValue(attrName, out var formalArgument)) {
                var nextIndex = _symbolTable.Count;
                formalArgument =  new FormalArgument(attrName, nextIndex, null /*TODO:*/);
                _symbolTable.Add(attrName, formalArgument);
            }
            return [ExpressionGetFrameAttribute(formalArgument.Index)];
        }
        if (primary.conditional() != null) {
            return VisitConditional(primary.conditional());
        }
        return base.VisitPrimary(primary);
    }

    public override Expression[] VisitInvoke(TemplateParser.InvokeContext context) {
        return base.VisitInvoke(context);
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
