using StringTemplate5.Runtime;

namespace Test_StringTemplate5;

public class TestTemplateGroups : AbstractParserTester {

    public TestTemplateGroups(ITestOutputHelper output) : base(output) {
    }

    [Fact]
    public void TestPassThru() {
        const string templates = """
            a(x,y) ::= "<b(...)>"
            b(x,y) ::= "<x><y>"
            """;
        var group = ParseGroup(templates);
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("x", "x"), ("y", "y")))
            .WithTemplatesInGroup(group);
        var a = group.FindTemplate("a");
        Assert.NotNull(a);
        const string expected = "xy";
        var result = Render(a, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestPassThruWithDefaultValue() {
        // should not set y when it sees "no value" from above
        const string templates = """
            a(x,y) ::= "<b(...)>"
            b(x,y={99}) ::= "<x><y>"
            """;
        var group = ParseGroup(templates);
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("x", "x"))).WithTemplatesInGroup(group);
        var a = group.FindTemplate("a");
        Assert.NotNull(a);
        const string expected = "x99";
        var result = Render(a, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestPassThruWithDefaultValueThatLacksDefinitionAbove() {
        // should not set y when it sees "no definition" from above
        const string templates = """
            a(x) ::= "<b(...)>"
            b(x,y={99}) ::= "<x><y>"
            """;
        var group = ParseGroup(templates);
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("x", "x"))).WithTemplatesInGroup(group);
        var a = group.FindTemplate("a");
        Assert.NotNull(a);
        const string expected = "x99";
        var result = Render(a, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestMissingPassThrough() {
        // should not set y when it sees "no definition" from above
        const string templates = """
            a(x) ::= "<b(...)>"
            b(x,y) ::= "<x><y>"
            """;
        var group = ParseGroup(templates);
        var ctx = MakeRuntimeContext().WithTemplatesInGroup(group);
        var a = group.FindTemplate("a");
        Assert.NotNull(a);
        Render(a, ctx, expectErrors: true);
        Assert.Equal(["could not pass through undefined attribute y"], Errors);
    }

    [Fact]
    public void TestPassThruPartialArgs() {
        const string templates = """
            a(x,y) ::= "<b(y={99},...)>"
            b(x,y) ::= "<x><y>"
            """;
        var group = ParseGroup(templates);
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("x", "x"),("y", "y")))
            .WithTemplatesInGroup(group);
        var a = group.FindTemplate("a");
        Assert.NotNull(a);
        const string expected= "x99";
        var result = Render(a, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestPassThruNoMissingArgs() {
        const string templates = """
            a(x,y) ::= "<b(y={99},x={1},...)>"
            b(x,y) ::= "<x><y>"
            """;
        var group = ParseGroup(templates);
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("x", "x"),("y", "y")))
            .WithTemplatesInGroup(group);
        var a = group.FindTemplate("a");
        Assert.NotNull(a);
        const string expected = "199";
        var result = Render(a, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestMapWithExprAsTemplateName() {
        const string templates = """
            d ::= ["foo":"bold"]
            test(name) ::= "<name:(d.foo)()>"
            bold(x) ::= <<*<x>*>>
            """;
        var group = ParseGroup(templates);
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(
            ("name", "Ter"), ("name", "Tom"), ("name", "Sumana")))
            .WithTemplatesInGroup(group);
        var st = group.FindTemplate("test");
        Assert.NotNull(st);
        const string expected = "*Ter**Tom**Sumana*";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestFalseCondWithFormalArgs() {
        // insert of indent instr was not working; ok now
        const string groupFile = """
            a(scope) ::= <<
            foo
                <if(scope)>oops<endif>
            bar
            >>
            """;
        var group = ParseGroup(groupFile);
        var ctx = MakeRuntimeContext().WithTemplatesInGroup(group);
        var st = group.FindTemplate("a");
        Assert.NotNull(st);
        var expected = $"foo{Environment.NewLine}bar";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    /** (...) forces early eval to string.
     * We need an TextWriter so I must pick one. toString(...) is used to
     * ensure b is property name in &lt;a.b&gt;. It's used to eval default args
     * (usually strings). It's used to eval option values (usually strings).
     * So in general no-indent is fine.  Now, if I used indent-writer, it
     * would mostly work too. What about &lt;(t())&gt; when t() is huge and indented,
     * but you had called render() with a no-indent-writer?  now *part* of your
     * input is indented!
     */
    [Fact]
    public void TestEarlyEvalIndent() {
        // early eval ignores indents; mostly for simply strings
        const string templates = """
            t() ::= <<  abc>>
            main() ::= <<
            <t()>
            <(t())>
              <t()>
              <(t())>
            >>
            """;
        var group = ParseGroup(templates);
        var ctx = MakeRuntimeContext().WithTemplatesInGroup(group);
        var st = group.FindTemplate("main");
        Assert.NotNull(st);
        var result = Render(st, ctx);
        var expected =
           $"  abc{Environment.NewLine}" +
           $"abc{Environment.NewLine}" +
           $"    abc{Environment.NewLine}" +
            "  abc";
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestEarlyEvalNoIndent() {
        // early eval ignores indents; mostly for simply strings
        const string templates = """
            t() ::= <<  abc>>
            main() ::= <<
            <t()>
            <(t())>
              <t()>
              <(t())>
            >>
            """;
        var group = ParseGroup(templates);
        var ctx = MakeRuntimeContext(noIndent:true).WithTemplatesInGroup(group);
        var st = group.FindTemplate("main");
        Assert.NotNull(st);
        var result = Render(st, ctx);
        var expected =
            $"abc{Environment.NewLine}" +
            $"abc{Environment.NewLine}" +
            $"abc{Environment.NewLine}" +
            "abc";
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestReUseOfRestResult() {
        const string templates = """
            a(names) ::= "<b(rest(names))>"
            b(x) ::= "<x>, <x>"
            """;
        var group = ParseGroup(templates);
        var st = group.FindTemplate("a");
        Assert.NotNull(st);
        List<string> names = [
            "Ter",
            "Tom"
        ];
        var ctx = MakeRuntimeContext(noIndent:true, runtimeVars: MakeRuntimeVariables(("names", names)))
            .WithTemplatesInGroup(group);
        var result = Render(st, ctx);
        const string expected = "Tom, Tom";
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestReUseOfRestPrimitiveArrayResult() {
        const string  templates = """
            a(names) ::= "<b(rest(names))>"
            b(x) ::= "<x>, <x>"
            """;
        var group = ParseGroup(templates);
        var ctx = MakeRuntimeContext(noIndent:true, runtimeVars: MakeRuntimeVariables(
            ("names", new[] { 0, 1 })))
            .WithTemplatesInGroup(group);
        var st = group.FindTemplate("a");
        Assert.NotNull(st);
        var result = Render(st, ctx);
        const string expected = "1, 1";
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestReUseOfCat() {
        const string templates = """
            a(mine,yours) ::= "<b([mine,yours])>"
            b(x) ::= "<x>, <x>"
            """;
        var group = ParseGroup(templates);
        var st = group.FindTemplate("a");
        Assert.NotNull(st);
        List<string> mine = [
            "Ter",
            "Tom"
        ];
        List<string> yours = ["Foo"];
        var ctx = MakeRuntimeContext(noIndent:true,
            runtimeVars: MakeRuntimeVariables(("mine", mine), ("yours", yours)))
            .WithTemplatesInGroup(group);
        const string expected = "TerTomFoo, TerTomFoo";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestNoImportsIntoInvariantGroup() {
        const string templates = """
            a(x,y) ::= "<x><Y>"
            """;
        var group = ParseGroup(templates);
        Assert.Throws<InvalidOperationException>(() => TemplateGroup.InvariantGroup.ImportTemplates(group));
        var st = CompileTemplate("<x>", "a", "x");
        Assert.NotNull(st);
        Assert.Throws<InvalidOperationException>(() => st.Group.ImportTemplates(group));
    }

}
