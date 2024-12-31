using Xunit.Abstractions;

namespace Test_StringTemplate5;

public class TestTemplateGroups : AbstractGroupTester {

    public TestTemplateGroups(ITestOutputHelper output) : base(output) {
    }

    [Fact]
    public void TestPassThru() {
        const string templates = """
            a(x,y) ::= "<b(...)>"
            b(x,y) ::= "<x><y>"
            """;
        WriteFile(TmpDir, "t.stg", templates);
        var group = ParseGroup(Path.Combine(TmpDir, "t.stg"));
        var ctx = MakeRuntimeContext(group:group);
        var a = group.FindTemplate("a");
        Assert.NotNull(a);
        ctx.Add("x", "x");
        ctx.Add("y", "y");
        const string expected = "xy";
        var result = Render(a, ctx);
        Assert.Equal(expected, result);
    }
    [Fact (Skip = "Pass-through not implemented yet")]
    public void TestPassThruWithDefaultValue() {
        // should not set y when it sees "no value" from above
        const string templates = """
            a(x,y) ::= "<b(...)>"
            b(x,y={99}) ::= "<x><y>"
            """;
        WriteFile(TmpDir, "t.stg", templates);
        var group = ParseGroup(Path.Combine(TmpDir, "t.stg"));
        var ctx = MakeRuntimeContext(group:group);
        var a = group.FindTemplate("a");
        Assert.NotNull(a);
        ctx.Add("x", "x");
        const string expected = "x99";
        var result = Render(a, ctx);
        Assert.Equal(expected, result);
    }

    [Fact (Skip = "Defaults are not implemented yet")]
    public void TestPassThruWithDefaultValueThatLacksDefinitionAbove() {
        // should not set y when it sees "no definition" from above
        const string templates = """
            a(x) ::= "<b(...)>"
            b(x,y={99}) ::= "<x><y>"
            """;
        WriteFile(TmpDir, "t.stg", templates);
        var group = ParseGroup(Path.Combine(TmpDir, "t.stg"));
        var ctx = MakeRuntimeContext(group:group);
        var a = group.FindTemplate("a");
        Assert.NotNull(a);
        ctx.Add("x", "x");
        const string expected = "x99";
        var result = Render(a, ctx);
        Assert.Equal(expected, result);
    }

    [Fact (Skip = "Pass-through is not implemented yet")]
    public void TestPassThruPartialArgs() {
        const string templates = """
            a(x,y) ::= "<b(y={99},...)>"
            b(x,y) ::= "<x><y>"
            """;
        WriteFile(TmpDir, "t.stg", templates);
        var group = ParseGroup(Path.Combine(TmpDir, "t.stg"));
        var ctx = MakeRuntimeContext(group:group);
        var a = group.FindTemplate("a");
        Assert.NotNull(a);
        ctx.Add("x", "x");
        ctx.Add("y", "y");
        const string expected= "x99";
        var result = Render(a, ctx);
        Assert.Equal(expected, result);
    }

    [Fact (Skip = "Pass-through is not implemented yet")]
    public void TestPassThruNoMissingArgs() {
        const string templates = """
            a(x,y) ::= "<b(y={99},x={1},...)>"
            b(x,y) ::= "<x><y>"
            """;
        WriteFile(TmpDir, "t.stg", templates);
        var group = ParseGroup(Path.Combine(TmpDir, "t.stg"));
        var ctx = MakeRuntimeContext(group:group);
        var a = group.FindTemplate("a");
        Assert.NotNull(a);
        ctx.Add("x", "x");
        ctx.Add("y", "y");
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
        WriteFile(TmpDir, "t.stg", templates);
        var group = ParseGroup(Path.Combine(TmpDir, "t.stg"));
        var ctx = MakeRuntimeContext(group:group);
        var st = group.FindTemplate("test");
        Assert.NotNull(st);
        ctx.Add("name", "Ter");
        ctx.Add("name", "Tom");
        ctx.Add("name", "Sumana");
        const string expected = "*Ter**Tom**Sumana*";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact (Skip = "extra indentations are not implemented yet")]
    public void TestFalseCondWithFormalArgs() {
        // insert of indent instr was not working; ok now
        const string groupFile = """
            a(scope) ::= <<
            foo
                <if(scope)>oops<endif>
            bar
            >>
            """;
        WriteFile(TmpDir, "group.stg", groupFile);
        var group = ParseGroup(Path.Combine(TmpDir, "group.stg"));
        var ctx = MakeRuntimeContext(group:group);
        var st = group.FindTemplate("a");
        Assert.NotNull(st);
        var expected = $"foo{Environment.NewLine}bar";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    /** (...) forces early eval to string.
     * We need an STWriter so I must pick one.  toString(...) is used to
     * ensure b is property name in &lt;a.b&gt;.  It's used to eval default args
     * (usually strings). It's used to eval option values (usually strings).
     * So in general no-indent is fine.  Now, if I used indent-writer, it
     * would mostly work too.  What about &lt;(t())&gt; when t() is huge and indented,
     * but you had called render() with a no-indent-writer?  now *part* your
     * input is indented!
     */
    [Fact (Skip = "extra indentations are not implemented yet")]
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
        WriteFile(TmpDir, "t.stg", templates);
        var group = ParseGroup(Path.Combine(TmpDir, "t.stg"));
        var ctx = MakeRuntimeContext(group:group);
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
        WriteFile(TmpDir, "t.stg", templates);
        var group = ParseGroup(Path.Combine(TmpDir, "t.stg"));
        var ctx = MakeRuntimeContext(group:group, noIndent:true);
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
        WriteFile(TmpDir, "t.stg", templates);
        var group = ParseGroup(Path.Combine(TmpDir, "t.stg"));
        var ctx = MakeRuntimeContext(group:group, noIndent:true);
        var st = group.FindTemplate("a");
        Assert.NotNull(st);
        List<string> names = [
            "Ter",
            "Tom"
        ];
        ctx.Add("names", names);
        var result = Render(st, ctx);
        const string expected = "Tom, Tom";
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestReUseOfRestPrimitiveArrayResult() {
        var templates = """
            a(names) ::= "<b(rest(names))>"
            b(x) ::= "<x>, <x>"
            """;
        WriteFile(TmpDir, "t.stg", templates);
        var group = ParseGroup(Path.Combine(TmpDir, "t.stg"));
        var ctx = MakeRuntimeContext(group:group, noIndent:true);
        var st = group.FindTemplate("a");
        Assert.NotNull(st);
        ctx.Add("names", new[] { 0, 1 });
        var result = Render(st, ctx);
        const string expected = "1, 1";
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestReUseOfCat() {
        var templates = """
            a(mine,yours) ::= "<b([mine,yours])>"
            b(x) ::= "<x>, <x>"
            """;
        WriteFile(TmpDir, "t.stg", templates);
        var group = ParseGroup(Path.Combine(TmpDir, "t.stg"));
        var ctx = MakeRuntimeContext(group:group, noIndent:true);
        var st = group.FindTemplate("a");
        Assert.NotNull(st);
        List<string> mine = [
            "Ter",
            "Tom"
        ];
        ctx.Add("mine", mine);
        List<string> yours = ["Foo"];
        ctx.Add("yours", yours);
        const string expected = "TerTomFoo, TerTomFoo";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

}
