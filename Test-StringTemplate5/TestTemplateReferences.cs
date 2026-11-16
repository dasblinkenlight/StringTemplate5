using StringTemplate5.Runtime;

namespace Test_StringTemplate5;

public class TestTemplateReferences : AbstractParserTester {

    public TestTemplateReferences(ITestOutputHelper output) : base(output) {
    }

    private void AssertReferences(
        CompiledTemplate template,
        params (TemplateReferenceKind Kind, string? Name)[] expected
    ) {
        Assert.Empty(Errors);
        Assert.Equal(expected, template.References.Select(r => (r.Kind, r.Name)).ToArray());
    }

    [Fact]
    public void TestTemplateCalls() {
        var template = CompileTemplate("<foo()><xs:bar()><super.baz()><(n)()>", "t", "xs", "n");
        AssertReferences(template,
            (TemplateReferenceKind.Template, "foo"),
            (TemplateReferenceKind.Template, "bar"),
            (TemplateReferenceKind.SuperTemplate, "baz"),
            (TemplateReferenceKind.IndirectTemplate, null));
        // references are reported at the name
        Assert.Equal("foo", template.References[0].Token.Text);
    }

    [Fact]
    public void TestRepeatedReferencesAreKeptOnce() {
        // a name called directly and through super resolves differently, so both kinds are kept
        var template = CompileTemplate("<foo()> <xs:foo()><super.foo()><(n)()><xs:(n)()><d.a><d.b>", "t", "xs", "n");
        AssertReferences(template,
            (TemplateReferenceKind.Template, "foo"),
            (TemplateReferenceKind.SuperTemplate, "foo"),
            (TemplateReferenceKind.IndirectTemplate, null),
            (TemplateReferenceKind.DictionaryOrAttribute, "d"));
        // the first occurrence is the one reported
        Assert.Equal(1, template.References[0].Token.Column);
    }

    [Fact]
    public void TestBuiltinFunctionsAndRegionsAreNotReferences() {
        var template = CompileTemplate("<first(xs)><@r()><(xs)>", "t", "xs");
        AssertReferences(template);
    }

    [Fact]
    public void TestDictionaryOrAttributeNames() {
        // parameters are not references; any other name may be a dictionary or a caller's attribute
        var template = CompileTemplate("<a><d.k><rs/typeInit.(a)><p>", "t", "p");
        AssertReferences(template,
            (TemplateReferenceKind.DictionaryOrAttribute, "a"),
            (TemplateReferenceKind.DictionaryOrAttribute, "d"),
            (TemplateReferenceKind.DictionaryOrAttribute, "rs/typeInit"));
    }

    [Fact]
    public void TestOutputOption() {
        // the use of the option is recorded once, at the option; other options are not
        var template = CompileTemplate("<x; separator=\",\", output=\"a\"><x; output=\"b\">", "t", "x");
        AssertReferences(template, (TemplateReferenceKind.Output, null));
        Assert.Equal("output", template.References[0].Token.Text);
    }

    [Fact]
    public void TestSubtemplateReferencesBelongToEnclosingTemplate() {
        var template = CompileTemplate("<xs:{x | <foo(x)><y>}>", "t", "xs");
        AssertReferences(template,
            (TemplateReferenceKind.Template, "foo"),
            (TemplateReferenceKind.DictionaryOrAttribute, "y"));
    }

    [Fact]
    public void TestEmbeddedRegionKeepsItsOwnReferences() {
        var group = ParseGroup("a() ::= \"<@r><foo()><@end><bar()>\"");
        Assert.True(group.TryGetTemplate("a", out var st));
        var template = ((CompiledTemplateInfo)st).Template;
        AssertReferences(template, (TemplateReferenceKind.Template, "bar"));
        AssertReferences(template.RegionTemplates.Single(), (TemplateReferenceKind.Template, "foo"));
    }

}
