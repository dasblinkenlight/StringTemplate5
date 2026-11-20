namespace Test_StringTemplate5;

// What code outside the templates can find in groups that mark names public
public class TestPublicNames : AbstractParserTester {

    public TestPublicNames(ITestOutputHelper output) : base(output) {
    }

    private void WriteGroupWithPublicNames() {
        WriteFile(Path.Combine("d1", "a.st"), "public a() ::= \"a\"");
        WriteFile(Path.Combine("d1", "h.st"), "h() ::= \"h\"");
        WriteFile(Path.Combine("d1", "d.std"), "public d ::= [\"k\":\"v\"]");
        WriteFile(Path.Combine("d1", "e.std"), "e ::= [\"k\":\"v\"]");
    }

    [Fact]
    public void TestNamesThatAreNotPublicAreFoundBeforeFreeze() {
        var group = ParseGroup("""
            public a() ::= "a"
            h() ::= "h"
            public d ::= ["k":"v"]
            e ::= ["k":"v"]
            """);
        Assert.True(group.TryGetTemplate("a", out _));
        Assert.True(group.TryGetDictionary("d", out _));
        // the group is not frozen, so the other names are found too, and nothing is reported
        Assert.True(group.TryGetTemplate("h", out _));
        Assert.NotNull(group.FindTemplate("h"));
        Assert.True(group.TryGetDictionary("e", out _));
        Assert.NotNull(group.FindDictionary("e"));
        Assert.Empty(Warnings);
        Assert.Empty(Errors);
    }

    [Fact]
    public void TestNamesThatAreNotPublicAreNotFoundOnceFrozen() {
        WriteGroupWithPublicNames();
        var lookup = MakeFilesystemLookup();
        Assert.True(lookup.Freeze(ErrorListener));
        // by full name
        Assert.NotNull(lookup.FindTemplate("d1/a"));
        Assert.NotNull(lookup.FindDictionary("d1/d"));
        Assert.Null(lookup.FindTemplate("d1/h"));
        Assert.Null(lookup.FindDictionary("d1/e"));
        // by name in the group
        var group = lookup.FindGroup("d1");
        Assert.NotNull(group);
        Assert.True(group.TryGetTemplate("a", out _));
        Assert.True(group.TryGetDictionary("d", out _));
        Assert.False(group.TryGetTemplate("h", out _));
        Assert.Null(group.FindTemplate("h"));
        Assert.False(group.TryGetDictionary("e", out _));
        Assert.Null(group.FindDictionary("e"));
        // the names that are refused are not reported
        Assert.Empty(Errors);
        // freezing has found that nothing can use h
        Assert.Equal(["template h is not public and is never used"], Warnings);
    }

    [Fact]
    public void TestFullNamesBeforeFreeze() {
        WriteGroupWithPublicNames();
        var lookup = MakeFilesystemLookup();
        Assert.NotNull(lookup.FindTemplate("d1/h"));
        Assert.NotNull(lookup.FindDictionary("d1/e"));
        Assert.Empty(Warnings);
        Assert.Empty(Errors);
    }

    [Fact]
    public void TestPathIntoOtherGroup() {
        // the path leads from the group of d1 into the group of its subfolder, which marks only b public
        WriteFile(Path.Combine("d1", "a.st"), "a() ::= \"a\"");
        WriteFile(Path.Combine("d1", "sub", "b.st"), "public b() ::= \"b\"");
        WriteFile(Path.Combine("d1", "sub", "h.st"), "h() ::= \"h\"");
        var lookup = MakeFilesystemLookup();
        var group = lookup.FindGroup("d1");
        Assert.NotNull(group);
        Assert.True(group.TryGetTemplate("sub/b", out _));
        Assert.True(group.TryGetTemplate("sub/h", out _));
        Assert.Empty(Warnings);
        // once frozen, the group of the subfolder refuses h
        Assert.True(lookup.Freeze(ErrorListener));
        Assert.True(group.TryGetTemplate("sub/b", out _));
        Assert.False(group.TryGetTemplate("sub/h", out _));
    }

