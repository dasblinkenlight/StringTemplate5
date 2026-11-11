namespace Test_StringTemplate5;

public class TestImports : AbstractParserTester {

    public TestImports(ITestOutputHelper output) : base(output) {
    }

    [Fact]
    public void TestImportDir() {
        /*
        dir1
            g.stg has a() that imports dir2 with absolute path
        dir2
            a.st
            b.st
        */
        const string templates = """
            import "dir2"
            a() ::= <<dir1 a>>
            """;
        WriteFile("dir1/g.stg", templates);
        WriteFile("dir2/a.st", "a() ::= <<dir2 a>>");
        WriteFile("dir2/b.st", "b() ::= <<dir2 b>>");
        var lookup = MakeFilesystemLookup();
        var group = lookup.FindGroup("dir1/g.stg");
        Assert.NotNull(group);
        Assert.True(group.TryGetTemplate("b", out var st));
        const string expected = "dir2 b";
        var ctx = MakeRuntimeContext();
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestImportRelativeDir() {
        /*
        dir
            g.stg has a() that imports subdir with relative path
            subdir
                a.st
                b.st
                c.st
        */
        const string templates =
            "import \"subdir\"\n" + // finds subdir in dir
            "a() ::= <<dir1 a>>\n";
        WriteFile("g.stg", templates);
        const string a = "a() ::= <<subdir a>>";
        const string b = "b() ::= <<subdir b>>";
        const string c = "c() ::= <<subdir b>>";
        WriteFile(Path.Combine("subdir", "a.st"), a);
        WriteFile(Path.Combine("subdir", "b.st"), b);
        WriteFile(Path.Combine("subdir", "c.st"), c);
        var lookup = MakeFilesystemLookup();
        var group = lookup.FindGroup("g.stg");
        Assert.NotNull(group);
        // visible only if import worked
        Assert.True(group.TryGetTemplate("b", out var st));
        var ctx = MakeRuntimeContext();
        const string expected = "subdir b";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
        Assert.True(group.TryGetTemplate("c", out st));
        result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestEmptyGroupImportGroupFileSameDir() {
        /*
        dir
            group1.stg that imports group2.stg in same dir with just filename
            group2.stg has c()
        */
        const string groupFile1 = """
             import "group2.stg"
             """;
        WriteFile("group1.stg", groupFile1);
        const string groupFile2 = """
            c() ::= "g2 c"
            """;
        WriteFile("group2.stg", groupFile2);
        var lookup = MakeFilesystemLookup();
        var group1 = lookup.FindGroup("group1.stg");
        Assert.NotNull(group1);
        // should see c()
        Assert.True(group1.TryGetTemplate("c", out var st));
        const string expected = "g2 c";
        var ctx = MakeRuntimeContext();
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestImportGroupFileSameDir() {
        /*
        dir
            group1.stg that imports group2.stg in same dir with just filename
            group2.stg has c()
        */
        const string groupFile1 = """
            import "group2.stg"
            a() ::= "g1 a"
            b() ::= "[<c()>]"
            """;
        WriteFile("group1.stg", groupFile1);
        const string groupFile2 = """
            c() ::= "g2 c"
            """;
        WriteFile("group2.stg", groupFile2);
        var lookup = MakeFilesystemLookup();
        var group1 = lookup.FindGroup("group1.stg");
        Assert.NotNull(group1);
        // should see c()
        Assert.True(group1.TryGetTemplate("c", out var st));
        const string expected = "g2 c";
        var ctx = MakeRuntimeContext();
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
        // references c()
        Assert.True(group1.TryGetTemplate("b", out st));
        result = Render(st, ctx);
        Assert.Equal($"[{expected}]", result);
    }

    [Fact]
    public void TestImportRelativeGroupFile() {
        /*
        dir
            group1.stg that imports group2.stg in same dir with just filename
            subdir
                group2.stg has c()
        */
        const string groupFile1 = """
            import "subdir/group2.stg"
            a() ::= "g1 a"
            b() ::= "<c()>"
            """;
        WriteFile("group1.stg", groupFile1);
        const string groupFile2 = """
            c() ::= "g2 c"
            """;
        WriteFile(Path.Combine("subdir", "group2.stg"), groupFile2);
        var lookup = MakeFilesystemLookup();
        var group1 = lookup.FindGroup("group1.stg");
        Assert.NotNull(group1);
        // should see c()
        Assert.True(group1.TryGetTemplate("c", out var st));
        const string expected = "g2 c";
        var ctx = MakeRuntimeContext();
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestImportTemplateFileSameDir() {
        /*
        dir
            group1.stg // imports c.st
            c.st
        */
        const string groupFile = """
            import "c.st"
            a() ::= "g1 a"
            b() ::= "<c()>"
            """;
        WriteFile("group1.stg", groupFile);
        WriteFile("c.st",
            """
            c() ::= "c"
            """);
        var lookup = MakeFilesystemLookup();
        var group1 = lookup.FindGroup("group1.stg");
        Assert.NotNull(group1);
        // should see c()
        Assert.True(group1.TryGetTemplate("c", out var st));
        const string expected = "c";
        var ctx = MakeRuntimeContext();
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestImportRelativeTemplateFile() {
        /*
        dir
            group1.stg // imports c.st
            subdir
                c.st
        */
        const string groupFile = """
            import "subdir/c.st"
            a() ::= "g1 a"
            b() ::= "<c()>"
            """;
        WriteFile("group1.stg", groupFile);
        const string stFile = """
             c() ::= "c"
             """;
        WriteFile(Path.Combine("subdir", "c.st"), stFile);
        var lookup = MakeFilesystemLookup();
        var group1 = lookup.FindGroup("group1.stg");
        Assert.NotNull(group1);
        // should see c()
        Assert.True(group1.TryGetTemplate("c", out var st));
        const string expected = "c";
        var ctx = MakeRuntimeContext();
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestImportTemplateFromAnotherGroupObject() {
        /*
        dir1
            a.st
            b.st
        dir2
            a.st
        */
        const string a1 = "a() ::= <<dir1 a>>\n";
        const string b = "b() ::= <<dir1 b>>\n";
        WriteFile(Path.Combine("dir1", "a.st"), a1);
        WriteFile(Path.Combine("dir1", "b.st"), b);
        const string a2 = "a() ::= << <b()> >>";
        WriteFile(Path.Combine("dir2", "a.st"), a2);
        var lookup = MakeFilesystemLookup();
        var group1 = lookup.FindGroup("dir1");
        Assert.NotNull(group1);
        var group2 = lookup.FindGroup("dir2");
        Assert.NotNull(group2);
        group2.ImportTemplates(group1);
        Assert.True(group2.TryGetTemplate("b", out var st));
        const string expected1 = "dir1 b";
        var ctx = MakeRuntimeContext();
        var result = Render(st, ctx);
        Assert.Equal(expected1, result);
        // do it again, but make a template ref imported template
        Assert.True(group2.TryGetTemplate("a", out st));
        const string expected2 = " dir1 b ";
        result = Render(st, ctx);
        Assert.Equal(expected2, result);
    }

    [Fact]
    public void TestImportTemplateInGroupFileFromDir() {
        const string a = "a() ::= << <b()> >>";
        WriteFile(Path.Combine("x", "a.st"), a);
        const string groupFile = """
            b() ::= "group file b"
            c() ::= "group file c"
            """;
        WriteFile(Path.Combine("y", "group.stg"), groupFile);
        var lookup = MakeFilesystemLookup();
        var group1 = lookup.FindGroup("x");
        Assert.NotNull(group1);
        var group2 = lookup.FindGroup(Path.Combine("y", "group.stg"));
        Assert.NotNull(group2);
        group2.ImportTemplates(group1);
        group1.ImportTemplates(group2);
        Assert.True(group1.TryGetTemplate("a", out var st));
        var ctx = MakeRuntimeContext();
        const string expected = " group file b ";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestImportTemplateInGroupFileFromGroupFile() {
        const string groupFile1 = """
            a() ::= "g1 a"
            b() ::= "<c()>"
            """;
        WriteFile(Path.Combine("x", "group.stg"), groupFile1);
        const string groupFile2 = """
            b() ::= "g2 b"
            c() ::= "g2 c"
            """;
        WriteFile(Path.Combine("y", "group.stg"), groupFile2);
        var lookup = MakeFilesystemLookup();
        var group1 = lookup.FindGroup(Path.Combine("x", "group.stg"));
        Assert.NotNull(group1);
        var group2 = lookup.FindGroup(Path.Combine("y", "group.stg"));
        Assert.NotNull(group2);
        group1.ImportTemplates(group2);
        Assert.True(group1.TryGetTemplate("b", out var st));
        var ctx = MakeRuntimeContext();
        const string expected = "g2 c";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestImportTemplateFromSubdir() {
        // /x/subdir/a and /y/subdir/b
        const string a = "a() ::= << <subdir/b()> >>";
        const string b = "b() ::= <<x's subdir/b>>";
        WriteFile(Path.Combine("x", "subdir", "a.st"), a);
        WriteFile(Path.Combine("y", "subdir", "b.st"), b);
        var lookup = MakeFilesystemLookup();
        var group1 = lookup.FindGroup("x");
        Assert.NotNull(group1);
        var group2 = lookup.FindGroup("y");
        Assert.NotNull(group2);
        group1.ImportTemplates(group2);
        Assert.True(group1.TryGetTemplate("subdir/a", out var st));
        var ctx = MakeRuntimeContext();
        const string expected = " x's subdir/b ";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestImportTemplateFromGroupFile() {
        // /x/subdir/a and /y/subdir.stg which has a and b
        const string a = "a() ::= << <subdir/b()> >>"; // get b imported from subdir.stg
        WriteFile(Path.Combine("x", "subdir", "a.st"), a);
        const string groupFile = """
            a() ::= "group file: a"
            b() ::= "group file: b"
            """;
        WriteFile(Path.Combine("y", "subdir.stg"), groupFile);
        var lookup = MakeFilesystemLookup();
        var group1 = lookup.FindGroup("x");
        Assert.NotNull(group1);
        var group2 = lookup.FindGroup("y");
        Assert.NotNull(group2);
        group1.ImportTemplates(group2);
        Assert.True(group1.TryGetTemplate("subdir/a", out var st));
        Assert.True(group1.TryGetTemplate("subdir/b", out _));
        var ctx = MakeRuntimeContext();
        const string expected = " group file: b ";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestPolymorphicTemplateReference() {
        /*
        d1
            b.st
        d2
            a.st
            b.st
        */
        const string b = "b() ::= <<dir1 b>>";
        WriteFile(Path.Combine("d1", "b.st"), b);
        const string a = "a() ::= << <b()> >>";
        const string b2 = "b() ::= <<dir2 b>>\n";
        WriteFile(Path.Combine("d2", "a.st"), a);
        WriteFile(Path.Combine("d2", "b.st"), b2);
        var lookup = MakeFilesystemLookup();
        var group1 = lookup.FindGroup("d1");
        Assert.NotNull(group1);
        var group2 = lookup.FindGroup("d2");
        Assert.NotNull(group2);
        group1.ImportTemplates(group2);
        // normal lookup; a created from dir2 calls dir2.b
        Assert.True(group2.TryGetTemplate("a", out var st));
        const string expected1 = " dir2 b ";
        var ctx = MakeRuntimeContext();
        var result = Render(st, ctx);
        Assert.Equal(expected1, result);
        // polymorphic lookup; a created from dir1 calls dir2.a which calls dir1.b
        Assert.True(group1.TryGetTemplate("a", out st));
        const string expected2 = " dir1 b ";
        result = Render(st, ctx);
        Assert.Equal(expected2, result);
    }

    [Fact]
    public void TestSuper() {
        const string a = "a() ::= <<dir1 a>>";
        const string b = "b() ::= <<dir1 b>>";
        WriteFile(Path.Combine("d1", "a.st"), a);
        WriteFile(Path.Combine("d1", "b.st"), b);
        const string a2 = "a() ::= << [<super.a()>] >>\n";
        WriteFile(Path.Combine("d2", "a.st"), a2);
        var lookup = MakeFilesystemLookup();
        var group1 = lookup.FindGroup("d1");
        Assert.NotNull(group1);
        var group2 = lookup.FindGroup("d2");
        Assert.NotNull(group2);
        group1.ImportTemplates(group2);
        group2.ImportTemplates(group1);
        Assert.True(group2.TryGetTemplate("a", out var st));
        const string expected = " [dir1 a] ";
        var ctx = MakeRuntimeContext();
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestPolymorphicSuperThreeLevels() {
        /*
        d0          imports d2
            b.st
        d2          imports d1
            a.st    calls super.a()
        d1
            a.st    calls b()
            b.st
        */
        WriteFile(Path.Combine("d0", "b.st"), "b() ::= <<d0 b>>");
        WriteFile(Path.Combine("d2", "a.st"), "a() ::= <<[<super.a()>]>>");
        WriteFile(Path.Combine("d1", "a.st"), "a() ::= <<(d1 a <b()>)>>");
        WriteFile(Path.Combine("d1", "b.st"), "b() ::= <<d1 b>>");
        var lookup = MakeFilesystemLookup();
        var group0 = lookup.FindGroup("d0");
        Assert.NotNull(group0);
        var group1 = lookup.FindGroup("d1");
        Assert.NotNull(group1);
        var group2 = lookup.FindGroup("d2");
        Assert.NotNull(group2);
        group0.ImportTemplates(group2);
        group2.ImportTemplates(group1);
        var ctx = MakeRuntimeContext();
        // non-polymorphic: d2.a calls super into d1.a, which calls d1.b
        Assert.True(group2.TryGetTemplate("a", out var st));
        Assert.Equal("[(d1 a d1 b)]", Render(st, ctx));
        // polymorphic: super.a() is looked up in d2's imports (not d0's, which would
        // find d2.a again and recurse), while b() still resolves from d0
        Assert.True(group0.TryGetTemplate("a", out st));
        Assert.Equal("[(d1 a d0 b)]", Render(st, ctx));
    }

    [Fact]
    public void TestPolymorphicReferenceFromSubtemplate() {
        // the anonymous subtemplate inherits the resolve-from group of its enclosing template
        var group2 = ParseGroup("a() ::= \"<names:{n | <b(n)>}>\"\nb(n) ::= \"[g2 <n>]\"\n");
        var group1 = ParseGroup("b(n) ::= \"[g1 <n>]\"\n");
        group1.ImportTemplates(group2);
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("names", new[] { "x", "y" })));
        Assert.True(group2.TryGetTemplate("a", out var st));
        Assert.Equal("[g2 x][g2 y]", Render(st, ctx));
        Assert.True(group1.TryGetTemplate("a", out st));
        Assert.Equal("[g1 x][g1 y]", Render(st, ctx));
    }

    [Fact]
    public void TestPolymorphicReferenceFromMap() {
        // templates applied with ':' are resolved from the resolve-from group as well
        var group2 = ParseGroup("a() ::= \"<names:b()>\"\nb(n) ::= \"[g2 <n>]\"\n");
        var group1 = ParseGroup("b(n) ::= \"[g1 <n>]\"\n");
        group1.ImportTemplates(group2);
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("names", new[] { "x", "y" })));
        Assert.True(group2.TryGetTemplate("a", out var st));
        Assert.Equal("[g2 x][g2 y]", Render(st, ctx));
        Assert.True(group1.TryGetTemplate("a", out st));
        Assert.Equal("[g1 x][g1 y]", Render(st, ctx));
    }

    [Fact]
    public void TestImportedTemplateSeesItsOwnDictionary() {
        // a template keeps access to dictionaries of the group where it is defined,
        // even when it is rendered through an importing group
        var group2 = ParseGroup("a() ::= \"<d.k>\"\nd ::= [\"k\":\"g2 value\"]\n");
        var group1 = ParseGroup("c() ::= \"c\"\n");
        group1.ImportTemplates(group2);
        var ctx = MakeRuntimeContext();
        Assert.True(group2.TryGetTemplate("a", out var st));
        Assert.Equal("g2 value", Render(st, ctx));
        Assert.True(group1.TryGetTemplate("a", out st));
        Assert.Equal("g2 value", Render(st, ctx));
    }

    [Fact]
    public void TestUnloadImportedTemplate() {
        const string a1 = "a() ::= <<dir1 a>>";
        const string b = "b() ::= <<dir1 b>>";
        WriteFile(Path.Combine("d1", "a.st"), a1);
        WriteFile(Path.Combine("d1", "b.st"), b);
        const string a2 = "a() ::= << <b()> >>\n";
        WriteFile(Path.Combine("d2", "a.st"), a2);
        var lookup = MakeFilesystemLookup();
        var group1 = lookup.FindGroup("d1");
        Assert.NotNull(group1);
        var group2 = lookup.FindGroup("d2");
        Assert.NotNull(group2);
        group2.ImportTemplates(group1);
        Assert.True(group2.TryGetTemplate("a", out var st));
        Assert.True(group2.TryGetTemplate("b", out var st2));
        var lookupNew = MakeFilesystemLookup();
        var group1new = lookupNew.FindGroup("d1");
        Assert.NotNull(group1new);
        var group2new = lookupNew.FindGroup("d2");
        Assert.NotNull(group2new);
        group2new.ImportTemplates(group1new);
        Assert.True(group2new.TryGetTemplate("a", out var stNew));
        Assert.True(group2new.TryGetTemplate("b", out var st2New));
        Assert.NotSame(st, stNew);
        Assert.NotSame(st2, st2New);
        const string expected1 = " dir1 b ";
        var ctx = MakeRuntimeContext();
        var result = Render(st, ctx);
        Assert.Equal(expected1, result);
        result = Render(st2, ctx);
        const string expected2 = "dir1 b";
        Assert.Equal(expected2, result);
    }

    [Fact]
    public void TestUnloadImportedTemplatedSpecifiedInGroupFile() {
        WriteFile("t.stg", """
            import "g1.stg"
            main() ::= <<
            v1-<f()>
            >>
            """);
        WriteFile("g1.stg", "f() ::= <<g1>>");
        WriteFile("g2.stg", """
            f() ::= "g2"
            f2() ::= "f2"
            """);
        var lookup = MakeFilesystemLookup();
        var group = lookup.FindGroup("t");
        Assert.NotNull(group);
        Assert.True(group.TryGetTemplate("main", out var st));
        var ctx = MakeRuntimeContext();
        Assert.Equal("v1-g1", Render(st, ctx));
        // Change the imports of group t.
        WriteFile("t.stg", """
            import "g2.stg"
            main() ::= <<
            v2-<f()>;<f2()>
            >>
            """);
        var lookupNew = MakeFilesystemLookup();
        group = lookupNew.FindGroup("t");
        Assert.NotNull(group);
        Assert.True(group.TryGetTemplate("main", out st));
        Assert.Equal("v2-g2;f2", Render(st, ctx));
    }

    [Fact]
    public void TestGroupFileInDirImportsAGroupDir() {
        /*
        dir
            g.stg has a() that imports subdir with relative path
            subdir
                b.st
                c.st
        */
        const string templates = """
            import "subdir"
            a() ::= "a: <b()>"
            """;
        WriteFile("g.stg", templates);
        WriteFile(Path.Combine("subdir", "b.st"), """
            b() ::= "b: <c()>"
            """);
        WriteFile(Path.Combine("subdir", "c.st"), """
            c() ::= "subdir c"
            """);
        var lookup = MakeFilesystemLookup();
        var group = lookup.FindGroup("g");
        Assert.NotNull(group);
        Assert.True(group.TryGetTemplate("a", out var st));
        const string expected = "a: b: subdir c";
        var ctx = MakeRuntimeContext();
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestSelfImportIsAllowed() {
        const string templates = """
            a() ::= "a: <b()>"
            """;
        var group = ParseGroup(templates);
        group.ImportTemplates(group);
        Assert.True(group.TryGetTemplate("a", out _));
        var b = group.FindTemplate("b");
        Assert.Null(b);
    }

    [Fact]
    public void TestImportMissingTemplateFile() {
        WriteFile("g.stg", "import \"missing.st\"\na() ::= \"a\"\n");
        var lookup = MakeFilesystemLookup();
        var group = lookup.FindGroup("g");
        Assert.NotNull(group);
        Assert.Equal([" 0:-1: can't find template(s) in import \"missing.st\""], Errors);
    }

    [Fact]
    public void TestSuperFromStandaloneTemplateThroughFolderGroupImports() {
        // a standalone template is defined in its folder's group, so super reaches that group's imports
        WriteFile(Path.Combine("d1", "a.st"), "a() ::= \"[<super.a()>]\"");
        WriteFile(Path.Combine("d2", "a.st"), "a() ::= \"d2 a\"");
        var lookup = MakeFilesystemLookup();
        var group1 = lookup.FindGroup("d1");
        Assert.NotNull(group1);
        var group2 = lookup.FindGroup("d2");
        Assert.NotNull(group2);
        group1.ImportTemplates(group2);
        var st = lookup.FindTemplate("d1/a");
        Assert.NotNull(st);
        Assert.Equal("[d2 a]", Render(st, MakeRuntimeContext()));
    }

}
