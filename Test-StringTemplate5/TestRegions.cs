using Xunit.Abstractions;

namespace Test_StringTemplate5;

public class TestRegions : AbstractGroupTester {

    public TestRegions(ITestOutputHelper output) : base(output) {
    }

//#if false
    [Fact (Skip = "null")]
    public void TestEmbeddedRegion() {
        const string groupFile = """
        a() ::= <<
        [<@r>bar<@end>]
        >>
        """;
        WriteFile(TmpDir, "test.stg", groupFile);
        var group = ParseGroup(Path.Combine(TmpDir, "test.stg"));
        var st = group.FindTemplate("a");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(group:group);
        const string expected = "[bar]";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact (Skip = "null")]
    public void TestRegion() {
        const string groupFile =
            "a() ::= <<\n" +
            "[<@r()>]\n" +
            ">>\n";
        WriteFile(TmpDir, "test.stg", groupFile);
        var group = ParseGroup(Path.Combine(TmpDir, "test.stg"));
        var st = group.FindTemplate("a");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(group:group);
        const string expected = "[]";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact (Skip = "null")]
    public void TestDefineRegionInSubgroup() {
        WriteFile(TmpDir, "g1.stg", "a() ::= <<[<@r()>]>>\n");
        WriteFile(TmpDir, "g2.stg", "@a.r() ::= <<foo>>\n");
        var group1 = ParseGroup(Path.Combine(TmpDir, "g1.stg"));
        Assert.NotNull(group1);
        var group2 = ParseGroup(Path.Combine(TmpDir, "g2.stg"));
// TODO:        group2.ImportTemplates(group1); // define r in g2
        var ctx = MakeRuntimeContext(group:group2);
        var st = group2.FindTemplate("a");
        Assert.NotNull(st);
        const string expected = "[foo]";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact (Skip = "null")]
    public void TestDefineRegionInSubgroupOneInSubdir() {
        var dir = TmpDir;
        WriteFile(TmpDir, "g1.stg", "a() ::= <<[<@r()>]>>\n");
        WriteFile(Path.Combine(dir, "subdir"), "g2.stg", "@a.r() ::= <<foo>>\n");

        var group1 = ParseGroup(Path.Combine(TmpDir, "g1.stg"));
        Assert.NotNull(group1);
        var group2 = ParseGroup(Path.Combine(TmpDir,  "subdir", "g2.stg"));
// TODO:        group2.ImportTemplates(group1); // define r in g2
        var ctx = MakeRuntimeContext(group:group2);
        var st = group2.FindTemplate("a");
        Assert.NotNull(st);
        const string expected = "[foo]";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact (Skip = "null")]
    public void TestDefineRegionInSubgroupBothInSubdir() {
        WriteFile(Path.Combine(TmpDir, "subdir"), "g1.stg", "a() ::= <<[<@r()>]>>\n");
        WriteFile(Path.Combine(TmpDir, "subdir"), "g2.stg", "@a.r() ::= <<foo>>\n");

        var group1 = ParseGroup(Path.Combine(TmpDir, "subdir", "g1.stg"));
        Assert.NotNull(group1);
        var group2 = ParseGroup(Path.Combine(TmpDir, "subdir", "g2.stg"));
// TODO:        group2.ImportTemplates(group1); // define r in g2
        var ctx = MakeRuntimeContext(group:group2);
        var st = group2.FindTemplate("a");
        Assert.NotNull(st);
        const string expected = "[foo]";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact (Skip = "null")]
    public void TestDefineRegionInSubgroupThatRefsSuper() {
        const string g1 = "a() ::= <<[<@r>foo<@end>]>>\n";
        WriteFile(TmpDir, "g1.stg", g1);
        const string g2 = "@a.r() ::= <<(<@super.r()>)>>\n";
        WriteFile(TmpDir, "g2.stg", g2);

        var group1 = ParseGroup(Path.Combine(TmpDir, "g1.stg"));
        Assert.NotNull(group1);
        var group2 = ParseGroup(Path.Combine(TmpDir, "g2.stg"));
// TODO:        group2.ImportTemplates(group1); // define r in g2
        var ctx = MakeRuntimeContext(group:group2);
        var st = group2.FindTemplate("a");
        Assert.NotNull(st);
        const string expected = "[(foo)]";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact (Skip = "null")]
    public void TestDefineRegionInSubgroup2() {
        const string g1 = "a() ::= <<[<@r()>]>>\n";
        WriteFile(TmpDir, "g1.stg", g1);
        const string g2 = "@a.r() ::= <<foo>>>\n";
        WriteFile(TmpDir, "g2.stg", g2);

        var group1 = ParseGroup(Path.Combine(TmpDir, "g1.stg"));
        var group2 = ParseGroup(Path.Combine(TmpDir, "g2.stg"));
// TODO:        group1.ImportTemplates(group2); // opposite of previous; g1 imports g2
        var ctx = MakeRuntimeContext(group:group2);
        var st = group1.FindTemplate("a");
        Assert.NotNull(st);
        const string expected = "[]"; // @a.r implicitly defined in g1; can't see g2's
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact (Skip = "null")]
    public void TestDefineRegionInSameGroup() {
        const string g = "a() ::= <<[<@r()>]>>\n" +
                         "@a.r() ::= <<foo>>\n";
        WriteFile(TmpDir, "g.stg", g);
        var group = ParseGroup(Path.Combine(TmpDir, "g.stg"));
        var ctx = MakeRuntimeContext(group:group);
        var st = group.FindTemplate("a");
        Assert.NotNull(st);
        const string expected = "[foo]";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact (Skip = "null")]
    public void TestAnonymousTemplateInRegion() {
        const string g =
            "a() ::= <<[<@r()>]>>\n" +
            "@a.r() ::= <<\n"+
            "<[\"foo\"]:{x|<x>}>\n"+
            ">>\n";
        WriteFile(TmpDir, "g.stg", g);
        var group = ParseGroup(Path.Combine(TmpDir, "g.stg"));
        var ctx = MakeRuntimeContext(group:group);
        var st = group.FindTemplate("a");
        Assert.NotNull(st);
        const string expected = "[foo]";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

#if false
    [Fact]
    public void TestAnonymousTemplateInRegionInSubdir() {
        //fails since it makes region name /region__/g/a/_r
        const string g =
            "a() ::= <<[<@r()>]>>\n" +
            "@a.r() ::= <<\n" +
            "<[\"foo\"]:{x|<x>}>\n" +
            ">>\n";
        WriteFile(TmpDir, "g.stg", g);
        var group = _templateFactory.CreateTemplateGroupDirectory(TmpDir).Build();
        var ctx = MakeRuntimeContext(group:group);
        var st = group.FindTemplate("g/a");
        Assert.NotNull(st);
        const string expected = "[foo]";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }
#endif

    [Fact (Skip = "null")]
    public void TestCantDefineEmbeddedRegionAgain() {
        // error; dup
        const string g = """
            a() ::= <<[<@r>foo<@end>]>>
            @a.r() ::= <<bar>>
            """;
        WriteFile(TmpDir, "g.stg", g);
        var group = ParseGroup(Path.Combine(TmpDir, "g.stg"));
        Assert.NotNull(group);
        const string expected = "g.stg 2:3: the explicit definition of region /a.r hides an embedded definition in the same group";
        Assert.Equal([expected], ErrorListener.Errors);
    }

    [Fact (Skip = "null")]
    public void TestCantDefineEmbeddedRegionAgainInTemplate() {
        const string g =
            "a() ::= <<\n" +
            "[\n" +
            "<@r>foo<@end>\n" +
            "<@r()>\n" +
            "]\n" +
            ">>\n"; // error; dup
        WriteFile(TmpDir, "g.stg", g);
        var group = ParseGroup(Path.Combine(TmpDir, "g.stg"));
        Assert.Empty(ErrorListener.Errors);
        var ctx = MakeRuntimeContext(group:group);
        var st = group.FindTemplate("a");
        Assert.NotNull(st);
        const string expected = """
            [
            foo
            foo
            ]
            """;
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact (Skip = "null")]
    public void TestMissingRegionName() {
        const string g = "@t.() ::= \"\"\n";
        WriteFile(TmpDir, "g.stg", g);
        var group = ParseGroup(Path.Combine(TmpDir, "g.stg"));
        Assert.NotNull(group);
        const string expected = "g.stg 1:3: missing ID at '('";
        Assert.Equal([expected], ErrorListener.Errors);
    }

    [Fact (Skip = "null")]
    public void TestIndentBeforeRegionIsIgnored() {
        const string g =
            "a() ::= <<[\n" +
            "  <@r>\n" +
            "  foo\n" +
            "  <@end>\n" +
            "]>>\n";
        WriteFile(TmpDir, "g.stg", g);
        var group = ParseGroup(Path.Combine(TmpDir, "g.stg"));
        var ctx = MakeRuntimeContext(group:group);
        var st = group.FindTemplate("a");
        Assert.NotNull(st);
        const string expected = """
            [
              foo
            ]
            """;
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact (Skip = "null")]
    public void TestRegionOverrideStripsNewlines() {
        var g = """
            a() ::= "X<@r()>Y"
            @a.r() ::= <<
            foo
            >>
            """;
        WriteFile(TmpDir, "g.stg", g);
        var group = ParseGroup(Path.Combine(TmpDir, "g.stg"));
        Assert.NotNull(group);
        const string sub = """
            @a.r() ::= "A<@super.r()>B"
            """;
        WriteFile(TmpDir, "sub.stg", sub);
        var subGroup = ParseGroup(Path.Combine(TmpDir, "sub.stg"));
// TODO:        subGroup.ImportTemplates(group);
        var ctx = MakeRuntimeContext(group:subGroup);
        var st = subGroup.FindTemplate("a");
        Assert.NotNull(st);
        var result = Render(st, ctx);
        const string expecting = "XAfooBY";
        Assert.Equal(expecting, result);
    }

    [Fact (Skip = "null")]
    public void TestRegionOverrideRefSuperRegion() {
        const string g = """
            a() ::= "X<@r()>Y"@a.r() ::= "foo"
            """;
        WriteFile(TmpDir, "g.stg", g);
        var group = ParseGroup(Path.Combine(TmpDir, "g.stg"));
        var ctx = MakeRuntimeContext(group:group);
        const string sub = """
            @a.r() ::= "A<@super.r()>B"
            """;
        WriteFile(TmpDir, "sub.stg", sub);
        var subGroup = ParseGroup(Path.Combine(TmpDir, "sub.stg"));
// TODO:        subGroup.ImportTemplates(group);
        var st = subGroup.FindTemplate("a");
        Assert.NotNull(st);
        var result = Render(st, ctx);
        const string expecting = "XAfooBY";
        Assert.Equal(expecting, result);
    }

    [Fact (Skip = "null")]
    public void TestRegionOverrideRefSuperRegion2Levels() {
        const string g = """
            a() ::= "X<@r()>Y"
            @a.r() ::= "foo"
            """;
        var group = ParseGroup(g);
        Assert.NotNull(group);
        const string sub = "@a.r() ::= \"<@super.r()>2\"\n";
        var subGroup = ParseGroup(sub);
// TODO:        subGroup.ImportTemplates(group);
        var ctx = MakeRuntimeContext(group:subGroup);
        var st = subGroup.FindTemplate("a");
        Assert.NotNull(st);
        var result = Render(st, ctx);
        const string expecting = "Xfoo2Y";
        Assert.Equal(expecting, result);
    }

    [Fact (Skip = "null")]
    public void TestRegionOverrideRefSuperRegion3Levels() {
        const string g = """ 
            a() ::= "X<@r()>Y"@a.r() ::= "foo"
            """;
        WriteFile(TmpDir, "g.stg", g);
        var group = ParseGroup(Path.Combine(TmpDir, "g.stg"));
        Assert.NotNull(group);
        const string sub = """
            @a.r() ::= "<@super.r()>2"
            """;
        WriteFile(TmpDir, "sub.stg", sub);
        var subGroup = ParseGroup(Path.Combine(TmpDir, "sub.stg"));
        Assert.NotNull(subGroup);
// TODO:        subGroup.ImportTemplates(group);
        const string subsub = """
            @a.r() ::= "<@super.r()>3"
            """;
        WriteFile(TmpDir, "subsub.stg", subsub);
        var subSubGroup = ParseGroup(Path.Combine(TmpDir, "subsub.stg"));
// TODO:        subSubGroup.ImportTemplates(subGroup);
        var ctx = MakeRuntimeContext(group:subSubGroup);
        var st = subSubGroup.FindTemplate("a");
        Assert.NotNull(st);
        var result = Render(st, ctx);
        const string expecting = "Xfoo23Y";
        Assert.Equal(expecting, result);
    }

    [Fact (Skip = "null")]
    public void TestRegionOverrideRefSuperImplicitRegion() {
        const string g = """
            a() ::= "X<@r>foo<@end>Y"
            """;
        WriteFile(TmpDir, "g.stg", g);
        var group = ParseGroup(Path.Combine(TmpDir, "g.stg"));
        Assert.NotNull(group);
        const string sub = """
            @a.r() ::= "A<@super.r()>"
            """;
        WriteFile(TmpDir, "sub.stg", sub);
        var subGroup = ParseGroup(Path.Combine(TmpDir, "sub.stg"));
// TODO:        subGroup.ImportTemplates(group);
        var ctx = MakeRuntimeContext(group:subGroup);
        var st = subGroup.FindTemplate("a");
        Assert.NotNull(st);
        var result = Render(st, ctx);
        const string expecting = "XAfooY";
        Assert.Equal(expecting, result);
    }

    [Fact (Skip = "null")]
    public void TestUnknownRegionDefError() {
        const string g = """
            a() ::= <<
            X<@r()>Y
            >>
            @a.q() ::= "foo"
            """;
        WriteFile(TmpDir, "g.stg", g);
        var group = ParseGroup(Path.Combine(TmpDir, "g.stg"));
        var ctx = MakeRuntimeContext(group:group);
        var st = group.FindTemplate("a");
        Assert.NotNull(st);
        Render(st, ctx);
        const string expecting = "g.stg 4:3: template /a doesn't have a region called q";
        Assert.Equal([expecting], ErrorListener.Errors);
    }

    [Fact (Skip = "null")]
    public void TestSuperRegionRefMissingOk() {
        const string g = """
           a() ::= "X<@r()>Y"
           @a.r() ::= "foo"
           """;
        WriteFile(TmpDir, "g.stg", g);
        var group = ParseGroup(Path.Combine(TmpDir, "g.stg"));
        Assert.NotNull(group);
        // allow this; trap at runtime
        const string sub = """
            @a.r() ::= "A<@super.q()>B" 
            """;
        WriteFile(TmpDir, "sub.stg", sub);
        var subGroup = ParseGroup(Path.Combine(TmpDir, "sub.stg"));
// TODO:        subGroup.ImportTemplates(group);
        var ctx = MakeRuntimeContext(group:subGroup);
        var st = subGroup.FindTemplate("a");
        Assert.NotNull(st);
        var result = Render(st, ctx);
        const string expecting = "XABY";
        Assert.Equal(expecting, result);
    }

    [Fact (Skip = "null")]
    public void TestEmbeddedRegionOnOneLine() {
        const string groupFile = """
            a() ::= <<
            [
              <@r>bar<@end>
            ]
            >>
            """;
        WriteFile(TmpDir, "group.stg", groupFile);
        var group = ParseGroup(Path.Combine(TmpDir, "group.stg"));
        var st = group.FindTemplate("a");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(group:group);
        var expected = $"[{Environment.NewLine}  bar{Environment.NewLine}]";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact (Skip = "null")]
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
        WriteFile(TmpDir, "group.stg", groupFile);
        var group = ParseGroup(Path.Combine(TmpDir, "group.stg"));
        var ctx = MakeRuntimeContext(group:group);
        var st = group.FindTemplate("a");
        Assert.NotNull(st);
        var expected = $"[{Environment.NewLine}  bar{Environment.NewLine}]";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact (Skip = "will revisit the behavior of indented expressions spanning multiple lines for a future release")]
    public void TestEmbeddedSubtemplate() {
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
        WriteFile(TmpDir, "group.stg", groupFile);
        var group = ParseGroup(Path.Combine(TmpDir, "group.stg"));
        var ctx = MakeRuntimeContext(group:group);
        var st = group.FindTemplate("a");
        Assert.NotNull(st);
        var expected = $"[{Environment.NewLine}  bar{Environment.NewLine}]";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

}
