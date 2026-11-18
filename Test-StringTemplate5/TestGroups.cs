using StringTemplate5;
using StringTemplate5.Runtime;

namespace Test_StringTemplate5;

public class TestGroups : AbstractParserTester {

    public TestGroups(ITestOutputHelper output) : base(output) {
    }

    [Fact]
    public void TestSimpleGroup() {
        const string template = "a(x) ::= <<foo>>";
        var st = CompileTemplateDef(template);
        Assert.NotNull(st);
        const string expected = "foo";
        var ctx = MakeRuntimeContext();
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestEscapeOneRightAngle() {
        const string template = "a(x) ::= << > >>";
        var st = CompileTemplateDef(template);
        Assert.NotNull(st);
        const string expected = " > ";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("x", "parrt")));
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestEscapeJavaRightShift() {
        const string template = @"a(x) ::= << \>> >>";
        var st = CompileTemplateDef(template);
        Assert.NotNull(st);
        const string expected = " >> ";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("x", "parrt")));
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestEscapeJavaRightShift2() {
        const string template = @"a(x) ::= << >\> >>";
        var st = CompileTemplateDef(template);
        Assert.NotNull(st);
        const string expected = " >> ";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("x", "parrt")));
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestEscapeJavaRightShiftAtRightEdge() {
        const string template = @"a(x) ::= <<\>>>";
        var st = CompileTemplateDef(template);
        Assert.NotNull(st);
        const string expected = "\\>";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("x", "parrt")));
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestEscapeJavaRightShiftAtRightEdge2() {
        const string template = @"a(x) ::= <<>\>>>";
        var st = CompileTemplateDef(template);
        Assert.NotNull(st);
        const string expected = ">>";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("x", "parrt")));
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestSimpleGroupFromString() {
        const string templates = """
            a(x) ::= <<foo>>
            b() ::= <<bar>>

            """;
        var group = ParseGroup(templates);
        var ctx = MakeRuntimeContext();
        Assert.True(group.TryGetTemplate("a", out var st));
        const string expected = "foo";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestGroupWithTwoTemplates() {
        WriteFile("a.st", "a(x) ::= <<foo>>");
        WriteFile("b.st", "b() ::= \"bar\"");
        var lookup = MakeFilesystemLookup();
        var st1 = lookup.FindTemplate("a");
        Assert.NotNull(st1);
        var st2 = lookup.FindTemplate("b");
        Assert.NotNull(st2);
        const string expected = "foobar";
        var ctx = MakeRuntimeContext();
        var result = Render(st1, ctx) + Render(st2, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestSubdir() {
        // /Root/a and /Root/subdir/b
        WriteFile("a.st", "a(x) ::= <<foo>>");
        WriteFile("subdir/b.st", "b() ::= \"bar\"");
        var lookup = MakeFilesystemLookup();
        var a = lookup.FindTemplate("a");
        Assert.NotNull(a);
        var b1 = lookup.FindTemplate("/subdir/b");
        Assert.NotNull(b1);
        var b2 = lookup.FindTemplate("subdir/b");
        Assert.NotNull(b2);
        var ctx = MakeRuntimeContext();
        Assert.Equal("foo", Render(a, ctx));
        Assert.Equal("bar", Render(b1, ctx));
        Assert.Equal("bar", Render(b2, ctx));
    }

    [Fact]
    public void TestSubdirWithSubtemplate() {
        WriteFile("subdir/a.st", "a(x) ::= \"<x:{y|<y>}>\"");
        var lookup = MakeFilesystemLookup();
        var st = lookup.FindTemplate("/subdir/a");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("x", (string[]) ["a", "b"])));
        Assert.Equal("ab", Render(st, ctx));
    }

    [Fact]
    public void TestGroupFileInDir() {
        // /Root/a and /Root/group.stg with b and c templates
        WriteFile("a.st", "a(x) ::= <<foo>>");
        const string groupFile = """
            b() ::= "bar"
            c() ::= "duh"

            """;
        WriteFile( "group.stg", groupFile);
        var lookup = MakeFilesystemLookup();
        var a = lookup.FindTemplate("a");
        Assert.NotNull(a);
        var b = lookup.FindTemplate("/group/b");
        Assert.NotNull(b);
        var c = lookup.FindTemplate("/group/c");
        Assert.NotNull(c);
        var ctx = MakeRuntimeContext();
        Assert.Equal("foo", Render(a, ctx));
        Assert.Equal("bar", Render(b, ctx));
        Assert.Equal("duh", Render(c, ctx));
    }

    [Fact]
    public void TestSubSubdir() {
        // /Root/a and /Root/subdir/b
        WriteFile("a.st", "a(x) ::= <<foo>>");
        WriteFile("sub1/sub2/b.st", "b() ::= \"bar\"");
        var lookup = MakeFilesystemLookup();
        var a = lookup.FindTemplate("a");
        Assert.NotNull(a);
        var b = lookup.FindTemplate("/sub1/sub2/b");
        Assert.NotNull(b);
        var ctx = MakeRuntimeContext();
        Assert.Equal("foobar", Render(a, ctx) + Render(b, ctx));
    }

    [Fact]
    public void TestGroupFileInSubDir() {
        // /Root/a and /Root/subdir/group.stg with b and c templates
        WriteFile("a.st", "a(x) ::= <<foo>>");
        const string groupFile = """
            b() ::= "bar"
            c() ::= "duh"

            """;
        WriteFile("subdir/group.stg", groupFile);
        var lookup = MakeFilesystemLookup();
        var a = lookup.FindTemplate("a");
        Assert.NotNull(a);
        var b = lookup.FindTemplate("/subdir/group/b");
        Assert.NotNull(b);
        var c = lookup.FindTemplate("/subdir/group/c");
        Assert.NotNull(c);
        var ctx = MakeRuntimeContext();
        Assert.Equal("foobarduh", Render(a, ctx) + Render(b, ctx) + Render(c, ctx));
    }

    [Fact]
    public void TestDupDef() {
        const string groupFile = """
            b() ::= "bar"
            b() ::= "duh"

            """;
        WriteFile("group.stg", groupFile);
        var lookup = MakeFilesystemLookup();
        var b = lookup.FindTemplate("group/b");
        Assert.NotNull(b);
        // the source is the group file's full path, whether it is reached as a group or through a template name
        var expected = $"{Path.Combine(Root.FullName, "group.stg")} 2:0: redefinition of template b";
        Assert.Equal([expected], Errors);
        var ctx = MakeRuntimeContext();
        // we keep the first non-duplicated instance
        Assert.Equal("bar", Render(b, ctx, expectErrors:true));
    }

    [Fact]
    public void TestAlias() {
        const string templates = """
            a() ::= "bar"
            b ::= a

            """;
        var group = ParseGroup(templates);
        Assert.True(group.TryGetTemplate("b", out var st));
        const string expected = "bar";
        var ctx = MakeRuntimeContext();
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestAliasWithArgs() {
        const string templates = """
            a(x,y) ::= "<x><y>"
            b ::= a

            """;
        var group = ParseGroup(templates);
        Assert.True(group.TryGetTemplate("b", out var st));
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("x", 1), ("y", 2)));
        const string expected = "12";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestSimpleDefaultArg() {
        const string a = "a() ::= << <b()> >>\n";
        const string b = """
            b(x="foo") ::= "<x>" 
            """;
        WriteFile("a.st", a);
        WriteFile("b.st", b);
        var lookup = MakeFilesystemLookup();
        var st = lookup.FindTemplate("a");
        Assert.NotNull(st);
        const string expected = " foo ";
        var ctx = MakeRuntimeContext();
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestDefaultArgument() {
        const string templates = """
            method(name) ::= <<
            <stat(name)>
            >>
            stat(name,value="99") ::= "x=<value>; // <name>"
            """;
        var group = ParseGroup(templates);
        Assert.True(group.TryGetTemplate("method", out var b));
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("name", "foo")));
        const string expected = "x=99; // foo";
        var result = Render(b, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestVariablesDoNotReachParametersOfCalledTemplates() {
        const string templates = """
            page(title, homeUrl) ::= <<
            <title>
            <link(homeUrl)>
            >>
            link(url, title="Home") ::= "<title>: <url>"
            """;
        var group = ParseGroup(templates);
        Assert.True(group.TryGetTemplate("page", out var page));
        var ctx = MakeRuntimeContext(
            newLine: "\n",
            runtimeVars: MakeRuntimeVariables(("title", "Products"), ("homeUrl", "/")));
        const string expected = "Products\nHome: /";
        var result = Render(page, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestBooleanDefaultArguments() {
        const string templates ="""
            method(name) ::= <<
            <stat(name)>
            >>
            stat(name,x=true,y=false) ::= "<name>; <x> <y>"
            """;
        var group = ParseGroup(templates);
        Assert.True(group.TryGetTemplate("method", out var b));
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("name", "foo")));
        const string expected = "foo; true false";
        var result = Render(b, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestDefaultArgument2() {
        const string templates = """
            stat(name,value="99") ::= "x=<value>; // <name>"
            """;
        var group = ParseGroup(templates);
        Assert.True(group.TryGetTemplate("stat", out var b));
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("name", "foo")));
        const string expected = "x=99; // foo";
        var result = Render(b, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestSubtemplateAsDefaultArgSeesOtherArgsDefaults() {
        const string templates = """
            t(x,z="foo",y={<x:{s|<s><z>}>}) ::= <<
            x: <x>
            y: <y>
            >>
            """;
        var group = ParseGroup(templates);
        Assert.True(group.TryGetTemplate("t", out var b));
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("x", "a")));
        const string expected = """
            x: a
            y: afoo
            """;
        var result = Render(b, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestSubtemplateAsDefaultArgSeesOtherArgsDefaultsOutOfOrder() {
        const string templates = """
            t(x,y={<x:{s|<s><z>}>},z="foo") ::= <<
            x: <x>
            y: <y>
            >>
            """;
        var group = ParseGroup(templates);
        Assert.True(group.TryGetTemplate("t", out var b));
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("x", "a")));
        const string expected = """
            x: a
            y: afoo
            """;
        var result = Render(b, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestSubtemplateAsDefaultArgSeesOtherArgs() {
        const string templates = """
            t(x,z="foo",y={<x:{s|<s><z>}>}) ::= <<
            x: <x>
            y: <y>
            >>
            """;
        var group = ParseGroup(templates);
        Assert.True(group.TryGetTemplate("t", out var b));
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("x", "a"), ("z", "bar")));
        const string expected2 = """
            x: a
            y: abar
            """;
        var result = Render(b, ctx);
        Assert.Equal(expected2, result);
    }

    [Fact]
    public void TestEarlyEvalOfDefaultArgs() {
        const string template =
            "s(x,y={<(x)>}) ::= \"<x><y>\"\n"; // should see x in def arg
        var b = CompileTemplateDef(template);
        Assert.NotNull(b);
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("x", "a")));
        const string expected = "aa";
        var result = Render(b, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestDefaultArgumentAsSimpleTemplate() {
        const string template = """
            stat(name,value={99}) ::= "x=<value>; // <name>"
            """;
        var b = CompileTemplateDef(template);
        Assert.NotNull(b);
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("name", "foo")));
        const string expected = "x=99; // foo";
        var result = Render(b, ctx);
        Assert.Equal(expected, result);
    }

    private class Field {
        #pragma warning disable CS0414 // Field is assigned but its value is never used
        public string name = "parrt";
        public int n = 0;
        #pragma warning restore CS0414 // Field is assigned but its value is never used
        public override string ToString() {
            return "Field";
        }
    }

    [Fact]
    public void TestDefaultArgumentManuallySet() {
        // set arg f manually for stat(f=f)
        const string templates = """
            method(fields) ::= <<
            <fields:{f | <stat(f)>}>
            >>
            stat(f,value={<f.name>}) ::= "x=<value>; // <f.name>"
            """;
        var group = ParseGroup(templates);
        Assert.True(group.TryGetTemplate("method", out var m));
        var ctx = MakeRuntimeContext(
            runtimeVars: MakeRuntimeVariables(("fields",  new Field())));
        const string expected = "x=parrt; // parrt";
        var result = Render(m, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestDefaultArgumentSeesVarFromDynamicScoping() {
        const string templates = """
            method(fields) ::= <<
            <fields:{f | <stat()>}>
            >>
            stat(value={<f.name>}) ::= "x=<value>; // <f.name>"
            """;
        var group = ParseGroup(templates);
        Assert.True(group.TryGetTemplate("method", out var m));
        var ctx = MakeRuntimeContext(
            runtimeVars: MakeRuntimeVariables(("fields",  new Field())));
        const string expected = "x=parrt; // parrt";
        var result = Render(m, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestDefaultArgumentImplicitlySet2() {
        // f of stat is implicit first arg
        const string templates = """
            method(fields) ::= <<
            <fields:{f | <f:stat()>}>
            >>
            stat(f,value={<f.name>}) ::= "x=<value>; // <f.name>"
            """;
        var group = ParseGroup(templates);
        Assert.True(group.TryGetTemplate("method", out var m));
        var ctx = MakeRuntimeContext(
            runtimeVars: MakeRuntimeVariables(("fields",  new Field())));
        const string expected = "x=parrt; // parrt";
        var result = Render(m, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestDefaultArgumentAsTemplate() {
        const string templates = """
            method(name,size) ::= <<
            <stat(name)>
            >>
            stat(name,value={<name>}) ::= "x=<value>; // <name>"
            """;
        var group = ParseGroup(templates);
        Assert.True(group.TryGetTemplate("method", out var b));
        var ctx = MakeRuntimeContext(
            runtimeVars: MakeRuntimeVariables(("name", "foo"), ("size", "2")));
        const string expected = "x=foo; // foo";
        var result = Render(b, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestDefaultArgumentAsTemplate2() {
        const string templates = """
            method(name,size) ::= <<
            <stat(name)>
            >>
            stat(name,value={ [<name>] }) ::= "x=<value>; // <name>"
            """;
        var group = ParseGroup(templates);
        Assert.True(group.TryGetTemplate("method", out var b));
        var ctx = MakeRuntimeContext(
            runtimeVars: MakeRuntimeVariables(("name", "foo"), ("size", "2")));
        const string expected = "x=[foo] ; // foo"; // won't see ' ' after '=' since it's an indent
        var result = Render(b, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestDoNotUseDefaultArgument() {
        const string templates = """
            method(name) ::= <<
            <stat(name,"34")>
            >>
            stat(name,value="99") ::= "x=<value>; // <name>"
            """;
        var group = ParseGroup(templates);
        Assert.True(group.TryGetTemplate("method", out var b));
        var ctx = MakeRuntimeContext(
            runtimeVars: MakeRuntimeVariables(("name", "foo")));
        const string expected = "x=34; // foo";
        var result = Render(b, ctx);
        Assert.Equal(expected, result);
    }

    /**
     * When the anonymous template specified as a default value for a formal arg
     * contains a syntax error, parser reports that syntax error at the top level.
     */
    [Fact]
    public void TestHandleBuggyDefaultArgument() {
        const string  templates = """
            main(a={(<"")>}) ::= "" 
            """; //     ^
        var group = ParseGroup(templates);
        Assert.True(group.TryGetTemplate("main", out _));
        Assert.Equal(["<str> 0:4: extraneous input ')' expecting {SEMI, RDELIM}"], Errors);
    }

    private class Counter {
        private int n;
        public override string ToString() {
            return (n++).ToString();
        }
    }

    [Fact]
    public void TestDefaultArgumentInParensToEvalEarly() {
        const string templates = """
            A(x) ::= "<B()>"
            B(y={<(x)>}) ::= "<y> <x> <x> <y>"
            """;
        var group = ParseGroup(templates);
        Assert.True(group.TryGetTemplate("A", out var a));
        var ctx = MakeRuntimeContext(
            runtimeVars: MakeRuntimeVariables(("x", new Counter())));
        const string expected = "0 1 2 0";
        var result = Render(a, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestTrueFalseArgs() {
        const string templates = """
            f(x,y) ::= "<x><y>"
            g() ::= "<f(true,{a})>"
            """;
        var group = ParseGroup(templates);
        Assert.True(group.TryGetTemplate("g", out var st));
        const string expected = "truea";
        var ctx = MakeRuntimeContext();
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestNamedArgsInOrder() {
        const string templates = """
            f(x,y) ::= "<x><y>"
            g() ::= "<f(x={a},y={b})>"
            """;
        var group = ParseGroup(templates);
        Assert.True(group.TryGetTemplate("g", out var st));
        const string expected = "ab";
        var ctx = MakeRuntimeContext();
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestNamedArgsOutOfOrder() {
        const string templates = """
            f(x,y) ::= "<x><y>"
            g() ::= "<f(y={b},x={a})>"
            """;
        var group = ParseGroup(templates);
        Assert.True(group.TryGetTemplate("g", out var st));
        const string expected = "ab";
        var ctx = MakeRuntimeContext();
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestUnknownNamedArg() {
        const string templates = """
            f(x,y) ::= "<x><y>"
            g() ::= "<f(x={a},z={b})>"
            """;
        var group = ParseGroup(templates);
        Assert.True(group.TryGetTemplate("g", out var b));
        var ctx = MakeRuntimeContext();
        Render(b, ctx, expectErrors: true);
        Assert.Equal(["argument name does not match argument names in template: z"], Errors);
    }

    [Fact]
    public void TestMissingNamedArg() {
        const string templates =
            "f(x,y) ::= \"<x><y>\"\n" +
            "g() ::= \"<f(x={a},{b})>\"";
        var group = ParseGroup(templates);
        Assert.True(group.TryGetTemplate("g", out _));
        Assert.Equal([
            "<str> 0:9: mismatched input '{' expecting ELLIPSIS",
            "<str> 0:11: mismatched input '}' expecting <EOF>"],
            Errors);
    }

    [Fact]
    public void TestNamedArgsNotAllowInIndirectInclude() {
        const string templates =
            "f(x,y) ::= \"<x><y>\"\n" +
            "g(name) ::= \"<(name)(x={a},y={b})>\"";
        var group = ParseGroup(templates);
        Assert.True(group.TryGetTemplate("g", out var b));
        var ctx = MakeRuntimeContext();
        Render(b, ctx, expectErrors: true);
        Assert.Equal(["invalid template name specifier in indirect template invocation"], Errors);
    }

    [Fact]
    public void TestCantSeeGroupDirIfGroupFileOfSameName() {
        const string a = "a() ::= <<dir1 a>>\n";
        WriteFile("group/a.st", a); // can't see this file
        const string templates = "b() ::= \"group file b\"\n";
        WriteFile("group.stg", templates);
        var lookup = MakeFilesystemLookup();
        var ctx = MakeRuntimeContext();
        var missing = lookup.FindTemplate("group/a"); // can't see
        Assert.Null(missing);
        var b = lookup.FindTemplate("group/b");
        Assert.NotNull(b);
        Assert.Equal("group file b", Render(b, ctx));
    }

    [Fact]
    public void TestCachingSimpleGroup() {
        const string a = "a(x) ::= <<foo>>";
        const string b = "b() ::= <<bar>>";
        WriteFile("a.st", a);
        WriteFile("b.st", b);
        var lookup = MakeFilesystemLookup();
        var st1 = lookup.FindTemplate("a");
        Assert.NotNull(st1);
        var st2 = lookup.FindTemplate("a");
        Assert.NotNull(st2);
        // lookup caches the template
        Assert.Same(st1, st2);
        var newLookup = MakeFilesystemLookup();
        var st = newLookup.FindTemplate("a");
        Assert.NotNull(st);
        Assert.NotSame(st1, st);
        const string expected = "foo";
        var ctx = MakeRuntimeContext();
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestLoadInvalidTemplate() {
        WriteFile("invalid.st", "mismatched() ::= <<hello>>");
        var lookup = MakeFilesystemLookup();
        var st = lookup.FindTemplate("invalid");
        Assert.Null(st);
    }

    [Fact]
    public void TestUnloadingGroupFile() {
        const string templates = """
            a(x) ::= <<foo>>
            b() ::= <<bar>>
            """;
        WriteFile("group.stg", templates);
        var lookup = MakeFilesystemLookup();
        var group1 = lookup.FindGroup("group");
        Assert.NotNull(group1);
        var group2 = lookup.FindGroup("group");
        Assert.NotNull(group2);
        // lookup caches the group
        Assert.Same(group1, group2);
        var newLookup = MakeFilesystemLookup();
        var group = newLookup.FindGroup("group");
        Assert.NotNull(group);
        Assert.NotSame(group1, group); // diff objects
        const string expected1 = "foo";
        var ctx = MakeRuntimeContext();
        Assert.True(group.TryGetTemplate("a", out var st));
        var result = Render(st, ctx);
        Assert.Equal(expected1, result);
        Assert.True(group.TryGetTemplate("b", out st));
        Assert.NotNull(st);
        const string expected2 = "bar";
        result = Render(st, ctx);
        Assert.Equal(expected2, result);
    }

    [Fact]
    public void TestGroupFileImport() {
        // /Root/group1.stg (a template) and /Root/group2.stg with b.
        // group1 imports group2, template "a" includes template "b"
        const string groupFile1 = """
            import "group2.stg"
            a(x) ::= <<
            foo<b()>
            >>
            """;
        WriteFile("group1.stg", groupFile1);
        const string groupFile2 = """
            b() ::= "bar"
            """;
        WriteFile("group2.stg", groupFile2);
        var lookup = MakeFilesystemLookup();
        var ctx = MakeRuntimeContext();
        // Is the imported template b found?
        var stb = lookup.FindTemplate("group2/b");
        Assert.NotNull(stb);
        Assert.Equal("bar", Render(stb, ctx));
        // Is the include of b() resolved?
        var sta = lookup.FindTemplate("group1/a");
        Assert.NotNull(sta);
        Assert.Equal("foobar", Render(sta, ctx));
    }

    [Fact]
    public void TestGetTemplateNames() {
        const string templates = """
            t() ::= "foo"
            main() ::= "<t()>"
            """;
        var group = ParseGroup(templates);
        // try to get an undefined template.
        var  t2 = group.FindTemplate("t2");
        Assert.Null(t2);
        var names = group.GetTemplateNames().ToList();
        // Should only contain "t" and "main" (not "t2")
        Assert.Contains("main", names);
        Assert.Contains("t", names);
        Assert.Equal(2, names.Count);
    }

    [Fact]
    public void TestUnloadWithImports() {
        WriteFile("t.stg", """
           import "g1.stg"

           main() ::= <<
           v1-<f()>
           >>
           """);
        WriteFile("g1.stg", """
            f() ::= "g1"
            """);
        WriteFile("g2.stg",
            """
            f() ::= "g2"
            f2() ::= "f2"
            """);
        var lookup = MakeFilesystemLookup();
        var group = lookup.FindGroup("t");
        Assert.NotNull(group);
        Assert.True(group.TryGetTemplate("main", out var st));
        var ctx = MakeRuntimeContext();
        Assert.Equal("v1-g1", Render(st, ctx));

        // Change the text of group t, including the imports.
        WriteFile("t.stg", """
            import "g2.stg"

            main() ::= <<
            v2-<f()>;<f2()>
            >>
            """);
        var newLookup = MakeFilesystemLookup();
        group = newLookup.FindGroup("t");
        Assert.NotNull(group);
        Assert.True(group.TryGetTemplate("main", out st));
        Assert.Equal("v2-g2;f2", Render(st, ctx));
    }

    [Fact]
    public void TestLineBreakInGroup() {
        const string templates = """
        t() ::= <<
        Foo <\\>
          	  bar
        >>
        """;
        var group = ParseGroup(templates);
        Assert.True(group.TryGetTemplate("t", out var st));
        // expect no \n in output, because the leading whitespace is ignored
        const string expected = "Foo bar";
        var ctx = MakeRuntimeContext();
        Assert.Equal(expected, Render(st, ctx));
    }

    [Fact]
    public void TestLineBreakInGroup2() {
        // trailing whitespace on the second line is important
        const string templates = """
        t() ::= <<
        Foo <\\>       
          	  bar
        >>
        """;
        var group = ParseGroup(templates);
        Assert.True(group.TryGetTemplate("t", out var st));
        // expect no \n in output, because the leading whitespace is ignored
        const string expected = "Foo bar";
        var ctx = MakeRuntimeContext();
        Assert.Equal(expected, Render(st, ctx));
    }

    [Fact]
    public void TestLineBreakMissingTrailingNewline() {
        WriteFile("t.stg", "a(x) ::= <<<\\\\>\r\n>>"); // that is <<<\\>>> not an escaped >>
        var lookup = MakeFilesystemLookup();
        var group = lookup.FindGroup("t");
        Assert.NotNull(group);
        Assert.True(group.TryGetTemplate("a", out var st));
        var ctx = MakeRuntimeContext();
        Render(st, ctx, expectErrors: true);
        Assert.Equal([@"t.stg 1:0: missing newline after newline escape <\\>"], Errors);
    }

    [Fact]
    public void TestLineBreakWithScarfedTrailingNewline() {
        WriteFile("t.stg", "a(x) ::= <<<\\\\>\r\n>>"); // \r\n removed as trailing whitespace
        var lookup = MakeFilesystemLookup();
        var group = lookup.FindGroup("t");
        Assert.NotNull(group);
        Assert.True(group.TryGetTemplate("a", out var st));
        var ctx = MakeRuntimeContext();
        Render(st, ctx, expectErrors: true);
        Assert.Equal([@"t.stg 1:0: missing newline after newline escape <\\>"], Errors);
    }

    [Fact]
    public void TestEmptyGroup() {
        Assert.Null(TemplateGroup.InvariantGroup.FindGroup("not-there"));
        Assert.Null(TemplateGroup.InvariantGroup.FindDictionary("not-there"));
    }

    [Fact]
    public void TestTryGetTemplateMissing() {
        var group = ParseGroup("a() ::= \"foo\"\n");
        Assert.False(group.TryGetTemplate("missing", out var st));
        Assert.Null(st);
    }

    [Fact]
    public void TestTemplateFromGroupExposesNameDescriptionAndParameters() {
        var group = ParseGroup("a(x,y) ::= \"foo\"\n");
        Assert.True(group.TryGetTemplate("a", out var st));
        Assert.Equal("a", st.Name);
        Assert.Equal("foo", st.Description);
        Assert.Equal(["x", "y"], st.Parameters.Select(p => p.Name));
    }

    [Fact]
    public void TestParameterWithDefaultIsNotRequired() {
        var group = ParseGroup("a(x, y=\"d\", z={<x>}) ::= \"foo\"\n");
        Assert.True(group.TryGetTemplate("a", out var st));
        Assert.Equal([true, false, false], st.Parameters.Select(p => p.IsRequired));
    }

    [Fact]
    public void TestTryGetDictionary() {
        var group = ParseGroup("a() ::= \"foo\"\nd ::= [\"k\":\"v\"]\n");
        Assert.True(group.TryGetDictionary("d", out var dict));
        Assert.Equal("v", dict.GetValueOrDefault("k", "k"));
        Assert.False(group.TryGetDictionary("missing", out var none));
        Assert.Null(none);
    }

    [Fact]
    public void TestStandaloneTemplateWithSyntaxError() {
        // a template file that does not parse is not found, its errors are reported once,
        // and the failure is cached so the file is not parsed and reported again
        WriteFile("x.st", "x( ::= \"x\"");
        var lookup = MakeFilesystemLookup();
        Assert.Null(lookup.FindTemplate("x"));
        Assert.NotEmpty(Errors);
        var errorCount = Errors.Count;
        Assert.Null(lookup.FindTemplate("x"));
        Assert.Equal(errorCount, Errors.Count);
    }

    [Fact]
    public void TestGroupDirectorySkipsBrokenFiles() {
        // files in a group folder that do not parse are reported and skipped; the rest of the group loads
        WriteFile(Path.Combine("d1", "a.st"), "a() ::= \"a\"");
        WriteFile(Path.Combine("d1", "b.st"), "b( ::= \"b\"");
        WriteFile(Path.Combine("d1", "d.std"), "d ::= [\"k\" \"v\"]");
        var lookup = MakeFilesystemLookup();
        var group = lookup.FindGroup("d1");
        Assert.NotNull(group);
        Assert.NotEmpty(Errors);
        Assert.True(group.TryGetTemplate("a", out var st));
        Assert.Equal("a", Render(st, MakeRuntimeContext(), expectErrors: true));
        Assert.False(group.TryGetTemplate("b", out _));
        Assert.False(group.TryGetDictionary("d", out _));
    }

    [Fact]
    public void TestDefaultArgTemplateCallsGroupTemplate() {
        // a template used as a parameter's default value can call templates of its group;
        // the runtime context supplies no templates, so the group is the only place to find b
        const string templates = """
            a(x={<b()>}) ::= "[<x>]"
            b() ::= "group b"
            """;
        var group = ParseGroup(templates);
        Assert.True(group.TryGetTemplate("a", out var st));
        Assert.Equal("[group b]", Render(st, MakeRuntimeContext()));
    }

    [Fact]
    public void TestNullLookupFindsNothing() {
        Assert.Null(ITemplateLookup.NullLookup.FindTemplate("a"));
        Assert.Null(ITemplateLookup.NullLookup.FindGroup("a"));
        Assert.Null(ITemplateLookup.NullLookup.FindDictionary("a"));
    }

    [Fact]
    public void TestFindGroupInGroupWithoutRootLookup() {
        // a group parsed from text is not attached to a lookup, so it finds no other groups
        var group = ParseGroup("a() ::= \"a\"\n");
        Assert.Null(group.FindGroup("b"));
    }

    [Fact]
    public void TestFindGroupThroughGroupFromLookup() {
        // a group from a lookup finds other groups through that lookup
        WriteFile(Path.Combine("d1", "a.st"), "a() ::= \"a\"");
        WriteFile(Path.Combine("d2", "b.st"), "b() ::= \"b\"");
        var lookup = MakeFilesystemLookup();
        var group1 = lookup.FindGroup("d1");
        Assert.NotNull(group1);
        Assert.Same(lookup.FindGroup("d2"), group1.FindGroup("d2"));
    }

}

