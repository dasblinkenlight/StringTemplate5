using Xunit.Abstractions;

namespace Test_StringTemplate5;

public class TestIndentation : AbstractParserTester {

    public TestIndentation(ITestOutputHelper output) : base(output) {
    }

    [Fact]
    public void TestIndentInFrontOfTwoExpr() {
        const string templates = """
            list(a,b) ::= <<
              <a><b>
            >>

            """;
        var group = ParseGroup("t.stg", templates);
        var t = group.FindTemplate("list");
        Assert.NotNull(t);
        var ctx = MakeRuntimeContext().WithAttributes(("a", "Terence"), ("b", "Jim"));
        const string expected = "  TerenceJim";
        Assert.Equal(expected, Render(t, ctx));
    }

    [Fact]
    public void TestSimpleIndentOfAttributeList() {
        const string templates = """
            list(names) ::= <<
              <names; separator="\n">
            >>

            """;
        var group = ParseGroup("t.stg", templates);
        var t = group.FindTemplate("list");
        Assert.NotNull(t);
        var ctx = MakeRuntimeContext().WithAttributes(
            ("names", "Terence"),
            ("names", "Jim"),
            ("names", "Sriram"));
        const string expected = """
              Terence
              Jim
              Sriram
            """;
        Assert.Equal(expected, Render(t, ctx));
    }

    [Fact]
    public void TestIndentOfMultilineAttributes() {
        const string templates = """
            list(names) ::= <<
              <names; separator="\n">
            >>

            """;
        var group = ParseGroup("t.stg", templates);
        var t = group.FindTemplate("list");
        Assert.NotNull(t);
        var ctx = MakeRuntimeContext().WithAttributes(
            ("names", "Terence\nis\na\nmaniac"),
            ("names", "Jim"),
            ("names", "Sriram\nis\ncool"));
        const string expected = """
              Terence
              is
              a
              maniac
              Jim
              Sriram
              is
              cool
            """;
        Assert.Equal(expected, Render(t, ctx));
    }

    [Fact]
    public void TestIndentOfMultipleBlankLines() {
        const string templates = """
            list(names) ::= <<
              <names>
            >>

            """;
        var group = ParseGroup("t.stg", templates);
        var t = group.FindTemplate("list");
        Assert.NotNull(t);
        var ctx = MakeRuntimeContext().WithAttributes(("names", "Terence\n\nis a maniac"));
        // no indent on blank line
        const string expected = """
              Terence

              is a maniac
            """;
        Assert.Equal(expected, Render(t, ctx));
    }

    [Fact]
    public void TestIndentBetweenLeftJustifiedLiterals() {
        const string templates = """
            list(names) ::= <<
            Before:
              <names; separator="\n">
            after
            >>

            """;
        var group = ParseGroup("t.stg", templates);
        var t = group.FindTemplate("list");
        Assert.NotNull(t);
        var ctx = MakeRuntimeContext().WithAttributes(("names", "Terence"), ("names", "Jim"), ("names", "Sriram"));
        const string expected = """
            Before:
              Terence
              Jim
              Sriram
            after
            """;
        Assert.Equal(expected, Render(t, ctx));
    }

#if false
    [Fact]
    public void TestNestedIndent() {
        var templates = """
            method(name,stats) ::= <<
            void <name>() {
            	<stats; separator="\n">
            }
            >>
            ifstat(cond,if_true) ::= <<
            if (<cond>) {
              <if_true; separator="\n">
            }
            >>
            assign(lhs,expr) ::= <<<lhs>=<expr>;>>

            """;
        var group = ParseGroup("t.stg", templates);
        var t = group.FindTemplate("method");
        Assert.NotNull(t);
        var s1 = group.FindTemplate("assign");
        Assert.NotNull(s1);
        var s2 = group.FindTemplate("ifstat");
        Assert.NotNull(s2);
        var s2a = group.FindTemplate("assign");
        Assert.NotNull(s2a);
        var s2b = group.FindTemplate("assign");
        Assert.NotNull(s2b);
        var ctx = MakeRuntimeContext().WithAttributes(
            ("name", "foo"),
            ("cond", "x>0"),
            ("expr", "x+y"),
            ("stats", s1),
            ("stats", s2));

//        s1.Add("lhs", "x");
//        s1.Add("expr", "0");
//        s2a.Add("lhs", "y");
//        s2b.Add("lhs", "z");
//        s2b.Add("expr", "4");
//        s2.Add("stats", s2a);
//        s2.Add("stats", s2b);
        const string expected = """
            void foo() {
            	x=0;
            	if (x>0) {
            	  y=x+y;
            	  z=4;
            	}
            }
            """;
        Assert.Equal(expected, Render(t, ctx));
    }
#endif

