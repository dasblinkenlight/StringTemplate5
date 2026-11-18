using StringTemplate5.Runtime;

namespace Test_StringTemplate5;

public class TestTemplateReferenceChecker : AbstractParserTester {

    public TestTemplateReferenceChecker(ITestOutputHelper output) : base(output) {
    }

    private void AssertSingleError(string expectedEnding) {
        var error = Assert.Single(Errors);
        Assert.EndsWith(expectedEnding, error);
    }

    [Fact]
    public void TestResolvedCalls() {
        // c is reached twice, and checked once
        var group = ParseGroup("""
            a() ::= "<b()><c()>"
            b() ::= "<c()>"
            c() ::= "c"
            """);
        CheckReferences(group);
        Assert.Empty(Errors);
    }

    [Fact]
    public void TestUnresolvedCall() {
        var group = ParseGroup("a() ::= \"<missing()>\"");
        CheckReferences(group);
        AssertSingleError("no such template: missing");
    }

    [Fact]
    public void TestIndirectCallsAndAttributesAreNotChecked() {
        var group = ParseGroup("a(n) ::= \"<(n)()><x>\"");
        CheckReferences(group);
        Assert.Empty(Errors);
    }

    [Fact]
    public void TestCallSuppliedByImportingGroup() {
        // an unmarked group may be a base whose calls are supplied by a group that imports it, even indirectly
        var baseGroup = ParseGroup("a() ::= \"<helper()>\"");
        var middle = ParseGroup("m() ::= \"m\"");
        var top = ParseGroup("helper() ::= \"h\"");
        middle.ImportTemplates(baseGroup);
        top.ImportTemplates(middle);
        CheckReferences(baseGroup, middle, top);
        Assert.Empty(Errors);
    }

    [Fact]
    public void TestCallNotSuppliedByImportingGroup() {
        // the call fails in the base group and in the group importing it, and is reported once
        var baseGroup = ParseGroup("a() ::= \"<helper()>\"");
        var derived = ParseGroup("x() ::= \"<a()>\"");
        derived.ImportTemplates(baseGroup);
        CheckReferences(baseGroup, derived);
        AssertSingleError("no such template: helper");
    }

    [Fact]
    public void TestCallNotSuppliedWithCyclicImports() {
        var a = ParseGroup("a() ::= \"a\"");
        var b = ParseGroup("b() ::= \"b\"");
        a.ImportTemplates(b);
        b.ImportTemplates(a);
        var c = ParseGroup("c() ::= \"<missing()>\"");
        CheckReferences(a, b, c);
        AssertSingleError("no such template: missing");
    }

    [Fact]
    public void TestPublicTemplatesAreCheckedExactly() {
        // the base is accepted because one importing group supplies helper;
        // the other importing group makes a public without supplying it
        var baseGroup = ParseGroup("a() ::= \"<helper()>\"");
        var good = ParseGroup("""
            public a
            helper() ::= "h"
            """);
        var bad = ParseGroup("public a");
        good.ImportTemplates(baseGroup);
        bad.ImportTemplates(baseGroup);
        CheckReferences(baseGroup, good, bad);
        AssertSingleError("no such template: helper");
    }

    [Fact]
    public void TestTemplatesNotReachedFromPublicOnesAreNotChecked() {
        var group = ParseGroup("""
            public a() ::= "a"
            b() ::= "<missing()>"
            """);
        CheckReferences(group);
        Assert.Empty(Errors);
    }

    [Fact]
    public void TestGroupWithOnlyPublicDictionaryHasNoTemplatesToCheck() {
        var group = ParseGroup("""
            public d ::= ["k":"v"]
            b() ::= "<missing()>"
            """);
        CheckReferences(group);
        Assert.Empty(Errors);
    }

    [Fact]
    public void TestUndefinedPublicTemplate() {
        var group = ParseGroup("""
            public page
            x() ::= "x"
            """);
        CheckReferences(group);
        AssertSingleError("public template page is not defined");
    }

