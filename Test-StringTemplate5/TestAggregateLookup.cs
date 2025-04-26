using StringTemplate5;
using StringTemplate5.Runtime;

namespace Test_StringTemplate5;

public class TestAggregateLookup : AbstractParserTester {

    public TestAggregateLookup(ITestOutputHelper output) : base(output) {
    }

    private ITemplateLookup MakeAggregateLookup(string resourceRoot = "agg") {
        var resLookup = MakeResourceLookup("rs", resourceRoot);
        var fileLookup = MakeFilesystemLookup("fs");
        var lookup = new TemplateLookupAggregate();
        lookup.RegisterLookup(fileLookup);
        lookup.RegisterLookup(resLookup);
        return lookup;
    }

    [Fact]
    public void TestLookupFileFromResource() {
        const string templates = "supp() ::= <<from-file>>";
        WriteFile("filefromres.stg", templates);
        var lookup = MakeAggregateLookup();
        var st = lookup.FindTemplate("rs/filefromres/main");
        Assert.NotNull(st);
        const string expected = "from-file";
        var ctx = MakeRuntimeContext();
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestLookupResourceFromFile() {
        const string templates = """
            import "rs/resfromfile.stg"
            main() ::= "<supp()>"
            """;
        WriteFile("filefromres.stg", templates);
        var lookup = MakeAggregateLookup();
        var st = lookup.FindTemplate("fs/filefromres/main");
        Assert.NotNull(st);
        const string expected = "from-resource";
        var ctx = MakeRuntimeContext();
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestLookupDictFromFile() {
        const string templates = """
            var(type,w,name) ::= "<type> <name> = <rs/typeInit.(type)>;"
            """;
        WriteFile("var.st", templates);
        var lookup = MakeAggregateLookup("dict");
        var st = lookup.FindTemplate("fs/var");
        Assert.NotNull(st);
        const string expected = "long y = 0LL;";
        var ctx = MakeRuntimeContext(
            runtimeVars: MakeRuntimeVariables(("w", "L"), ("type", "long"), ("name", "y")));
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestFileLookupRootDoesNotExist() {
        Assert.Throws<ArgumentException>(() => MakeFilesystemLookup("fs", "doesNotExist"));
    }

    [Fact]
    public void TestFileLookupGroupDirectoryDoesNotExist() {
        var lookup = MakeFilesystemLookup("fs");
        Assert.Null(lookup.FindGroup("fs/doesNotExist"));
    }

    [Fact]
    public void TestResourceLookupRootDoesNotExist() {
        Assert.Throws<ArgumentException>(() => MakeResourceLookup("rs", "doesNotExist"));
    }

    [Fact]
    public void TestResourceLookupGroupDirectoryWithNoTemplates() {
        var lookup = MakeResourceLookup("rs");
        Assert.NotNull(lookup.FindGroup("rs/agg"));
    }

    [Fact]
    public void TestResourceLookupEmptyTemplateName() {
        var lookup = MakeResourceLookup("rs");
        Assert.Null(lookup.FindTemplate("rs/"));
    }

    [Fact]
    public void TestResourceLookupEmptyGroupName() {
        var lookup = MakeResourceLookup("rs");
        Assert.Null(lookup.FindGroup("rs/"));
    }

}
