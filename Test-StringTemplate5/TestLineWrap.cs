namespace Test_StringTemplate5;

public class TestLineWrap : AbstractParserTester {

    public TestLineWrap(ITestOutputHelper output) : base(output) {
    }

    [Fact]
    public void TestLineWrap1() {
        const string templates = """
            array(values) ::= <<int[] a = { <values; wrap="\n", separator=","> };>>
            """;
        var group = ParseGroup(templates);
        Assert.True(group.TryGetTemplate("array", out var a));
        var ctx = MakeRuntimeContext(newLine: "\n", lineWidth: 40, // force \n as newline
            runtimeVars: MakeRuntimeVariables(("values", new[] {
                3,9,20,2,1,4,6,32,5,6,77,888,2,1,6,32,5,6,77,
                4,9,20,2,1,4,63,9,20,2,1,4,6,32,5,6,77,6,32,5,6,77,
                3,9,20,2,1,4,6,32,5,6,77,888,1,6,32,5
            })));
        const string expected = """
            int[] a = { 3,9,20,2,1,4,6,32,5,6,77,888,
            2,1,6,32,5,6,77,4,9,20,2,1,4,63,9,20,2,1,
            4,6,32,5,6,77,6,32,5,6,77,3,9,20,2,1,4,6,
            32,5,6,77,888,1,6,32,5 };
            """;
        var result = Render(a, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestLineWrapAnchored() {
        const string templates = """
            array(values) ::= <<int[] a = { <values; anchor, wrap, separator=","> };>>
            """;
        var group = ParseGroup(templates);
        Assert.True(group.TryGetTemplate("array", out var a));
        var ctx = MakeRuntimeContext(lineWidth: 40, runtimeVars: MakeRuntimeVariables(
            ("values", new[] {
                3,9,20,2,1,4,6,32,5,6,77,888,2,1,6,32,5,6,77,
                4,9,20,2,1,4,63,9,20,2,1,4,6,32,5,6,77,6,32,5,6,77,
                3,9,20,2,1,4,6,32,5,6,77,888,1,6,32,5
            })));
        const string expected = """
            int[] a = { 3,9,20,2,1,4,6,32,5,6,77,888,
                        2,1,6,32,5,6,77,4,9,20,2,1,4,
                        63,9,20,2,1,4,6,32,5,6,77,6,
                        32,5,6,77,3,9,20,2,1,4,6,32,
                        5,6,77,888,1,6,32,5 };
            """;
        var result = Render(a, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestSubtemplatesAnchorToo() {
        const string templates = """
            array(values) ::= <<{ <values; anchor, separator=", "> }>>
            """;
        var group = ParseGroup(templates);
        var x = CompileTemplate("<\\n>{ <stuff; anchor, separator=\",\\n\"> }<\\n>", "x");
        var ctx = MakeRuntimeContext(lineWidth: 40, runtimeVars: MakeRuntimeVariables(
            ("stuff", "1"),
            ("stuff", "2"),
            ("stuff", "3"),
            ("values", new List<object> { "a", x, "b" })));
        Assert.True(group.TryGetTemplate("array", out var a));
        const string expected = """
            { a, 
              { 1,
                2,
                3 }
              , b }
            """;
        var result = Render(a, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestFortranLineWrap() {
        const string templates = """
            Function(args) ::= <<       FUNCTION line( <args; wrap="\n      c", separator=","> )>>
            """;
        var group = ParseGroup(templates);
        Assert.True(group.TryGetTemplate("Function", out var a));
        var ctx = MakeRuntimeContext(lineWidth: 30,
            runtimeVars: MakeRuntimeVariables(("args", new[] { "a", "b", "c", "d", "e", "f" })));
        const string expected = """
                   FUNCTION line( a,b,c,d,
                  ce,f )
            """;
        var result = Render(a, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestLineWrapWithDiffAnchor() {
        const string templates = """
            array(values) ::= <<int[] a = { <{1,9,2,<values; wrap, separator=",">}; anchor> };>>
            """;
        var group = ParseGroup(templates);
        Assert.True(group.TryGetTemplate("array", out var a));
        var ctx = MakeRuntimeContext(lineWidth: 30, runtimeVars: MakeRuntimeVariables(
            ("values", new[] {
            3,9,20,2,1,4,6,32,5,6,77,888,2,1,6,32,5,6,77,
            4,9,20,2,1,4,63,9,20,2,1,4,6})));
        const string expected = """
            int[] a = { 1,9,2,3,9,20,2,1,4,
                        6,32,5,6,77,888,2,
                        1,6,32,5,6,77,4,9,
                        20,2,1,4,63,9,20,2,
                        1,4,6 };
            """;
        var result = Render(a, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestLineWrapEdgeCase() {
        const string templates = """
            duh(chars) ::= "<chars; wrap={<\n>}>"
            """;
        var group = ParseGroup(templates);
        Assert.True(group.TryGetTemplate("duh", out var a));
        var ctx = MakeRuntimeContext(lineWidth: 3, runtimeVars: MakeRuntimeVariables(
            ("chars", new[] { "a", "b", "c", "d", "e" })));
        // lineWidth==3 implies that we can have 3 characters at most
        const string expected = """
            abc
            de
            """;
        var result = Render(a, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestLineWrapLastCharIsNewline() {
        const string templates = """
            duh(chars) ::= <<
            <chars; wrap="\n">
            >>
            """;
        var group = ParseGroup(templates);
        var ctx = MakeRuntimeContext(lineWidth: 3, runtimeVars: MakeRuntimeVariables(
            ("chars", new[] { "a", "b", "\n", "d", "e" })));
        Assert.True(group.TryGetTemplate("duh", out var a));
        // don't do \n if it's last element anyway
        const string expected = """
            ab
            de
            """;
        var result = Render(a, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestLineWrapCharAfterWrapIsNewline() {
        const string templates = """
            duh(chars) ::= <<
            <chars; wrap="\n">
            >>
            """;
        var group = ParseGroup(templates);
        var ctx = MakeRuntimeContext(lineWidth: 3, runtimeVars: MakeRuntimeVariables(
            ("chars", new[] { "a", "b", "c", "\n", "d", "e" })));
        Assert.True(group.TryGetTemplate("duh", out var a));
        // Once we wrap, we must dump chars as we see them.  A newline right
        // after a wrap is just an "unfortunate" event.  People will expect
        // a newline if it's in the data.
        const string expected = """
            abc

            de
            """;
        var result = Render(a, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestLineWrapForList() {
        const string templates = "duh(data) ::= <<!<data; wrap>!>>";
        var group = ParseGroup(templates);
        var ctx = MakeRuntimeContext(lineWidth: 4, runtimeVars: MakeRuntimeVariables(
            ("data", new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9 })));
        Assert.True(group.TryGetTemplate("duh", out var a));
        const string expected = """
            !123
            4567
            89!
            """;
        var result = Render(a, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestLineWrapForAnonTemplate() {
        const string templates = "duh(data) ::= <<!<data:{v|[<v>]}; wrap>!>>";
        var group = ParseGroup(templates);
        Assert.True(group.TryGetTemplate("duh", out var a));
        var ctx = MakeRuntimeContext(lineWidth: 9,
            runtimeVars: MakeRuntimeVariables(("data", new[] { 1,2,3,4,5,6,7,8,9 })));
        // width=9 is the char '3'; don't break til after ]
        const string expected = """
            ![1][2][3]
            [4][5][6]
            [7][8][9]!
            """;
        var result = Render(a, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestLineWrapForAnonTemplateAnchored() {
        const string templates = "duh(data) ::= <<!<data:{v|[<v>]}; anchor, wrap>!>>";
        var group = ParseGroup(templates);
        Assert.True(group.TryGetTemplate("duh", out var a));
        var ctx = MakeRuntimeContext(lineWidth: 9,
            runtimeVars: MakeRuntimeVariables(("data", new[] { 1,2,3,4,5,6,7,8,9 })));
        const string expected = """
            ![1][2][3]
             [4][5][6]
             [7][8][9]!
            """;
        var result = Render(a, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestLineWrapForNamedTemplateAnchored() {
        const string templates = """
            main(data) ::= <<---<data:print(); wrap="!+\n!">===>>
            print(x) ::= <<<x;wrap>[<i>]>>
            name() ::= "r"
            """;
        var group = ParseGroup(templates);
        Assert.True(group.TryGetTemplate("main", out var st));
        Assert.True(group.TryGetTemplate("name", out var name));
        var ctx = MakeRuntimeContext(lineWidth: 9,
            runtimeVars: MakeRuntimeVariables(("data", Enumerable.Range(0, 9).Select(_ => name))));
        const string expected = """
            ---r[1]r[2]!+
            !r[3]r[4]!+
            !r[5]r[6]!+
            !r[7]r[8]!+
            !r[9]===
            """;
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestLineWrapForAnonTemplateComplicatedWrap() {
        const string templates = """
            top(s) ::= <<  <s>.>>
            str(data) ::= <<!<data:{v|[<v>]}; wrap="!+\n!">!>>
            """;
        var group = ParseGroup(templates);
        Assert.True(group.TryGetTemplate("top", out var t));
        Assert.True(group.TryGetTemplate("str", out var s));
        var ctx = MakeRuntimeContext(lineWidth: 9, runtimeVars: MakeRuntimeVariables(
            ("data", new[] { 1,2,3,4,5,6,7,8,9 }), ("s", s)));
        const string expected = """
              ![1][2]!+
              ![3][4]!+
              ![5][6]!+
              ![7][8]!+
              ![9]!.
            """;
        var result = Render(t, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestIndentBeyondLineWidth() {
        const string templates = """
            duh(chars) ::= <<
                <chars; wrap="\n">
            >>
            """;
        var group = ParseGroup(templates);
        Assert.True(group.TryGetTemplate("duh", out var a));
        var ctx = MakeRuntimeContext(lineWidth: 2, runtimeVars: MakeRuntimeVariables(
            ("chars", new[] { "a", "b", "c", "d", "e" })));
        const string expected = """
                a
                b
                c
                d
                e
            """;
        var result = Render(a, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestIndentedExpr() {
        const string templates = """
            duh(chars) ::= <<
                <chars; wrap="\n">
            >>
            """;
        var group = ParseGroup(templates);
        Assert.True(group.TryGetTemplate("duh", out var a));
        var ctx = MakeRuntimeContext(lineWidth: 6,
            runtimeVars: MakeRuntimeVariables(("chars", new[] { "a", "b", "c", "d", "e" })));
        const string expected = """
                ab
                cd
                e
            """;
        // width=4 spaces + 2 char.
        var result = Render(a, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestNestedIndentedExpr() {
        const string templates = """
            top(d) ::= <<  <d>!>>
            duh(chars) ::= <<
              <chars; wrap="\n">
            >>
            """;
        var group = ParseGroup(templates);

        Assert.True(group.TryGetTemplate("top", out var top));
        Assert.True(group.TryGetTemplate("duh", out var duh));
        var ctx = MakeRuntimeContext(lineWidth: 6,
            runtimeVars: MakeRuntimeVariables(("chars", new[] { "a", "b", "c", "d", "e" }), ("d", duh)));
        const string expected = """
                ab
                cd
                e!
            """;
        // width=4 spaces + 2 char.
        var result = Render(top, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestNestedWithIndentAndTrackStartOfExpr() {
        const string templates = """
            top(d) ::= <<  <d>!>>
            duh(chars) ::= <<
            x: <chars; anchor, wrap="\n">
            >>
            """;
        var group = ParseGroup(templates);
        Assert.True(group.TryGetTemplate("top", out var top));
        Assert.True(group.TryGetTemplate("duh", out var duh));
        var ctx = MakeRuntimeContext(lineWidth: 7, runtimeVars: MakeRuntimeVariables(
            ("chars", new[] { "a", "b", "c", "d", "e" }), ("d", duh)));
        const string expected = """
              x: ab
                 cd
                 e!
            """;
        var result = Render(top, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestLineDoesNotWrapDueToLiteral() {
        const string templates = """
            m(args,body) ::= <<[Fact] public voidfoo(<args; wrap="\n",separator=", ">) throws Ick { <body> }>>
            """;
        var group = ParseGroup(templates);
        Assert.True(group.TryGetTemplate("m", out var a));
        // make it wrap because of ") throws Ick { " literal
        var n = "[Fact] public voidfoo(a, b, c".Length;
        var ctx = MakeRuntimeContext(lineWidth: n,
            runtimeVars: MakeRuntimeVariables(("args", new[] { "a", "b", "c" }), ("body", "i=3;")));
        const string expected =
            "[Fact] public voidfoo(a, b, c) throws Ick { i=3; }";
        var result = Render(a, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestSingleValueWrap() {
        const string templates = """
            m(args,body) ::= <<{ <body; anchor, wrap="\n"> }>>
            """;
        var group = ParseGroup(templates);
        Assert.True(group.TryGetTemplate("m", out var m));
        var ctx = MakeRuntimeContext(lineWidth: 2, runtimeVars: MakeRuntimeVariables(("body", "i=3;")));
        // make it wrap because of ") throws Ick { " literal
        const string expected = """
            { 
              i=3; }
            """;
        var result = Render(m, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestWrapAttributes() {
        const string templates = """
            main() ::= <<
            <[names,phones,salaries]; separator=", ", wrap="\n">
            >>
            """;
        var group = ParseGroup(templates);
        Assert.True(group.TryGetTemplate("main", out var st));
        var ctx = MakeRuntimeContext(lineWidth:8, runtimeVars: MakeRuntimeVariables(
            ("names", "Ter"),
            ("names", "Tom"),
            ("phones", "1"),
            ("phones", "2"),
            ("salaries", "big"),
            ("salaries", "huge")));
        // the space at the end of the separator is dropped on wrap
        const string expecting = """
            Ter, Tom,
            1, 2, big,
            huge
            """;
        Assert.Equal(expecting, Render(st, ctx));
    }

    [Fact]
    public void TestLineWrapInNestedExpr() {
        const string templates = """
            top(arrays) ::= <<Arrays: <arrays>done>>
            array(values) ::= <%int[] a = { <values; anchor, wrap="\n", separator=","> };<\n>%>
            """;
        var group = ParseGroup(templates);
        Assert.True(group.TryGetTemplate("top", out var top));
        Assert.True(group.TryGetTemplate("array", out var a));
        var ctx = MakeRuntimeContext(lineWidth: 40, runtimeVars: MakeRuntimeVariables(
            ("values", new[] {
            3,9,20,2,1,4,6,32,5,6,77,888,2,1,6,32,5,6,77,
            4,9,20,2,1,4,63,9,20,2,1,4,6,32,5,6,77,6,32,5,6,77,
            3,9,20,2,1,4,6,32,5,6,77,888,1,6,32,5}),
            ("arrays", a),
            ("arrays", a))); // Add twice
        const string expected = """
            Arrays: int[] a = { 3,9,20,2,1,4,6,32,5,
                                6,77,888,2,1,6,32,5,
                                6,77,4,9,20,2,1,4,63,
                                9,20,2,1,4,6,32,5,6,
                                77,6,32,5,6,77,3,9,20,
                                2,1,4,6,32,5,6,77,888,
                                1,6,32,5 };
            int[] a = { 3,9,20,2,1,4,6,32,5,6,77,888,
                        2,1,6,32,5,6,77,4,9,20,2,1,4,
                        63,9,20,2,1,4,6,32,5,6,77,6,
                        32,5,6,77,3,9,20,2,1,4,6,32,
                        5,6,77,888,1,6,32,5 };
            done
            """;
        var result = Render(top, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestAnchoredTemplateCallIsIndentedOnce() {
        // b renders inside an anchored subtemplate; its second line must start at the anchor, column 3,
        // whether the anchor is applied while b renders or when its output is written
        const string templates = """
            a() ::= "x: <{<b()>}; anchor>"
            b() ::= <<
            1
            2
            >>
            """;
        var group = ParseGroup(templates);
        Assert.True(group.TryGetTemplate("a", out var st));
        Assert.Equal("x: 1\n   2", Render(st, MakeRuntimeContext(newLine: "\n")));
    }

}