    [Fact]
    public void TestSuperCall() {
        var baseGroup = ParseGroup("a() ::= \"base\"");
        var derived = ParseGroup("public a() ::= \"<super.a()>\"");
        derived.ImportTemplates(baseGroup);
        CheckReferences(baseGroup, derived);
        Assert.Empty(Errors);
    }

    [Fact]
    public void TestUnresolvedSuperCall() {
        var group = ParseGroup("public a() ::= \"<super.a()>\"");
        CheckReferences(group);
        AssertSingleError("no such template: super.a");
    }

    [Fact]
    public void TestTemplateDefaultOfParameter() {
        var group = ParseGroup("public a(y, x={<missing()>}) ::= \"<x>\"");
        CheckReferences(group);
        AssertSingleError("no such template: missing");
    }

    [Fact]
    public void TestEmbeddedRegion() {
        var group = ParseGroup("public a() ::= \"<@r><missing()><@end>\"");
        CheckReferences(group);
        AssertSingleError("no such template: missing");
    }

    [Fact]
    public void TestCallByFullName() {
        // a full name is found through the lookup, ahead of the group
        WriteFile(Path.Combine("d1", "a.st"), "a() ::= \"<d2/b()><d2/missing()>\"");
        WriteFile(Path.Combine("d2", "b.st"), "b() ::= \"b\"");
        var lookup = MakeFilesystemLookup();
        var group = lookup.FindTemplateGroup("d1");
        Assert.NotNull(group);
        CheckReferences(lookup, group);
        AssertSingleError("no such template: d2/missing");
    }

    [Fact]
    public void TestRegionOfTemplateFile() {
        WriteFile(Path.Combine("d1", "a.st"), "a() ::= \"<@r>x<@end>\"");
        var lookup = MakeFilesystemLookup();
        var group = lookup.FindTemplateGroup("d1");
        Assert.NotNull(group);
        CheckReferences(lookup, group);
        Assert.Empty(Errors);
    }

    [Fact]
    public void TestTemplatesOfDictionary() {
        // the templates among the values and the default value are checked
        var group = ParseGroup("""
            d ::= ["k":{<b()>}, "s":"text", default:{<missing()>}]
            a() ::= "<d.k>"
            b() ::= "b"
            """);
        CheckReferences(group);
        AssertSingleError("no such template: missing");
    }

    [Fact]
    public void TestUnusedDictionaryIsNotChecked() {
        var group = ParseGroup("""
            public a() ::= "a"
            d ::= ["k":{<missing()>}]
            """);
        CheckReferences(group);
        Assert.Empty(Errors);
    }

    [Fact]
    public void TestDictionaryTemplateResolvesInGroupOfItsUser() {
        // the dictionary is found in the group that defines a, and its template calls helper in the group in use
        var baseGroup = ParseGroup("""
            a() ::= "<d.k>"
            d ::= ["k":{<helper()>}]
            """);
        var derived = ParseGroup("""
            public a
            helper() ::= "h"
            """);
        derived.ImportTemplates(baseGroup);
        CheckReferences(baseGroup, derived);
        Assert.Empty(Errors);
    }

    [Fact]
    public void TestDictionaryOfGroupInUse() {
        // the group that defines a has no dictionary d, so the one of the group in use is found
        var baseGroup = ParseGroup("a() ::= \"<d.k>\"");
        var derived = ParseGroup("""
            public a
            d ::= ["k":{<missing()>}]
            """);
        derived.ImportTemplates(baseGroup);
        CheckReferences(baseGroup, derived);
        AssertSingleError("no such template: missing");
    }

    [Fact]
    public void TestDictionaryTemplateReferringToItsDictionary() {
        var group = ParseGroup("""
            d ::= ["k":{<d.j>}]
            a() ::= "<d.k>"
            """);
        CheckReferences(group);
        Assert.Empty(Errors);
    }

