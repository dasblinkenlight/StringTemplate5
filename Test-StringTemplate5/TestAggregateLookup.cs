using StringTemplate5.Runtime;

namespace Test_StringTemplate5;

public class TestAggregateLookup : AbstractParserTester {

    public TestAggregateLookup(ITestOutputHelper output) : base(output) {
    }

    private TemplateLookupAggregate MakeAggregateLookup(string resourceRoot = "agg") {
        var resLookup = MakeResourceLookup("rs", resourceRoot);
        var fileLookup = MakeFilesystemLookup("fs");
        var lookup = new TemplateLookupAggregate(fileLookup, resLookup);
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
    public void TestRootTemplateCallsSiblingWithLogicalName() {
        // templates in the root folder of a named lookup belong to its root group,
        // so they can call each other by their short names
        WriteFile("a.st", "a() ::= \"[<b()>]\"");
        WriteFile("b.st", "b() ::= \"root b\"");
        var lookup = MakeFilesystemLookup("fs");
        var st = lookup.FindTemplate("fs/a");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext();
        Assert.Equal("[root b]", Render(st, ctx));
    }

    [Fact]
    public void TestRootTemplateSeesRootDictionaryWithLogicalName() {
        // dictionaries in the root folder of a named lookup belong to its root group
        WriteFile("a.st", "a() ::= \"[<d.k>]\"");
        WriteFile("d.std", "d ::= [\"k\":\"root value\"]");
        var lookup = MakeFilesystemLookup("fs");
        var st = lookup.FindTemplate("fs/a");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext();
        Assert.Equal("[root value]", Render(st, ctx));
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

    [Fact]
    public void TestDictionaryInGroupDirectory() {
        // dictionaries in a group folder are stored under their short names
        WriteFile(Path.Combine("d1", "a.st"), "a() ::= \"[<d.k>]\"");
        WriteFile(Path.Combine("d1", "d.std"), "d ::= [\"k\":\"group value\"]");
        var lookup = MakeFilesystemLookup();
        var group = lookup.FindGroup("d1");
        Assert.NotNull(group);
        Assert.True(group.TryGetDictionary("d", out _));
        Assert.True(group.TryGetTemplate("a", out var st));
        var ctx = MakeRuntimeContext();
        Assert.Equal("[group value]", Render(st, ctx));
    }

    [Fact]
    public void TestDictionaryLookupIsCached() {
        WriteFile("d.std", "d ::= [\"k\":\"v\"]");
        var lookup = MakeFilesystemLookup();
        var first = lookup.FindDictionary("d");
        Assert.NotNull(first);
        Assert.Same(first, lookup.FindDictionary("d"));
    }

    [Fact]
    public void TestGroupDictionaryFallsBackOnRootLookup() {
        // a group asked for a dictionary it does not hold falls back on the lookup it came from
        WriteFile(Path.Combine("d1", "a.st"), "a() ::= \"a\"");
        WriteFile("d.std", "d ::= [\"k\":\"root value\"]");
        var lookup = MakeFilesystemLookup();
        var group = lookup.FindGroup("d1");
        Assert.NotNull(group);
        Assert.True(group.TryGetDictionary("d", out var dict));
        Assert.Equal("root value", dict.GetValueOrDefault("k", "k"));
    }

    [Fact]
    public void TestResourceLookupGroupDirectoryDoesNotExist() {
        var lookup = MakeResourceLookup("rs");
        Assert.Null(lookup.FindGroup("rs/doesNotExist"));
    }

    [Fact]
    public void TestGroupFindsSubfolderTemplateWithLogicalName() {
        // a group from a named lookup finds templates in its subfolders by relative name
        WriteFile(Path.Combine("d1", "a.st"), "a() ::= \"a\"");
        WriteFile(Path.Combine("d1", "sub", "b.st"), "b() ::= \"sub b\"");
        var lookup = MakeFilesystemLookup("fs");
        var group = lookup.FindGroup("fs/d1");
        Assert.NotNull(group);
        Assert.True(group.TryGetTemplate("sub/b", out var st));
        Assert.Equal("sub b", Render(st, MakeRuntimeContext()));
    }

    [Fact]
    public void TestGroupFindsGroupFileTemplateWithLogicalName() {
        // a group from a named lookup finds templates in group files inside its folder
        WriteFile(Path.Combine("d1", "a.st"), "a() ::= \"a\"");
        WriteFile(Path.Combine("d1", "g.stg"), "c() ::= \"group file c\"\n");
        var lookup = MakeFilesystemLookup("fs");
        var group = lookup.FindGroup("fs/d1");
        Assert.NotNull(group);
        Assert.True(group.TryGetTemplate("g/c", out var st));
        Assert.Equal("group file c", Render(st, MakeRuntimeContext()));
    }

    [Fact]
    public void TestStandaloneTemplateInSubfolderCallsSibling() {
        // a standalone template resolves the names it calls from its own folder, not from the root
        WriteFile("y.st", "y() ::= \"root y\"");
        WriteFile(Path.Combine("sub", "x.st"), "x() ::= \"[<y()>]\"");
        WriteFile(Path.Combine("sub", "y.st"), "y() ::= \"sub y\"");
        var lookup = MakeFilesystemLookup();
        var st = lookup.FindTemplate("sub/x");
        Assert.NotNull(st);
        Assert.Equal("[sub y]", Render(st, MakeRuntimeContext()));
    }

}
