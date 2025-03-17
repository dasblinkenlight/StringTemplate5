namespace Test_StringTemplate5;

public class TestLists : AbstractParserTester {

    public TestLists(ITestOutputHelper output) : base(output) {
    }

    [Fact]
    public void TestJustCat() {
        var st = CompileTemplate("<[names,phones]>", "t", ["names" , "phones"]);
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(
            ("names", "Ter"),
            ("names", "Tom"),
            ("phones", "1"),
            ("phones", "2")));
        const string expecting = "TerTom12";
        Assert.Equal(expecting, Render(st, ctx));
    }

    [Fact]
    public void TestListLiteralWithEmptyElements() {
        var st = CompileTemplate("""
            <["Ter",,"Jesse"]:{n | <i>:<n>}; separator=", ", null={foo}>
            """, "t");
        const string expecting = "1:Ter, foo, 2:Jesse";
        var ctx = MakeRuntimeContext();
        Assert.Equal(expecting, Render(st, ctx));
    }

    [Fact]
    public void TestListLiteralWithEmptyFirstElement() {
        var st = CompileTemplate("""
            <[,"Ter","Jesse"]:{n | <i>:<n>}; separator=", ", null={foo}>
            """, "t");
        const string expecting = "foo, 1:Ter, 2:Jesse";
        var ctx = MakeRuntimeContext();
        Assert.Equal(expecting, Render(st, ctx));
    }

    [Fact]
    public void TestLength() {
        var st = CompileTemplate("<length([names,phones])>", "t");
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(
            ("names", "Ter"),
            ("names", "Tom"),
            ("phones", "1"),
            ("phones", "2")));
        const string expecting = "4";
        Assert.Equal(expecting, Render(st, ctx));
    }

    [Fact]
    public void TestCat2Attributes() {
        var st = CompileTemplate("<[names,phones]; separator=\", \">", "t");
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(
            ("names", "Ter"),
            ("names", "Tom"),
            ("phones", "1"),
            ("phones", "2")));
        const string expecting = "Ter, Tom, 1, 2";
        Assert.Equal(expecting, Render(st, ctx));
    }

    [Fact]
    public void TestCat2AttributesWithApply() {
        var st = CompileTemplate("<[names,phones]:{a|<a>.}>", "t");
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(
            ("names", "Ter"),
            ("names", "Tom"),
            ("phones", "1"),
            ("phones", "2")));
        const string expecting = "Ter.Tom.1.2.";
        Assert.Equal(expecting, Render(st, ctx));
    }

    [Fact]
    public void TestCat3Attributes() {
        var st = CompileTemplate("<[names,phones,salaries]; separator=\", \">", "t");
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(
            ("names", "Ter"),
            ("names", "Tom"),
            ("phones", "1"),
            ("phones", "2"),
            ("salaries", "big"),
            ("salaries", "huge")));
        const string expecting = "Ter, Tom, 1, 2, big, huge";
        Assert.Equal(expecting, Render(st, ctx));
    }

    [Fact]
    public void TestCatWithTemplateApplicationAsElement() {
        var st = CompileTemplate("<[names:{n|<n>!},phones]; separator=\", \">", "t");
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(
            ("names", "Ter"),
            ("names", "Tom"),
            ("phones", "1"),
            ("phones", "2")));
        const string expecting = "Ter!, Tom!, 1, 2";
        Assert.Equal(expecting, Render(st, ctx));
    }

    [Fact]
    public void TestCatWithIFAsElement() {
        var st = CompileTemplate("<[{<if(names)>doh<endif>},phones]; separator=\", \">", "t");
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(
            ("names", "Ter"),
            ("names", "Tom"),
            ("phones", "1"),
            ("phones", "2")));
        const string expecting = "doh, 1, 2";
        Assert.Equal(expecting, Render(st, ctx));
    }

    [Fact]
    public void TestCatNullValues() {
        // [a, b] must behave like <a><b>; if a==b==null, blank output
        // unless null argument.
        var st = CompileTemplate("<[no,go]; null=\"foo\", separator=\", \">", "t", ["no", "go"]);
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("phones", "1"), ("phones", "2")));
        const string expecting = "foo, foo";
        Assert.Equal(expecting, Render(st, ctx));
    }

    [Fact]
    public void TestCatWithNullTemplateApplicationAsElement() {
        var st = CompileTemplate("<[names:{n|<n>!},\"foo\"]:{a|x}; separator=\", \">", "t", "names");
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(
            ("phones", "1"),
            ("phones", "2")));
        const string expecting = "x";  // only one since template application gives nothing
        Assert.Equal(expecting, Render(st, ctx));
    }

    [Fact]
    public void TestCatWithNestedTemplateApplicationAsElement() {
        var st = CompileTemplate("<[names, [\"foo\",\"bar\"]:{x | <x>!},phones]; separator=\", \">", "t");
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(
            ("names", "Ter"),
            ("names", "Tom"),
            ("phones", "1"),
            ("phones", "2")));
        const string expecting = "Ter, Tom, foo!, bar!, 1, 2";
        Assert.Equal(expecting, Render(st, ctx));
    }

    [Fact]
    public void TestListAsTemplateArgument() {
        const string templates = """
            test(names,phones) ::= "<foo([names,phones])>"
            foo(items) ::= "<items:{a | *<a>*}>"
            """;
        var group = ParseGroup(templates);
        var st = group.FindTemplate("test");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(
            runtimeVars: MakeRuntimeVariables(
                ("names", "Ter"),
                ("names", "Tom"),
                ("phones", "1"),
                ("phones", "2")),
            templateLookup: group);
        const string expecting = "*Ter**Tom**1**2*";
        var result = Render(st, ctx);
        Assert.Equal(expecting, result);
    }

    [Fact]
    public void TestListWithTwoEmptyListsCollapsesToEmptyList() {
        var st = CompileTemplate( "<[[],[]]:{x | <x>!}; separator=\", \">", "t");
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("names", "Ter"), ("names", "Tom")));
        Assert.Equal(string.Empty, Render(st, ctx));
    }

}
