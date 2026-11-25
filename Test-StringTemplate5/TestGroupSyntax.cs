using StringTemplate5;

namespace Test_StringTemplate5;

public class TestGroupSyntax : AbstractParserTester {

    public TestGroupSyntax(ITestOutputHelper output) : base(output) {
    }

    [Fact]
    public void TestSimpleGroup() {
        const string templates = "t() ::= <<foo>>";
        var group = ParseGroup(templates);
        const string expected = """
            t() ::= <<
            foo
            >>

            """;
        var result = group.Description;
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestAlias() {
        const string templates = """
            t() ::= <<foo>>
            w ::= t
            """;
        var group = ParseGroup(templates);
        Assert.True(group.TryGetTemplate("w", out var st));
        const string expected = "foo";
        var ctx = MakeRuntimeContext();
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestAliasRedefine() {
        const string templates = """
            t() ::= <<foo>>
            w() ::= <<bar>>
            w ::= t
            """;
        ParseGroup(templates);
        Assert.Equal(["<str> 3:6: redefinition of template w"], Errors);
    }

    [Fact]
    public void TestAliasUndefined() {
        const string templates = """
            t() ::= <<foo>>
            w ::= q
            """;
        ParseGroup(templates);
        Assert.Equal(["<str> 2:0: cannot alias q to undefined template: w"], Errors);
    }

    [Fact]
    public void TestEscapedQuote() {
        // setTest(ranges) ::= "<ranges; separator=\"||\">"
        // has to unescape the strings.
        const string templates = "setTest(ranges) ::= \"<ranges; separator=\\\"||\\\">\"";
        var group = ParseGroup(templates);
        const string expected = """
            setTest(ranges) ::= <<
            <ranges; separator="||">
            >>

            """;
        var result = group.Description;
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestMultiTemplates() {
        const string templates = """
            ta(x) ::= "[<x>]"
            duh() ::= <<hi there>>
            wow() ::= <<last>>
            """;
        var group = ParseGroup(templates);
        const string expected = """
            ta(x) ::= <<
            [<x>]
            >>
            duh() ::= <<
            hi there
            >>
            wow() ::= <<
            last
            >>

            """;
        var result = group.Description;
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestSetDefaultDelimiters() {
        const string templates = """
            delimiters "<", ">"
            ta(x) ::= "[<x>]"
            """;
        var group = ParseGroup(templates);
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("x", "hi")));
        Assert.True(group.TryGetTemplate("ta", out var st));
        const string expected = "[hi]";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestSetNonDefaultDelimiters() {
        const string templates = """
            delimiters "%", "%"
            ta(x) ::= "[%x%]"
            """;
        var group = ParseGroup(templates);
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("x", "hi")));
        Assert.True(group.TryGetTemplate("ta", out var st));
        const string expected = "[hi]";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestAnonTemplateWithNonDefaultDelimiters() {
        const string templates = """
            delimiters "%", "%"
            ta(x,y) ::= "[%x%][%{%y%}%]"
            """;
        var group = ParseGroup(templates);
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("x", "hi"), ("y", "bye")));
        Assert.True(group.TryGetTemplate("ta", out var st));
        const string expected = "[hi][bye]";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestSingleTemplateWithArgs() {
        const string templates = "t(a,b) ::= \"[<a>]\"";
        var group = ParseGroup(templates);
        const string expected = """
            t(a,b) ::= <<
            [<a>]
            >>

            """;
        var result = group.Description;
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestDefaultValues() {
        const string templates = "t(a={def1},b=\"def2\") ::= \"[<a>]\"";
        var group = ParseGroup(templates);
        const string expected = """
            t(a={def1},b="def2") ::= <<
            [<a>]
            >>

            """;
        var result = group.Description;
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestDefaultValues2() {
        const string templates = "t(x, y, a={def1}, b=\"def2\") ::= \"[<a>]\"";
        var group = ParseGroup(templates);
        const string expected = """
            t(x,y,a={def1},b="def2") ::= <<
            [<a>]
            >>

            """;
        var result = group.Description;
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestDefaultValueTemplateWithArg() {
        const string templates = "t(a={x | 2*<x>}) ::= \"[<a>]\"";
        var group = ParseGroup(templates);
        const string expected ="""
           t(a={x | 2*<x>}) ::= <<
           [<a>]
           >>

           """;
        var result = group.Description;
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestDefaultValueTemplateNonDefaultDelimiters() {
        const string templates = """
            delimiters "%", "%"
            t(a={x | 2*%x%}) ::= "[%a%]"
            """;
        var group = ParseGroup(templates);
        const string expected ="""
           t(a={x | 2*%x%}) ::= <<
           [%a%]
           >>

           """;
        var result = group.Description;
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestDefaultValueBehaviorTrue() {
        const string templates = """
            t(a=true) ::= <<
            <a><if(a)>+<else>-<endif>
            >>
            """;
        var group = ParseGroup(templates);
        var ctx = MakeRuntimeContext();
        Assert.True(group.TryGetTemplate("t", out var st));
        const string expected = "true+";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestDefaultValueBehaviorFalse() {
        const string templates = """
            t(a=false) ::= <<
            <a><if(a)>+<else>-<endif>
            >>
            """;
        var group = ParseGroup(templates);
        var ctx = MakeRuntimeContext();
        Assert.True(group.TryGetTemplate("t", out var st));
        const string expected = "false-";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestDefaultValueBehaviorEmptyTemplate() {
        const string templates = """
            t(a={}) ::= <<
            <a><if(a)>+<else>-<endif>
            >>
            """;
        var group = ParseGroup(templates);
        var ctx = MakeRuntimeContext();
        Assert.True(group.TryGetTemplate("t", out var st));
        const string expected = "+";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestDefaultValueBehaviorEmptyList() {
        const string templates = """
            t(a=[]) ::= <<
            <a><if(a)>+<else>-<endif>
            >>
            """;
        var group = ParseGroup(templates);
        var ctx = MakeRuntimeContext();
        Assert.True(group.TryGetTemplate("t", out var st));
        const string expected = "-";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestNestedTemplateInGroupFile() {
        const string templates = "t(a) ::= \"<a:{x | <x:{y | <y>}>}>\"";
        var group = ParseGroup(templates);
        const string expected = """
            t(a) ::= <<
            <a:{x | <x:{y | <y>}>}>
            >>

            """;
        var result = group.Description;
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestNestedDefaultValueTemplate() {
        const string templates = "t(a={x | <x:{y|<y>}>}) ::= \"ick\"";
        var group = ParseGroup(templates);
        const string expected = """
            t(a={x | <x:{y|<y>}>}) ::= <<
            ick
            >>
            
            """;
        var result = group.Description;
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestNestedDefaultValueTemplateWithEscapes() {
        const string templates = """
            t(a={x | \< <x:{y|<y>\}}>}) ::= "[<a>]"
            """;
        var group = ParseGroup(templates);
        const string expected = """
            t(a={x | \< <x:{y|<y>\}}>}) ::= <<
            [<a>]
            >>

            """;
        var result = group.Description;
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestMessedUpTemplateDoesntCauseRuntimeError() {
        const string templates = """
            main(p) ::= <<
            <f(x="abc")>
            >>

            f() ::= <<
            <x>
            >>
            """;
        var group = ParseGroup(templates);
        var ctx = MakeRuntimeContext();
        Assert.True(group.TryGetTemplate("main", out var st));
        Render(st, ctx, expectErrors: true);
        string[] expected = [
            "passed 1 arg(s) to template f with 0 declared arg(s)",
            "attribute x isn't defined"];
        Assert.Equal(expected, Errors);
    }

    [Fact]
    public void TestMissingTemplateCausesRuntimeError() {
        const string templates = "main(p) ::= << <f()> >>";
        var group = ParseGroup(templates);
        var ctx = MakeRuntimeContext();
        Assert.True(group.TryGetTemplate("main", out var st));
        Render(st, ctx, expectErrors: true);
        Assert.Equal(["no such template: f"], Errors);
    }

    [Fact]
    public void TestMissingTemplateUsedAsValueCausesRuntimeError() {
        // a call used as a value runs into a string; a missing template gives an empty one
        const string templates = """
            main() ::= "<g(f())>"
            g(x) ::= "[<x>]"
            """;
        var group = ParseGroup(templates);
        var ctx = MakeRuntimeContext();
        Assert.True(group.TryGetTemplate("main", out var st));
        Assert.Equal("[]", Render(st, ctx, expectErrors: true));
        Assert.Equal(["no such template: f"], Errors);
    }

    [Fact]
    public void TestZipRotateExtraArgs() {
        const string templates = """
            main(x, y) ::= <<
            < x, y : a("#"), b("@"), c("$") : d("RRR") >
            >>
            a(z, x, y) ::= "A(<x>~<y>~<z>)"
            b(z, x, y) ::= "B(<x>+<y>+<z>)"
            c(z, x, y) ::= "C(<x>-<y>-<z>)"
            d(y, x) ::= <<
            D(<x>|<y>)

            >>
            """;
        var group = ParseGroup(templates);
        var ctx = MakeRuntimeContext(
            runtimeVars: MakeRuntimeVariables(
                ("x", "1"), ("x", "2"), ("x", "3"), ("x", "4"), ("x", "5"), ("x", "6"),
                ("y", "a"), ("y", "s"), ("y", "d"), ("y", "f")));
        const string expected = """
            D(A(1~a~#)|RRR)
            D(B(2+s+@)|RRR)
            D(C(3-d-$)|RRR)
            D(A(4~f~#)|RRR)
            D(B(5++@)|RRR)
            D(C(6--$)|RRR)

            """;
        Assert.True(group.TryGetTemplate("main", out var st));
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData("x=\"a\"", "[a1-a2-]")]
    [InlineData("y=\"a\"", "[1a-2a-]")]
    [InlineData("y=\"b\", x=\"a\"", "[ab1ab2]")]
    public void TestMapWithNamedExtraArgs(string args, string expected) {
        // named arguments go to their parameters, and the mapped value fills the first parameter left
        var templates = $$"""
            main(xs) ::= <<[<xs:t({{args}})>]>>
            t(x, y, z="-") ::= "<x><y><z>"
            """;
        var group = ParseGroup(templates);
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("xs", new[] { "1", "2" })));
        Assert.True(group.TryGetTemplate("main", out var st));
        Assert.Equal(expected, Render(st, ctx));
    }

    [Fact]
    public void TestCompileWithDefaultErrorListener() {
        const string templates = """
            one() ::= "<if(notThere)>fail<else>works<endif>"
            main() ::= "<unclosedTemplate"
            """;
        var group = ParseGroup(templates, new DefaultTemplateErrorListener());
        var ctx = MakeRuntimeContext(errorListener: new DefaultTemplateErrorListener());
        const string expected= "works";
        Assert.True(group.TryGetTemplate("one", out var st));
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
        // with DefaultTemplateErrorListener runtime errors are ignored
        Assert.Equal([], Errors);
    }

    [Fact]
    public void TestImportGroup() {
        const string templates1 = """
            main(p) ::= <<
            <p><super.f(x="abc")><p>
            >>
            f() ::= "ignored"
            """;
        const string templates2 = "f(x) ::= <<-<x>->>";
        var group1 = ParseGroup(templates1);
        var group2 = ParseGroup(templates2);
        group1.ImportTemplates(group2);
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("p", "xyz")));
        Assert.True(group1.TryGetTemplate("main", out var st));
        const string expected = "xyz-abc-xyz";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestReferenceMissingImportedGroupError() {
        const string templates1 = """
            main(p) ::= <<
            <p><super.f(x="abc")><p>
            >>
            f() ::= "ignored"
            """;
        const string templates2 = "g(x) ::= <<>>";
        var group1 = ParseGroup(templates1);
        var group2 = ParseGroup(templates2);
        group1.ImportTemplates(group2);
        var ctx = MakeRuntimeContext();
        Assert.True(group1.TryGetTemplate("main", out var st));
        Render(st, ctx, expectErrors: true);
        Assert.Equal(["no such template: super.f"], Errors);
    }

    [Fact]
    public void TestPassInvalidNamedArgumentError() {
        const string templates = """
            main(p) ::= <<
            <p><f(y="a")><p>
            >>
            f(x) ::= ""
            """;
        var group = ParseGroup(templates);
        var ctx = MakeRuntimeContext();
        Assert.True(group.TryGetTemplate("main", out var st));
        Render(st, ctx, expectErrors: true);
        Assert.Equal(["argument name does not match argument names in template: y"], Errors);
    }

    [Fact]
    public void TestPublicModifier() {
        const string templates = """
            public page(title) ::= "<title>"
            helper() ::= "h"
            public home ::= page
            other ::= helper
            public colors ::= ["red":"r"]
            public none ::= []
            sizes ::= ["big":"b"]
            """;
        var group = ParseGroup(templates);
        Assert.Empty(Errors);
        Assert.True(group.PublicTemplates.SetEquals(["page", "home"]));
        Assert.True(group.PublicDictionaries.SetEquals(["colors", "none"]));
        // unmarked definitions are still read
        Assert.True(group.TryGetTemplate("helper", out _));
        Assert.True(group.TryGetTemplate("other", out _));
        Assert.True(group.TryGetDictionary("sizes", out _));
    }

    [Theory]
    [InlineData("public() ::= \"x\"")]
    [InlineData("foo() ::= \"x\"\npublic ::= foo")]
    public void TestTemplateNamedPublic(string templates) {
        // "public" is a modifier only in front of a name
        var group = ParseGroup(templates);
        Assert.Empty(Errors);
        Assert.True(group.TryGetTemplate("public", out _));
        Assert.Empty(group.PublicTemplates);
    }

    [Fact]
    public void TestDictionaryNamedPublic() {
        var group = ParseGroup("public ::= [\"k\":\"v\"]");
        Assert.Empty(Errors);
        Assert.True(group.TryGetDictionary("public", out _));
        Assert.Empty(group.PublicDictionaries);
    }

    [Fact]
    public void TestPublicTemplateNamedPublic() {
        var group = ParseGroup("public public() ::= \"x\"");
        Assert.Empty(Errors);
        Assert.True(group.PublicTemplates.SetEquals(["public"]));
    }

    [Fact]
    public void TestPublicRegionIsSyntaxError() {
        ParseGroup("a() ::= \"x\"\npublic @a.r() ::= \"y\"");
        Assert.NotEmpty(Errors);
    }

    [Fact]
    public void TestPublicDeclaration() {
        // a declaration makes a name public without defining it, e.g. for an imported template
        const string templates = """
            public page
            foo() ::= "x"
            public foo
            public bar
            """;
        var group = ParseGroup(templates);
        Assert.Empty(Errors);
        Assert.True(group.PublicTemplates.SetEquals(["page", "foo", "bar"]));
        Assert.True(group.TryGetTemplate("foo", out _));
        Assert.False(group.TryGetTemplate("page", out _));
    }

    [Fact]
    public void TestPublicDeclarationBeforeTemplateNamedPublic() {
        var group = ParseGroup("public page\npublic() ::= \"x\"");
        Assert.Empty(Errors);
        Assert.True(group.PublicTemplates.SetEquals(["page"]));
        Assert.True(group.TryGetTemplate("public", out _));
    }

    [Fact]
    public void TestDeclarationWithoutPublicIsSyntaxError() {
        ParseGroup("foo bar");
        Assert.NotEmpty(Errors);
    }

}
