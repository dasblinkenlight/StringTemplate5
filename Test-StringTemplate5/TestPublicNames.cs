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
    public void TestNamesThatAreNotPublicGiveWarnings() {
        var group = ParseGroup("""
            public a() ::= "a"
            h() ::= "h"
            public d ::= ["k":"v"]
            e ::= ["k":"v"]
            """);
        Assert.True(group.TryGetTemplate("a", out _));
        Assert.True(group.TryGetDictionary("d", out _));
        Assert.Empty(Warnings);
        // the group is not frozen, so the other names are found, with a warning each time
        Assert.True(group.TryGetTemplate("h", out _));
        Assert.NotNull(group.FindTemplate("h"));
        Assert.True(group.TryGetDictionary("e", out _));
        Assert.NotNull(group.FindDictionary("e"));
        Assert.Equal(
            [
                "template h is not public", "template h is not public",
                "dictionary e is not public", "dictionary e is not public"
            ],
            Warnings);
        Assert.Empty(Errors);
    }

    [Fact]
    public void TestNamesThatAreNotPublicAreNotFoundOnceFrozen() {
        WriteGroupWithPublicNames();
        var lookup = MakeFilesystemLookup();
        Assert.True(lookup.Freeze());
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
        Assert.Equal(
            [
                "template d1/h is not public", "dictionary d1/e is not public",
                "template h is not public", "template h is not public",
                "dictionary e is not public", "dictionary e is not public"
            ],
            Errors);
        Assert.Empty(Warnings);
    }

    [Fact]
    public void TestFullNamesBeforeFreeze() {
        WriteGroupWithPublicNames();
        var lookup = MakeFilesystemLookup();
        // a template comes with its group, so the warning is given; the group of a dictionary is not read for it
        Assert.NotNull(lookup.FindTemplate("d1/h"));
        Assert.NotNull(lookup.FindDictionary("d1/e"));
        Assert.Equal(["template d1/h is not public"], Warnings);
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
        Assert.Empty(Warnings);
        Assert.True(group.TryGetTemplate("sub/h", out _));
        Assert.Equal(["template sub/h is not public"], Warnings);
    }

    [Fact]
    public void TestFrozenAggregate() {
        WriteFile(Path.Combine("a", "p.st"), "public p() ::= \"p\"");
        WriteFile(Path.Combine("a", "h.st"), "h() ::= \"h\"");
        WriteFile(Path.Combine("a", "e.std"), "e ::= [\"k\":\"v\"]");
        var lookup = new StringTemplate5.Runtime.TemplateLookupAggregate(MakeFilesystemLookup("fs1", "a"));
        Assert.True(lookup.Freeze());
        Assert.NotNull(lookup.FindTemplate("fs1/p"));
        Assert.Null(lookup.FindTemplate("fs1/h"));
        Assert.Null(lookup.FindDictionary("fs1/e"));
        Assert.Equal(["template fs1/h is not public", "dictionary fs1/e is not public"], Errors);
    }

}
