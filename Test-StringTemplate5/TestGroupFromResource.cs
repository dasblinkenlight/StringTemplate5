using StringTemplate5;
using StringTemplate5.Runtime;

namespace Test_StringTemplate5;

public class TestGroupFromResource : AbstractParserTester {

    public TestGroupFromResource(ITestOutputHelper output) : base(output) {
    }

    [Fact]
    public void TestGroupFileFromResource() {
        var lookup = MakeResourceLookup();
        var group = lookup.FindGroup("sample.stg");
        Assert.NotNull(group);
        Assert.True(group.TryGetTemplate("a", out var st));
        const string expected = "foo-Ter : bar-Ter";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("x", "Ter")));
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestValidTemplateFromResource() {
        var lookup = MakeResourceLookup();
        var st = lookup.FindTemplate("top");
        Assert.NotNull(st);
        const string expected = """
            RRR###TT-Ter-TT
            PPP$$$QQQ
            """;
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("x", "Ter")));
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestInvalidTemplateFromResource() {
        var lookup = MakeResourceLookup();
        // the file is in a folder of its own, so that reading the root folder for the other tests does not report it
        var st = lookup.FindTemplate("invalid/invalid");
        Assert.Null(st);
        Assert.Equal(
            [" 0:-1: file /invalid/invalid.st must contain template with matching name; got: somethingOtherThanInvalid"],
            Errors);
    }

    [Fact]
    public void TestGroupFromIndividualResourceFiles() {
        var lookup = MakeResourceLookup();
        var group = lookup.FindGroup("dir1");
        Assert.NotNull(group);
        Assert.True(group.TryGetTemplate("t", out var st));
        const string expected = "TT-Super-TT";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("x", "Super")));
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestGroupReferencingDictionary() {
        var lookup = MakeResourceLookup("", "dict");
        var st = lookup.FindTemplate("var");
        Assert.NotNull(st);
        const string expected = "int x = 0L;";
        var ctx = MakeRuntimeContext(
            runtimeVars: MakeRuntimeVariables(("w", "L"), ("type", "int"), ("name", "x")));
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestInvalidImport() {
        var lookup = MakeResourceLookup("rs");
        var group = lookup.FindGroup("rs/invalid_import");
        Assert.NotNull(group);
        Assert.Equal(["rs/ 0:-1: can't find template(s) in import \"does/not/exist\""], Errors);
    }

    [Fact]
    public void TestNestedResourceFolderAsGroup() {
        // a resource folder two levels deep can be read as a group
        var lookup = MakeResourceLookup("rs");
        var group = lookup.FindGroup("rs/nested/sub");
        Assert.NotNull(group);
        Assert.True(group.TryGetTemplate("x", out var st));
        Assert.Equal("[sub y]", Render(st, MakeRuntimeContext()));
    }

    [Fact]
    public void TestStandaloneTemplateInNestedResourceFolderCallsSibling() {
        // a standalone template in a nested resource folder resolves calls from its own folder
        var lookup = MakeResourceLookup("rs");
        var st = lookup.FindTemplate("rs/nested/sub/x");
        Assert.NotNull(st);
        Assert.Equal("[sub y]", Render(st, MakeRuntimeContext()));
    }

    [Fact]
    public void TestResourceLookupWithoutLogicalName() {
        var lookup = new TemplateLookupResource($"{GetType().Namespace}.TestResources", new CollectingErrorListener());
        Assert.NotNull(lookup.FindTemplate("dict/var"));
    }

    [Fact]
    public void TestResourceFolderWithTemplatesAndDictionaries() {
        // a resource folder read as a group sorts its templates and dictionaries by extension
        var lookup = MakeResourceLookup("rs");
        var group = lookup.FindGroup("rs/dict");
        Assert.NotNull(group);
        Assert.True(group.TryGetTemplate("var", out _));
        Assert.True(group.TryGetDictionary("typeInit", out _));
    }

}
