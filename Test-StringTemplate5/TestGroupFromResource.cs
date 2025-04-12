namespace Test_StringTemplate5;

public class TestGroupFromResource : AbstractParserTester {

    public TestGroupFromResource(ITestOutputHelper output) : base(output) {
    }

    [Fact]
    public void TestGroupFileFromResource() {
        var lookup = MakeResourceLookup();
        var group = lookup.FindGroup("sample.stg");
        Assert.NotNull(group);
        var st = group.FindTemplate("a");
        Assert.NotNull(st);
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
        var st = lookup.FindTemplate("invalid");
        Assert.Null(st);
        Assert.Equal(
            [" 0:-1: file /invalid.st must contain template with matching name; got: somethingOtherThanInvalid"],
            Errors);
    }

    [Fact]
    public void TestGroupFromIndividualResourceFiles() {
        var lookup = MakeResourceLookup();
        var group = lookup.FindGroup("dir1");
        Assert.NotNull(group);
        var st = group.FindTemplate("t");
        Assert.NotNull(st);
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

}