    [Fact]
    public void TestDictionaryByFullName() {
        WriteFile(Path.Combine("d1", "a.st"), "a() ::= \"<d2/d.k>\"");
        WriteFile(Path.Combine("d2", "d.std"), "d ::= [\"k\":{<missing()>}]");
        var lookup = MakeFilesystemLookup();
        var group = lookup.FindTemplateGroup("d1");
        Assert.NotNull(group);
        CheckReferences(lookup, group);
        AssertSingleError("no such template: missing");
        Assert.Empty(Warnings);
    }

    [Fact]
    public void TestUnresolvedDictionaryWithPathIsWarning() {
        // the name fails in the base group and in the group importing it, and is reported once
        var baseGroup = ParseGroup("a() ::= \"<x/y.k>\"");
        var derived = ParseGroup("b() ::= \"<a()>\"");
        derived.ImportTemplates(baseGroup);
        CheckReferences(baseGroup, derived);
        Assert.Empty(Errors);
        var warning = Assert.Single(Warnings);
        Assert.EndsWith("no such dictionary: x/y", warning);
    }

    private void WriteGroupWithPublicTemplate() {
        // the folder marks b public, which keeps h to the group
        WriteFile(Path.Combine("d2", "b.st"), "public b() ::= \"<d2/h()>\"");
        WriteFile(Path.Combine("d2", "h.st"), "h() ::= \"h\"");
    }

    [Fact]
    public void TestCallByFullNameToTemplateThatIsNotPublic() {
        WriteGroupWithPublicTemplate();
        WriteFile(Path.Combine("d1", "a.st"), "a() ::= \"<d2/b()><d2/h()>\"");
        var lookup = MakeFilesystemLookup();
        var group = lookup.FindTemplateGroup("d1");
        Assert.NotNull(group);
        CheckReferences(lookup, group);
        AssertSingleError("template d2/h is not public");
    }

    [Fact]
    public void TestCallByFullNameWithinGroup() {
        // b calls h of its own group by its full name
        WriteGroupWithPublicTemplate();
        var lookup = MakeFilesystemLookup();
        var group = lookup.FindTemplateGroup("d2");
        Assert.NotNull(group);
        CheckReferences(lookup, group);
        Assert.Empty(Errors);
    }

    [Fact]
    public void TestCallByFullNameFromImportingGroup() {
        WriteGroupWithPublicTemplate();
        WriteFile("g.stg", "import \"d2\"\nx() ::= \"<d2/h()>\"\n");
        var lookup = MakeFilesystemLookup();
        var group = lookup.FindTemplateGroup("g.stg");
        Assert.NotNull(group);
        CheckReferences(lookup, group);
        Assert.Empty(Errors);
    }

    [Fact]
    public void TestCallByPathToTemplateThatIsNotPublic() {
        // the path leads from the folder of a into its subfolder, which is a group of its own
        WriteFile(Path.Combine("d1", "a.st"), "a() ::= \"<sub/b()><sub/h()>\"");
        WriteFile(Path.Combine("d1", "sub", "b.st"), "public b() ::= \"b\"");
        WriteFile(Path.Combine("d1", "sub", "h.st"), "h() ::= \"h\"");
        var lookup = MakeFilesystemLookup();
        var group = lookup.FindTemplateGroup("d1");
        Assert.NotNull(group);
        CheckReferences(lookup, group);
        AssertSingleError("template sub/h is not public");
    }

    [Fact]
    public void TestDictionaryByFullNameThatIsNotPublic() {
        WriteFile(Path.Combine("d1", "a.st"), "a() ::= \"<d2/d.k><d2/x.k>\"");
        WriteFile(Path.Combine("d2", "d.std"), "public d ::= [\"k\":\"v\"]");
        WriteFile(Path.Combine("d2", "x.std"), "x ::= [\"k\":\"v\"]");
        var lookup = MakeFilesystemLookup();
        var group = lookup.FindTemplateGroup("d1");
        Assert.NotNull(group);
        CheckReferences(lookup, group);
        AssertSingleError("dictionary d2/x is not public");
    }

