namespace Test_StringTemplate5;

public class TestSubtemplates : AbstractParserTester {

    public TestSubtemplates(ITestOutputHelper output) : base(output) {
    }

    [Fact]
    public void TestSimpleIteration() {
        const string templates = """
            test(names) ::= "<names:{n|<n>}>!"
            """;
        var group = ParseGroup(templates);
        var st = group.FindTemplate("test");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(
            ("names", "Ter"), ("names", "Tom"), ("names", "Sumana")));
        const string expected = "TerTomSumana!";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestMapIterationIsByKeys() {
        const string templates = """
            test(emails) ::= "<emails:{n|<n>}>!"
            """;
        var group = ParseGroup(templates);
        var st = group.FindTemplate("test");
        Assert.NotNull(st);
        var emails = new Dictionary<string,string> {
            ["parrt"] = "Ter",
            ["tombu"] = "Tom",
            ["dmose"] = "Dan"
        };
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("emails", emails)));
        const string expected = "parrttombudmose!";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestSimpleIterationWithArg() {
        const string templates = """
            test(names) ::= "<names:{n | <n>}>!"
            """;
        var group = ParseGroup(templates);
        var st = group.FindTemplate("test");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(
            ("names", "Ter"), ("names", "Tom"), ("names", "Sumana")));
        const string expected = "TerTomSumana!";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestNestedIterationWithArg() {
        const string templates = """
            test(users) ::= "<users:{u | <u.id:{id | <id>=}><u.name>}>!"
            """;
        var group = ParseGroup(templates);
        var st = group.FindTemplate("test");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(
            ("users", new User(1, "parrt")),
            ("users", new User(2, "tombu")),
            ("users", new User(3, "sri"))));
        const string expected = "1=parrt2=tombu3=sri!";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestSubtemplateAsDefaultArg() {
        const string templates = """
            t(x,y={<x:{s|<s><s>}>}) ::= <<
            x: <x>
            y: <y>
            >>
            """;
        var group = ParseGroup(templates);
        var st = group.FindTemplate("t");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("x", "a")));
        const string expected = """
            x: a
            y: aa
            """;
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestParallelAttributeIteration() {
        const string template = "<names,phones,salaries:{n,p,s | <n>@<p>: <s>\n}>";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(
            ("names", "Ter"),
            ("names", "Tom"),
            ("phones", "1"),
            ("phones", "2"),
            ("salaries", "big"),
            ("salaries", "huge")));
        const string expected = """
            Ter@1: big
            Tom@2: huge

            """;
        var result = Render(template, ["names", "phones", "salaries"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestParallelAttributeIterationWithNullValue() {
        const string template = "<names,phones,salaries:{n,p,s | <n>@<p>: <s>\n}>";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(
            ("names", "Ter"),
            ("names", "Tom"),
            ("names", "Sriram"),
            ("phones", new List<string?> { "1", null, "3" }),
            ("salaries", "big"),
            ("salaries", "huge"),
            ("salaries", "enormous")));
        const string expected = """
            Ter@1: big
            Tom@: huge
            Sriram@3: enormous

            """;
        var result = Render(template, ["names", "phones", "salaries"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestParallelAttributeIterationHasI() {
        const string template = "<names,phones,salaries:{n,p,s | <i0>. <n>@<p>: <s>\n}>";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(
            ("names", "Ter"),
            ("names", "Tom"),
            ("phones", "1"),
            ("phones", "2"),
            ("salaries", "big"),
            ("salaries", "huge")));
        const string expected = """ 
           0. Ter@1: big
           1. Tom@2: huge

           """;
        var result = Render(template, ["names", "phones", "salaries"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestParallelAttributeIterationWithDifferentSizes() {
        const string template = "<names,phones,salaries:{n,p,s | <n>@<p>: <s>}; separator=\", \">";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(
            ("names", "Ter"),
            ("names", "Tom"),
            ("names", "Sriram"),
            ("phones", "1"),
            ("phones", "2"),
            ("salaries", "big")));
        const string expected = "Ter@1: big, Tom@2: , Sriram@: ";
        var result = Render(template, ["names", "phones", "salaries"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestParallelAttributeIterationWithSingletons() {
        const string template = "<names,phones,salaries:{n,p,s | <n>@<p>: <s>}; separator=\", \">";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(
            ("names", "Ter"),
            ("phones", "1"),
            ("salaries", "big")));
        const string expected = "Ter@1: big";
        var result = Render(template, ["names", "phones", "salaries"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestParallelAttributeIterationWithDifferentSizesTemplateRefInsideToo() {
        const string templates = """
            page(names,phones,salaries) ::=
            	<< <names,phones,salaries:{n,p,s | <value(n)>@<value(p)>: <value(s)>}; separator=", "> >>
            value(x) ::= "<if(!x)>n/a<else><x><endif>"
            """;
        var group = ParseGroup(templates);
        var st = group.FindTemplate("page");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(
            runtimeVars: MakeRuntimeVariables(
                ("names", "Ter"),
                ("names", "Tom"),
                ("names", "Sriram"),
                ("phones", "1"),
                ("phones", "2"),
                ("salaries", "big")),
            templateLookup: group);
        const string expected = " Ter@1: big, Tom@2: n/a, Sriram@n/a: n/a ";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData(new[] { 1, 2, 3 }, "hi hi hi ")] // multiple values
    [InlineData(10, "hi ")] // single value
    public void TestEvalTemplateIteratingSubtemplateInTemplateFromAnotherGroup(object mValue, string expected) {
        const string innerGroupTemplates = """
            test(m) ::= "<m:samegroup()>"
            samegroup(x) ::= "hi "
            """;
        var innerGroup = ParseGroup(innerGroupTemplates);
        var st = innerGroup.FindTemplate("test");
        Assert.NotNull(st);
        const string outerGroupTemplates = "errorMessage(x) ::= \"<x>\"";
        var outerGroup = ParseGroup(outerGroupTemplates);
        var outerST = outerGroup.FindTemplate("errorMessage");
        Assert.NotNull(outerST);
        var ctx = MakeRuntimeContext(
            runtimeVars: MakeRuntimeVariables(("m", mValue), ("x", st)),
            templateLookup: innerGroup);
        var result = Render(outerST, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestEvalSTFromAnotherGroup() {
        const string innerGroupTemplates = """
            bob() ::= "inner"
            """;
        var innerGroup = ParseGroup(innerGroupTemplates);
        var st = innerGroup.FindTemplate("bob");
        Assert.NotNull(st);
        // "bob" should not be visible to test() in innerGroup
        const string outerGroupTemplates = """
            errorMessage(x) ::= "<x>"
            bob() ::= "outer"
            """;
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("x", st)), templateLookup: innerGroup);
        var outerGroup = ParseGroup(outerGroupTemplates);
        var outerST = outerGroup.FindTemplate("errorMessage");
        Assert.NotNull(outerST);
        const string expected = "inner";
        var result = Render(outerST, ctx);
        Assert.Equal(expected, result);
    }

}