    [Fact]
    public void TestIndentedIFWithValueExpr() {
        var t = CompileTemplate("""
            begin
                <if(x)>foo<endif>
            end

            """, "anon", "x");
        var ctx = MakeRuntimeContext().WithAttributes(("x", "x"));
        const string expected = """
            begin
                foo
            end

            """;
        var result = Render(t, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestIndentedIFWithElse() {
        var t = CompileTemplate("""
            begin
                <if(x)>foo<else>bar<endif>
            end

            """, "anon", "x");
        var ctx = MakeRuntimeContext().WithAttributes(("x", "x"));
        const string expected = """
            begin
                foo
            end

            """;
        var result = Render(t, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestIndentedIFWithElse2() {
        var t = CompileTemplate("""
            begin
                <if(x)>foo<else>bar<endif>
            end

            """, "anon", "x");
        var ctx = MakeRuntimeContext().WithAttributes(("x", false));
        const string expected = """
            begin
                bar
            end

            """;
        var result = Render(t, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestIndentedIFWithNewlineBeforeText() {
        // no indent; ignore IF indent
        // ignore indent on if-tags on lines by themselves
        const string templates = """
            t(x) ::= <<
            begin
                <if(x)>
            foo
                <endif>
            end
            >>
            """;
        var group = ParseGroup("g.stg", templates);
        var t = group.FindTemplate("t");
        Assert.NotNull(t);
        var ctx = MakeRuntimeContext().WithAttributes(("x", "x"));
        const string expected = """
            begin
            foo
            end
            """;
        var result = Render(t, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestIndentedIFWithEndifNextLine() {
        // use indent and keep newline;
        // ignore indent on if-tags on lines by themselves
        const string templates = """
            t(x) ::= <<
            begin
                <if(x)>foo
                <endif>
            end
            >>
            """;
        var group = ParseGroup("g.stg", templates);
        var t = group.FindTemplate("t");
        Assert.NotNull(t);
        var ctx = MakeRuntimeContext().WithAttributes(("x", "x"));
        const string expected = """
            begin
                foo
            end
            """;
        var result = Render(t, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestIFWithIndentOnMultipleLines() {
        var t = CompileTemplate("""
            begin
               <if(x)>
               foo
               <else>
               bar
               <endif>
            end

            """, "anon", "x");
        const string expected = """
            begin
               bar
            end

            """;
        var ctx = MakeRuntimeContext();
        var result = Render(t, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestIFWithIndentAndExprOnMultipleLines() {
        var t = CompileTemplate("""
            begin
               <if(x)>
               <x>
               <else>
               <y>
               <endif>
            end

            """, "anon", "x", "y");
        var ctx = MakeRuntimeContext().WithAttributes(("y", "y"));
        const string expected = """
            begin
               y
            end

            """;
        var result = Render(t, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestIFWithIndentAndExprWithIndentOnMultipleLines() {
        var t = CompileTemplate("""
            begin
               <if(x)>
                 <x>
               <else>
                 <y>
               <endif>
            end

            """, "anon", "x", "y");
        var ctx = MakeRuntimeContext().WithAttributes(("y", "y"));
        const string expected = """
            begin
                 y
            end

            """;
        var result = Render(t, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestNestedIFWithIndentOnMultipleLines() {
        var t = CompileTemplate("""
            begin
               <if(x)>
                  <if(y)>
                  foo
                  <endif>
               <else>
                  <if(z)>
                  foo
                  <endif>
               <endif>
            end

            """, "anon", ["x", "y", "z"]);
        var ctx = MakeRuntimeContext().WithAttributes(("x", "x"), ("y", "y"));
        const string expected = """
            begin
                  foo
            end

            """; // no indent
        var result = Render(t, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestIfInSubtemplate() {
        var t = CompileTemplate("""
            <names:{n |
               <if(x)>
               <x>
               <else>
               <y>
               <endif>
            }>

            """, "anon", "x", "y");
        var ctx = MakeRuntimeContext().WithAttributes(("names", "Ter"), ("y", "y"));
        const string expected = """
               y


            """;
        var result = Render(t, ctx);
        Assert.Equal(expected, result);
    }

    // ReSharper disable NotAccessedPositionalProperty.Local
    private record Statement(string Kind);
    private record Assignment(string Lhs, string Expression) : Statement("assign");
    private record Conditional(string Condition, Statement[] Statements) : Statement("ifstat");

}