    [Fact]
    public void TestFrozenAggregate() {
        WriteFile(Path.Combine("a", "p.st"), "public p() ::= \"p\"");
        WriteFile(Path.Combine("a", "h.st"), "h() ::= \"h\"");
        WriteFile(Path.Combine("a", "e.std"), "e ::= [\"k\":\"v\"]");
        var lookup = new StringTemplate5.Runtime.TemplateLookupAggregate(MakeFilesystemLookup("fs1", "a"));
        Assert.True(lookup.Freeze(ErrorListener));
        Assert.NotNull(lookup.FindTemplate("fs1/p"));
        Assert.Null(lookup.FindTemplate("fs1/h"));
        Assert.Null(lookup.FindDictionary("fs1/e"));
        Assert.Empty(Errors);
    }

    // Templates that call a template by a name they are given, in three kinds of groups:
    // the group of h itself, a group that imports it, and a group that has nothing to do with it
    private void WriteTemplatesCallingByComputedName() {
        WriteFile(Path.Combine("d2", "b.st"), "public b(n) ::= \"<(n)()>\"");
        WriteFile(Path.Combine("d2", "h.st"), "h() ::= \"h\"");
        WriteFile(Path.Combine("d2", "p.st"), "public p() ::= \"p\"");
        WriteFile("g.stg", "import \"d2\"\nx(n) ::= \"<(n)()>\"\n");
        WriteFile(Path.Combine("d1", "a.st"), "a(n) ::= \"<(n)()>\"");
        WriteFile(Path.Combine("d1", "c.st"), "c() ::= \"c\"");
        WriteFile(Path.Combine("d1", "sub", "s.st"), "public s() ::= \"s\"");
        WriteFile(Path.Combine("d1", "sub", "t.st"), "t() ::= \"t\"");
    }

    private string RenderWithName(StringTemplate5.Runtime.TemplateLookupFilesystem lookup, string template, string name) {
        var ctx = MakeRuntimeContext(templateLookup: lookup, runtimeVars: MakeRuntimeVariables(("n", name)));
        var st = lookup.FindTemplate(template);
        Assert.NotNull(st);
        return Render(st, ctx, expectErrors: true);
    }

    [Fact]
    public void TestComputedFullNameOfTemplateThatIsNotPublic() {
        WriteTemplatesCallingByComputedName();
        var lookup = MakeFilesystemLookup();
        // the group of h and a group that imports it can use h
        Assert.Equal("h", RenderWithName(lookup, "d2/b", "d2/h"));
        Assert.Equal("h", RenderWithName(lookup, "g/x", "d2/h"));
        // any group can use a public template, and a template of a group that marks nothing public
        Assert.Equal("p", RenderWithName(lookup, "d1/a", "d2/p"));
        Assert.Equal("c", RenderWithName(lookup, "d1/a", "d1/c"));
        Assert.Empty(Warnings);
        // another group can use h with a warning, until the lookup is frozen
        Assert.Equal("h", RenderWithName(lookup, "d1/a", "d2/h"));
        Assert.Equal(["template d2/h is not public"], Warnings);
        Assert.Empty(Errors);
        Assert.True(lookup.Freeze(ErrorListener));
        Assert.Equal("", RenderWithName(lookup, "d1/a", "d2/h"));
        Assert.Equal(["template d2/h is not public"], Errors);
    }

    [Fact]
    public void TestComputedPathOfTemplateThatIsNotPublic() {
        // the path leads from the group of a into the group of its subfolder
        WriteTemplatesCallingByComputedName();
        var lookup = MakeFilesystemLookup();
        Assert.Equal("s", RenderWithName(lookup, "d1/a", "sub/s"));
        Assert.Empty(Warnings);
        Assert.Equal("t", RenderWithName(lookup, "d1/a", "sub/t"));
        Assert.Equal(["template sub/t is not public"], Warnings);
        Assert.Empty(Errors);
    }

}
