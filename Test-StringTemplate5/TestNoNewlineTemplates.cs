namespace Test_StringTemplate5;

public class TestNoNewlineTemplates : AbstractParserTester {

    public TestNoNewlineTemplates(ITestOutputHelper output) : base(output) {
    }

    [Fact]
    public void TestNoNewlineTemplate() {
        const string templates = """
            t(x) ::= <%
            [  <if(!x)><else><x>
            <endif>


            ]

            %>

            """;
        var g = ParseGroup(templates);
        var st = g.FindTemplate("t");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("x", 99)));
        const string expected = "[  99]";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestWSNoNewlineTemplate() {
        const string templates = """
            t(x) ::= <%

            %>

            """;
        var g = ParseGroup(templates);
        var st = g.FindTemplate("t");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("x", 99)));
        var result = Render(st, ctx);
        Assert.Equal(string.Empty, result);
    }

    [Fact]
    public void TestEmptyNoNewlineTemplate() {
        const string templates = "t(x) ::= <%%>\n";
        var g = ParseGroup(templates);
        var st = g.FindTemplate("t");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("x", 99)));
        var result = Render(st, ctx);
        Assert.Equal(string.Empty, result);
    }

    [Fact]
    public void TestIgnoreIndent() {
        const string templates = """
            t(x) ::= <%
            	foo
            	<x>
            %>

            """;
        var g = ParseGroup(templates);
        var st = g.FindTemplate("t");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("x", 99)));
        const string expected = "foo99";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestIgnoreIndentInIF() {
        const string templates = """
            t(x) ::= <%
            	<if(x)>
            		foo
            	<endif>
            	<x>
            %>

            """;
        var g = ParseGroup(templates);
        var st = g.FindTemplate("t");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("x", 99)));
        const string expected = "foo99";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestKeepWS() {
        const string templates = """
            t(x) ::= <%
            	<x> <x> hi
            %>

            """;
        var g = ParseGroup(templates);
        var st = g.FindTemplate("t");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("x", 99)));
        const string expected = "99 99 hi";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }


    [Fact]
    public void TestRegion() {
        const string templates = """
            t(x) ::= <%
            <@r>
            	Ignore
            	newlines and indents
            <x>


            <@end>
            %>
            """;
        var g = ParseGroup(templates);
        var st = g.FindTemplate("t");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("x", 99))).WithTemplatesInGroup(g);
        const string expected = "Ignorenewlines and indents99";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestDefineRegionInSubgroup() {
        const string templatesGroup1 = """
            a() ::= <<[<@r()>]>>

            """;
        var group1 = ParseGroup(templatesGroup1);
        const string templatesGroup2 = """
            @a.r() ::= <%
            	foo



            %>
            """;
        var group2 = ParseGroup(templatesGroup2);
        group2.ImportTemplates(group1); // define r in g2
        var st = group2.FindTemplate("a");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext().WithTemplatesInGroup(group2);
        const string expected = "[foo]";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

}