    [Fact]
    public void TestRootDictionaryOfOtherLookupThatIsNotPublic() {
        // the dictionary is in the root folder of the second lookup, whose root group marks only p public
        WriteFile(Path.Combine("a", "d1", "t.st"), "t() ::= \"<fs2/d.k>\"");
        WriteFile(Path.Combine("b", "d.std"), "d ::= [\"k\":\"v\"]");
        WriteFile(Path.Combine("b", "p.st"), "public p() ::= \"p\"");
        var lookup = new TemplateLookupAggregate(MakeFilesystemLookup("fs1", "a"), MakeFilesystemLookup("fs2", "b"));
        var group = (TemplateGroup?)lookup.FindGroup("fs1/d1");
        Assert.NotNull(group);
        CheckReferences(lookup, group);
        AssertSingleError("dictionary fs2/d is not public");
    }

    [Fact]
    public void TestUnreachableTemplates() {
        // c and d are not public, and are only used by each other; regions are left out
        var group = ParseGroup("""
            public a() ::= "<b()>[<@r>x<@end>]"
            b() ::= "b"
            c() ::= "<d()>"
            d() ::= "d"
            """);
        CheckReferences(group);
        Assert.Empty(Errors);
        Assert.Equal(
            ["template c is not public and is never used", "template d is not public and is never used"],
            Warnings);
    }

    [Fact]
    public void TestTemplateUsedByImportingGroupIsReachable() {
        var baseGroup = ParseGroup("""
            public a() ::= "a"
            c() ::= "c"
            """);
        var derived = ParseGroup("x() ::= \"<c()>\"");
        derived.ImportTemplates(baseGroup);
        CheckReferences(baseGroup, derived);
        Assert.Empty(Warnings);
    }

    [Fact]
    public void TestComputedNameInGroupLeavesItsTemplatesAlone() {
        // the computed name may be c
        var group = ParseGroup("""
            public a(n) ::= "<(n)()>"
            c() ::= "c"
            """);
        CheckReferences(group);
        Assert.Empty(Warnings);
    }

    [Fact]
    public void TestComputedNameInImportingGroupLeavesTemplatesAlone() {
        var baseGroup = ParseGroup("""
            public a() ::= "a"
            c() ::= "c"
            """);
        var derived = ParseGroup("x(n) ::= \"<(n)()>\"");
        derived.ImportTemplates(baseGroup);
        CheckReferences(baseGroup, derived);
        Assert.Empty(Warnings);
    }

    [Fact]
    public void TestComputedNameInOtherGroupDoesNotReachTemplate() {
        // a group that does not import the group of c cannot call c by a computed name
        var group = ParseGroup("""
            public a() ::= "a"
            c() ::= "c"
            """);
        var other = ParseGroup("x(n) ::= \"<(n)()>\"");
        CheckReferences(group, other);
        Assert.Equal(["template c is not public and is never used"], Warnings);
    }

    private const string GroupWithOutputOption = """
        public a(x) ::= <<[<x; output="o">]>>
        b(x) ::= <<[<x; output="o">]>>
        """;

    [Fact]
    public void TestOutputOptionWithoutResolver() {
        // only a, which can be reached, is reported
        var group = ParseGroup(GroupWithOutputOption);
        CheckReferences(group);
        AssertSingleError("the output option is used, but no output resolver is configured");
    }

    [Fact]
    public void TestOutputOptionWithResolver() {
        var group = ParseGroup(GroupWithOutputOption);
        StringTemplate5.Compiler.TemplateReferenceChecker.Check([group], ErrorListener, canWriteOutputs: true);
        Assert.Empty(Errors);
    }

    [Fact]
    public void TestFreezeChecksOutputOption() {
        WriteFile("a.st", """a(x) ::= <<[<x; output="o">]>>""");
        Assert.False(MakeFilesystemLookup().Freeze(ErrorListener));
        AssertSingleError("the output option is used, but no output resolver is configured");
        Assert.True(MakeFilesystemLookup().Freeze(ErrorListener, canWriteOutputs: true));
    }

}
