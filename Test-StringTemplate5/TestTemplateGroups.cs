using Xunit.Abstractions;

namespace Test_StringTemplate5;

public class TestTemplateGroups : AbstractParserTester {

    public TestTemplateGroups(ITestOutputHelper output) : base(output) {
    }

#if false

    [Fact]
    public void TestPassThru() {
        const string templates =
            "a(x,y) ::= \"<b(...)>\"\n" +
            "b(x,y) ::= \"<x><y>\"\n";
        var group = _templateFactory.CreateTemplateGroupString(templates).Build();
        var a = group.FindTemplate("a");
        a.Add("x", "x");
        a.Add("y", "y");
        const string expected = "xy";
        var result = a.Render();
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestPassThruWithDefaultValue() {
        const string templates =
            "a(x,y) ::= \"<b(...)>\"\n" + // should not set y when it sees "no value" from above
            "b(x,y={99}) ::= \"<x><y>\"\n";
        var group = _templateFactory.CreateTemplateGroupString(templates).Build();
        var a = group.FindTemplate("a");
        a.Add("x", "x");
        const string expected = "x99";
        var result = a.Render();
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestPassThruWithDefaultValueThatLacksDefinitionAbove() {
        const string templates =
            "a(x) ::= \"<b(...)>\"\n" + // should not set y when it sees "no definition" from above
            "b(x,y={99}) ::= \"<x><y>\"\n";
        var group = _templateFactory.CreateTemplateGroupString(templates).Build();
        var a = group.FindTemplate("a");
        a.Add("x", "x");
        const string expected = "x99";
        var result = a.Render();
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestPassThruPartialArgs() {
        const string templates =
            "a(x,y) ::= \"<b(y={99},...)>\"\n" +
            "b(x,y) ::= \"<x><y>\"\n";
        var group = _templateFactory.CreateTemplateGroupString(templates).Build();
        var a = group.FindTemplate("a");
        a.Add("x", "x");
        a.Add("y", "y");
        const string expected= "x99";
        var result = a.Render();
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestPassThruNoMissingArgs() {
        const string templates =
            "a(x,y) ::= \"<b(y={99},x={1},...)>\"\n" +
            "b(x,y) ::= \"<x><y>\"\n";
        var group = _templateFactory.CreateTemplateGroupString(templates).Build();
        var a = group.FindTemplate("a");
        a.Add("x", "x");
        a.Add("y", "y");
        const string expected = "199";
        var result = a.Render();
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestMapWithExprAsTemplateName() {
        const string templates =
            "d ::= [\"foo\":\"bold\"]\n" +
            "test(name) ::= \"<name:(d.foo)()>\"\n" +
            "bold(x) ::= <<*<x>*>>\n";
        WriteFile(TmpDir, "t.stg", templates);
        var group = _templateFactory.CreateTemplateGroupFile(Path.Combine(TmpDir, "t.stg")).Build();
        var st = group.FindTemplate("test");
        ctx.Add("name", "Ter");
        ctx.Add("name", "Tom");
        ctx.Add("name", "Sumana");
        const string expected = "*Ter**Tom**Sumana*";
        var result = Render(template, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestFalseCondWithFormalArgs() {
        // insert of indent instr was not working; ok now
        var dir = TmpDir;
        const string groupFile =
            "a(scope) ::= <<\n" +
            "foo\n" +
            "    <if(scope)>oops<endif>\n" +
            "bar\n" +
            ">>\n";
        WriteFile(dir, "group.stg", groupFile);
        var group = _templateFactory.CreateTemplateGroupFile(dir + "/group.stg").Build();
        var st = group.FindTemplate("a");
        TestContext.WriteLine(st.GetCompiledTemplate().ToString());
        var expected = $"foo{newline}bar";
        var result = Render(template, ctx);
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
    [Fact]
    public void TestEarlyEvalIndent() {
        const string templates =
            "t() ::= <<  abc>>\n" +
            "main() ::= <<\n" +
            "<t()>\n" +
            "<(t())>\n" + // early eval ignores indents; mostly for simply strings
            "  <t()>\n" +
            "  <(t())>\n" +
            ">>\n";

        WriteFile(TmpDir, "t.stg", templates);
        var group = _templateFactory.CreateTemplateGroupFile(Path.Combine(TmpDir, "t.stg")).Build();
        var st = group.FindTemplate("main");
        var result = Render(template, ctx);
        var expected =
           $"  abc{newline}" +
           $"abc{newline}" +
           $"    abc{newline}" +
            "  abc";
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestEarlyEvalNoIndent() {
        const string templates =
            "t() ::= <<  abc>>\n" +
            "main() ::= <<\n" +
            "<t()>\n" +
            "<(t())>\n" + // early eval ignores indents; mostly for simply strings
            "  <t()>\n" +
            "  <(t())>\n" +
            ">>\n";

        WriteFile(TmpDir, "t.stg", templates);
        var group = _templateFactory.CreateTemplateGroupFile(Path.Combine(TmpDir, "t.stg")).Build();
        var st = group.FindTemplate("main");
        var sw = new StringWriter();
        var w = new NoIndentWriter(sw);
        st.Write(w);
        var result = sw.ToString();
        var expected =
            $"abc{newline}" +
            $"abc{newline}" +
            $"abc{newline}" +
            "abc";
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestReUseOfRestResult() {
        var templates =
                "a(names) ::= \"<b(rest(names))>\"" + Environment.NewLine +
                "b(x) ::= \"<x>, <x>\"" + Environment.NewLine
            ;
        WriteFile(TmpDir, "t.stg", templates);
        var group = _templateFactory.CreateTemplateGroupFile(Path.Combine(TmpDir, "t.stg")).Build();
        var e = group.FindTemplate("a");
        List<string> names = [
            "Ter",
            "Tom"
        ];
        ctx.Add("names", names);
        const string expected = "Tom, Tom";
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestReUseOfRestPrimitiveArrayResult() {
        var templates =
                "a(names) ::= \"<b(rest(names))>\"" + Environment.NewLine +
                "b(x) ::= \"<x>, <x>\"" + Environment.NewLine
            ;
        WriteFile(TmpDir, "t.stg", templates);
        var group = _templateFactory.CreateTemplateGroupFile(TmpDir + "/" + "t.stg").Build();
        var e = group.FindTemplate("a");
        ctx.Add("names", new[] { 0, 1 });
        const string expected = "1, 1";
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestReUseOfCat() {
        var templates =
                "a(mine,yours) ::= \"<b([mine,yours])>\"" + Environment.NewLine +
                "b(x) ::= \"<x>, <x>\"" + Environment.NewLine
            ;
        var ctx = MakeRuntimeContext();
        WriteFile(TmpDir, "t.stg", templates);
        var group = _templateFactory.CreateTemplateGroupFile(Path.Combine(TmpDir, "t.stg")).Build();
        var e = group.FindTemplate("a");
        List<string> mine = [
            "Ter",
            "Tom"
        ];
        ctx.Add("mine", mine);
        List<string> yours = ["Foo"];
        ctx.Add("yours", yours);
        const string expected = "TerTomFoo, TerTomFoo";
        var result = Render(template, ctx);
        Assert.Equal(expected, result);
    }

#endif

}
