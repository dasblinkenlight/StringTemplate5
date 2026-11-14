namespace Test_StringTemplate5;

public class TestRegions : AbstractParserTester {

    public TestRegions(ITestOutputHelper output) : base(output) {
    }

    [Fact]
    public void TestEmbeddedRegion() {
        const string groupFile = """
        a() ::= <<
        [<@r>bar<@end>]
        >>
        """;
        var group = ParseGroup(groupFile);
        Assert.True(group.TryGetTemplate("a", out var st));
        var ctx = MakeRuntimeContext();
        const string expected = "[bar]";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestEmptyRegion() {
        const string groupFile =
            "a() ::= <<\n" +
            "[<@r()>]\n" +
            ">>\n";
        var group = ParseGroup(groupFile);
        Assert.True(group.TryGetTemplate("a", out var st));
        var ctx = MakeRuntimeContext();
        const string expected = "[]";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestDefineRegionInSubgroup() {
        var group1 = ParseGroup("a() ::= <<[<@r()>]>>\n");
        Assert.NotNull(group1);
        var group2 = ParseGroup("@a.r() ::= <<foo>>\n");
        Assert.NotNull(group2);
        group2.ImportTemplates(group1); // define r in g2
        var ctx = MakeRuntimeContext(templateGroupForLookup: group2);
        Assert.True(group1.TryGetTemplate("a", out var st));
        const string expected = "[foo]";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestDefineRegionInSubgroupThatRefsSuper() {
        const string g1 = "a() ::= <<[<@r>foo<@end>]>>\n";
        var group1 = ParseGroup(g1);
        Assert.NotNull(group1);
        const string g2 = "@a.r() ::= <<(<@super.r()>)>>\n";
        var group2 = ParseGroup(g2);
        Assert.NotNull(group2);
        group2.ImportTemplates(group1); // define r in g2
        var ctx = MakeRuntimeContext(templateGroupForLookup: group2);
        Assert.True(group2.TryGetTemplate("a", out var st));
        const string expected = "[(foo)]";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestDefineRegionInSubgroup2() {
        const string g1 = """
            a() ::= <<[<@r>hello<@end>]>>

            """;
        var group1 = ParseGroup(g1);
        const string g2 = """
            @a.r() ::= <<foo>>
            
            """;
        var group2 = ParseGroup(g2);
        group1.ImportTemplates(group2); // opposite of previous; g1 imports g2
        var ctx = MakeRuntimeContext();
        Assert.True(group1.TryGetTemplate("a", out var st));
        const string expected = "[hello]"; // @a.r implicitly defined in g1; can't see g2's
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestDefineRegionInSameGroup() {
        const string g = """
            a() ::= <<[<@r()>]>>
            @a.r() ::= <<foo>>

            """;
        var group = ParseGroup(g);
        var ctx = MakeRuntimeContext();
        Assert.True(group.TryGetTemplate("a", out var st));
        const string expected = "[foo]";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestRedefineEmbeddedRegion() {
        const string g = "a() ::= <<[<@r>foo<@end>][<@r>bar<@end>]>>";
        var group = ParseGroup(g);
        var ctx = MakeRuntimeContext();
        Assert.True(group.TryGetTemplate("a", out var st));
        const string expected = "[foo][foo]";
        var result = Render(st, ctx, expectErrors:true);
        Assert.Equal(expected, result);
        const string expectedError =
            "<str> 1:0: region a.r is embedded and thus already implicitly defined";
        Assert.Equal([expectedError], Errors);
    }

    [Fact]
    public void TestRedefineExplicitRegionAsEmbedded() {
        const string g = """
            @a.r() ::= <<foo>>
            a() ::= <<[<@r>bar<@end>]>>

            """;
        var group = ParseGroup(g);
        var ctx = MakeRuntimeContext();
        Assert.True(group.TryGetTemplate("a", out var st));
        const string expected = "[bar]";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
        const string expectedWarning =
            "<str> 2:0: the explicit definition of region a.r hides an embedded definition in the same group";
        Assert.Equal([expectedWarning], Warnings);
    }

    [Fact]
    public void TestDefineExplicitRegionTwice() {
        const string g = """
            @a.r() ::= <<foo>>
            @a.r() ::= <<baz>>
            a() ::= <<[<@r>bar<@end>]>>

            """;
        var group = ParseGroup(g);
        var ctx = MakeRuntimeContext();
        Assert.True(group.TryGetTemplate("a", out var st));
        const string expected = "[bar]";
        var result = Render(st, ctx, expectErrors:true);
        Assert.Equal(expected, result);
        const string expectedError = "<str> 2:3: redefinition of region a.r";
        const string expectedWarning =
            "<str> 3:0: the explicit definition of region a.r hides an embedded definition in the same group";
        Assert.Equal([expectedError], Errors);
        Assert.Equal([expectedWarning], Warnings);
    }

    [Fact]
    public void TestAnonymousTemplateInRegion() {
        const string g = """
            a() ::= <<[<@r()>]>>
            @a.r() ::= <<
            <["foo"]:{x|<x>}>
            >>

            """;
        var group = ParseGroup(g);
        var ctx = MakeRuntimeContext();
        Assert.True(group.TryGetTemplate("a", out var st));
        const string expected = "[foo]";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestAnonymousTemplateInRegionInSubdir() {
        const string g =
            "a() ::= <<[<@r()>]>>\n" +
            "@a.r() ::= <<\n" +
            "<[\"foo\"]:{x|<x>}>\n" +
            ">>\n";
        var group = ParseGroup(g);
        var ctx = MakeRuntimeContext();
        Assert.True(group.TryGetTemplate("a", out var st));
        const string expected = "[foo]";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestCantDefineEmbeddedRegionAgain() {
        // error; dup
        const string g = """
            a() ::= <<[<@r>foo<@end>]>>
            @a.r() ::= <<bar>>

            """;
        var group = ParseGroup(g);
        Assert.NotNull(group);
        const string expected = "<str> 2:3: the explicit definition of region a.r hides an embedded definition in the same group";
        Assert.Empty(Errors);
        Assert.Equal([expected], Warnings);
    }

    [Fact]
    public void TestCantDefineEmbeddedRegionAgainInTemplate() {
        const string g = """
            a() ::= <<
            [
            <@r>foo<@end>
            <@r()>
            ]
            >>

            """; // error; dup
        var group = ParseGroup(g);
        Assert.Empty(Errors);
        var ctx = MakeRuntimeContext();
        Assert.True(group.TryGetTemplate("a", out var st));
        const string expected = """
            [
            foo
            foo
            ]
            """;
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestMissingRegionName() {
        const string g = "@t.() ::= \"\"\n";
        var group = ParseGroup(g);
        Assert.NotNull(group);
        const string expected = "<str> 1:3: missing ID at '('";
        Assert.Equal([expected], Errors);
    }

    [Fact]
    public void TestIndentBeforeRegionIsIgnored() {
        const string g = """
            a() ::= <<[
              <@r>
              foo
              <@end>
            ]>>

            """;
        var group = ParseGroup(g);
        var ctx = MakeRuntimeContext();
        Assert.True(group.TryGetTemplate("a", out var st));
        const string expected = """
            [
              foo
            ]
            """;
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestRegionOverrideStripsNewlines() {
        const string g = """
            a() ::= "X<@r()>Y"
            @a.r() ::= <<
            foo
            >>

            """;
        var group = ParseGroup(g);
        Assert.NotNull(group);
        const string sub = """
            @a.r() ::= "A<@super.r()>B"
            """;
        var subGroup = ParseGroup(sub);
        subGroup.ImportTemplates(group);
        var ctx = MakeRuntimeContext(templateGroupForLookup: subGroup);
        Assert.True(subGroup.TryGetTemplate("a", out var st));
        var result = Render(st, ctx);
        const string expecting = "XAfooBY";
        Assert.Equal(expecting, result);
    }

    [Fact]
    public void TestRegionOverrideRefSuperRegion() {
        const string g = """
            a() ::= "X<@r()>Y"@a.r() ::= "foo"
            """;
        var group = ParseGroup(g);
        const string sub = """
            @a.r() ::= "A<@super.r()>B"
            """;
        var subGroup = ParseGroup(sub);
        subGroup.ImportTemplates(group);
        Assert.True(subGroup.TryGetTemplate("a", out var st));
        var ctx = MakeRuntimeContext(templateGroupForLookup: subGroup);
        var result = Render(st, ctx);
        const string expecting = "XAfooBY";
        Assert.Equal(expecting, result);
    }

    [Fact]
    public void TestRegionOverrideRefSuperRegion2Levels() {
        const string g = """
            a() ::= "X<@r()>Y"
            @a.r() ::= "foo"
            """;
        var group = ParseGroup(g);
        Assert.NotNull(group);
        const string sub = "@a.r() ::= \"<@super.r()>2\"\n";
        var subGroup = ParseGroup(sub);
        subGroup.ImportTemplates(group);
        var ctx = MakeRuntimeContext(templateGroupForLookup: subGroup);
        Assert.True(subGroup.TryGetTemplate("a", out var st));
        var result = Render(st, ctx);
        const string expecting = "Xfoo2Y";
        Assert.Equal(expecting, result);
    }

    [Fact]
    public void TestRegionOverrideRefSuperRegion3Levels() {
        const string g = """ 
            a() ::= "X<@r()>Y"@a.r() ::= "foo"
            """;
        var group = ParseGroup(g);
        Assert.NotNull(group);
        const string sub = """
            @a.r() ::= "<@super.r()>2"
            """;
        var subGroup = ParseGroup(sub);
        Assert.NotNull(subGroup);
        subGroup.ImportTemplates(group);
        const string subsub = """
            @a.r() ::= "<@super.r()>3"
            """;
        var subSubGroup = ParseGroup(subsub);
        subSubGroup.ImportTemplates(subGroup);
        var ctx = MakeRuntimeContext(templateGroupForLookup: subSubGroup);
        Assert.True(subSubGroup.TryGetTemplate("a", out var st));
        var result = Render(st, ctx);
        const string expecting = "Xfoo23Y";
        Assert.Equal(expecting, result);
    }

    [Fact]
    public void TestRegionOverrideRefSuperImplicitRegion() {
        const string g = """
            a() ::= "X<@r>foo<@end>Y"
            """;
        var group = ParseGroup(g);
        Assert.NotNull(group);
        const string sub = """
            @a.r() ::= "A<@super.r()>"
            """;
        var subGroup = ParseGroup(sub);
        subGroup.ImportTemplates(group);
        var ctx = MakeRuntimeContext(templateGroupForLookup: subGroup);
        Assert.True(subGroup.TryGetTemplate("a", out var st));
        var result = Render(st, ctx);
        const string expecting = "XAfooY";
        Assert.Equal(expecting, result);
    }

    [Fact]
    public void TestUnknownRegionDefError() {
        const string g = """
            a() ::= <<
            X<@r()>Y
            >>
            @a.q() ::= "foo"
            """;
        var group = ParseGroup(g);
        var ctx = MakeRuntimeContext();
        Assert.True(group.TryGetTemplate("a", out var st));
        Render(st, ctx, expectErrors: true);
        const string expecting = "<str> 4:3: template a doesn't have a region called q";
        Assert.Equal([expecting], Errors);
    }

    [Fact]
    public void TestSuperRegionRefMissingOk() {
        const string g = """
           a() ::= "X<@r()>Y"
           @a.r() ::= "foo"
           """;
        var group = ParseGroup(g);
        Assert.NotNull(group);
        // allow this; trap at runtime
        const string sub = """
            @a.r() ::= "A<@super.q()>B" 
            """;
        var subGroup = ParseGroup(sub);
        subGroup.ImportTemplates(group);
        var ctx = MakeRuntimeContext(templateGroupForLookup: subGroup);
        Assert.True(subGroup.TryGetTemplate("a", out var st));
        var result = Render(st, ctx);
        const string expecting = "XABY";
        Assert.Equal(expecting, result);
    }

    [Fact]
    public void TestEmbeddedRegionOnOneLine() {
        const string groupFile = """
            a() ::= <<
            [
              <@r>bar<@end>
            ]
            >>
            """;
        var group = ParseGroup(groupFile);
        Assert.True(group.TryGetTemplate("a", out var st));
        var ctx = MakeRuntimeContext();
        var expected = $"[{Environment.NewLine}  bar{Environment.NewLine}]";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestEmbeddedRegionTagsOnSeparateLines() {
        const string groupFile = """
            a() ::= <<
            [
              <@r>
              bar
              <@end>
            ]
            >>
            """;
        var group = ParseGroup(groupFile);
        var ctx = MakeRuntimeContext();
        Assert.True(group.TryGetTemplate("a", out var st));
        var expected = $"[{Environment.NewLine}  bar{Environment.NewLine}]";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestEmbeddedSubtemplate() {
        // will revisit the behavior of indented expressions spanning multiple lines
        // for a future release
        // fix so we ignore inside {...}
        const string groupFile = """
            a() ::= <<
            [
              <{
              bar
              }>
            ]
            >>
            """;
        var group = ParseGroup(groupFile);
        var ctx = MakeRuntimeContext();
        Assert.True(group.TryGetTemplate("a", out var st));
        const string expected = "[\n\n    bar\n\n]";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Theory]
    // a region used with <@r()> and also defined with <@r>...<@end> in the same template,
    // in either order: the embedded definition wins over the implicit one
    [InlineData("a() ::= \"[<@r()>][<@r>x<@end>]\"\n")]
    [InlineData("a() ::= \"[<@r>x<@end>][<@r()>]\"\n")]
    public void TestImplicitAndEmbeddedRegionInSameTemplate(string templates) {
        var group = ParseGroup(templates);
        Assert.True(group.TryGetTemplate("a", out var st));
        Assert.Equal("[x][x]", Render(st, MakeRuntimeContext()));
    }

    [Fact]
    public void TestEmbeddedRegionInTemplateFile() {
        // an embedded region of a template kept in its own file is found when the template runs
        WriteFile(Path.Combine("d1", "a.st"), "a() ::= \"[<@r>x<@end>]\"");
        var lookup = MakeFilesystemLookup();
        var st = lookup.FindTemplate("d1/a");
        Assert.NotNull(st);
        Assert.Equal("[x]", Render(st, MakeRuntimeContext()));
    }

    [Fact]
    public void TestRegionReferenceAndEmbeddedRegionInTemplateFile() {
        // a reference to a region runs the embedded definition of that region, wherever it comes in the template
        WriteFile(Path.Combine("d1", "a.st"), "a() ::= \"[<@r()>|<@r>x<@end>]\"");
        var lookup = MakeFilesystemLookup();
        var st = lookup.FindTemplate("d1/a");
        Assert.NotNull(st);
        Assert.Equal("[x|x]", Render(st, MakeRuntimeContext()));
    }

    [Fact]
    public void TestEmbeddedRegionInImportedTemplateFile() {
        WriteFile("g.stg", "import \"c.st\"\nb() ::= \"<c()>\"\n");
        WriteFile("c.st", "c() ::= \"[<@r>x<@end>]\"");
        var lookup = MakeFilesystemLookup();
        var group = lookup.FindGroup("g.stg");
        Assert.NotNull(group);
        Assert.True(group.TryGetTemplate("b", out var st));
        Assert.Equal("[x]", Render(st, MakeRuntimeContext()));
    }

    [Fact]
    public void TestEmbeddedRegionDefinedTwiceInTemplateFile() {
        // as in a group file, the second definition is an error, and the first one is used
        WriteFile(Path.Combine("d1", "a.st"), "a() ::= \"[<@r>x<@end><@r>y<@end>]\"");
        var lookup = MakeFilesystemLookup();
        var group = lookup.FindGroup("d1");
        Assert.NotNull(group);
        var error = Assert.Single(Errors);
        Assert.EndsWith("region a.r is embedded and thus already implicitly defined", error);
        Assert.True(group.TryGetTemplate("a", out var st));
        Assert.Equal("[xx]", Render(st, MakeRuntimeContext(), expectErrors: true));
    }

}

