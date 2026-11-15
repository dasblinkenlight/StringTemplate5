using StringTemplate5;
using StringTemplate5.Runtime;

namespace Test_StringTemplate5;

// The output option, which writes what an expression produces to an output found by name
public class TestOutputRedirect : AbstractParserTester {

    private readonly InMemoryOutputResolver _resolver = new();

    public TestOutputRedirect(ITestOutputHelper output) : base(output) {
    }

    private string RenderWithOutputs(string templates, string templateName, params (string Attr, object? Val)[] attr) {
        var group = ParseGroup(templates);
        Assert.True(group.TryGetTemplate(templateName, out var st));
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(attr), outputResolver: _resolver);
        return Render(st, ctx);
    }

    [Fact]
    public void TestOutputPerItem() {
        // each type is written to a header and a source of its own, and nothing is written in place
        const string templates = """
            all(types) ::= "<types:{t | <header(t); output={<t>.h}><source(t); output={<t>.cpp}>}>"
            header(t) ::= "class <t>;"
            source(t) ::= "// <t>"
            """;
        var result = RenderWithOutputs(templates, "all", ("types", new[] { "X", "Y" }));
        Assert.Equal("", result);
        var outputs = _resolver.Outputs;
        Assert.Equal(4, outputs.Count);
        Assert.Equal("class X;", outputs["X.h"]);
        Assert.Equal("// X", outputs["X.cpp"]);
        Assert.Equal("class Y;", outputs["Y.h"]);
        Assert.Equal("// Y", outputs["Y.cpp"]);
    }

    [Fact]
    public void TestOutputWrittenTwiceIsAddedTo() {
        const string templates = """t(a, b) ::= <<[<a; output="log"><b; output="log">]>>""";
        var result = RenderWithOutputs(templates, "t", ("a", "1"), ("b", "2"));
        Assert.Equal("[]", result);
        Assert.Equal("12", _resolver.Outputs["log"]);
    }

    [Fact]
    public void TestOutputIsStartedAnewByNextRendering() {
        const string templates = """t(a) ::= <<[<a; output="log">]>>""";
        RenderWithOutputs(templates, "t", ("a", "1"));
        RenderWithOutputs(templates, "t", ("a", "2"));
        Assert.Equal("2", _resolver.Outputs["log"]);
    }

    [Fact]
    public void TestOutputHasIndentationOfItsOwn() {
        // the lines of the output are not indented as the place they are written from, which keeps its indentation
        const string templates = """
            t() ::= <<
              [<inner(); output="o">]
              end
            >>
            inner() ::= <<
            a
            b
            >>
            """;
        var result = RenderWithOutputs(templates, "t");
        Assert.Equal("  []" + Environment.NewLine + "  end", result);
        Assert.Equal("a" + Environment.NewLine + "b", _resolver.Outputs["o"]);
    }

    [Fact]
    public void TestOutputInsideOutput() {
        const string templates = """
            t(x) ::= <<(<outer(x); output="out">)>>
            outer(x) ::= <<[<x; output="in">]>>
            """;
        var result = RenderWithOutputs(templates, "t", ("x", "v"));
        Assert.Equal("()", result);
        Assert.Equal("[]", _resolver.Outputs["out"]);
        Assert.Equal("v", _resolver.Outputs["in"]);
    }

    [Fact]
    public void TestOutputWithoutResolver() {
        var group = ParseGroup("""t(a) ::= <<[<a; output="log">]>>""");
        Assert.True(group.TryGetTemplate("t", out var st));
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("a", "1")));
        Assert.Equal("[]", Render(st, ctx, expectErrors: true));
        Assert.Equal(["no output resolver is configured to write log"], Errors);
    }

    private sealed class FailingOutputResolver : ITemplateOutputResolver {
        public TextWriter Open(string name, bool append) => throw new IOException("cannot open");
    }

    [Fact]
    public void TestOutputThatCannotBeOpened() {
        var group = ParseGroup("""t(a) ::= <<[<a; output="log">]>>""");
        Assert.True(group.TryGetTemplate("t", out var st));
        var ctx = MakeRuntimeContext(
            runtimeVars: MakeRuntimeVariables(("a", "1")), outputResolver: new FailingOutputResolver());
        Assert.Equal("[]", Render(st, ctx, expectErrors: true));
        Assert.Single(Errors);
    }

    private string OutputFolder => Path.Combine(Root.FullName, "out");

    private string RenderToFiles(string templates, string templateName, params (string Attr, object? Val)[] attr) {
        var group = ParseGroup(templates);
        Assert.True(group.TryGetTemplate(templateName, out var st));
        var ctx = MakeRuntimeContext(
            runtimeVars: MakeRuntimeVariables(attr), outputResolver: new FileOutputResolver(OutputFolder));
        return Render(st, ctx, expectErrors: true);
    }

    [Fact]
    public void TestOutputToFiles() {
        // the folder for outputs and the subfolder that the names lead into are created
        const string templates = """
            all(types) ::= "<types:{t | <header(t); output={include/<t>.h}><source(t); output={<t>.cpp}>}>"
            header(t) ::= "class <t>;"
            source(t) ::= "// <t>"
            """;
        Assert.Equal("", RenderToFiles(templates, "all", ("types", new[] { "X", "Y" })));
        Assert.Empty(Errors);
        Assert.Equal("class X;", File.ReadAllText(Path.Combine(OutputFolder, "include", "X.h")));
        Assert.Equal("class Y;", File.ReadAllText(Path.Combine(OutputFolder, "include", "Y.h")));
        Assert.Equal("// X", File.ReadAllText(Path.Combine(OutputFolder, "X.cpp")));
        Assert.Equal("// Y", File.ReadAllText(Path.Combine(OutputFolder, "Y.cpp")));
    }

    [Fact]
    public void TestOutputToFileIsAddedToAndStartedAnew() {
        const string templates = """t(a, b) ::= <<[<a; output="log"><b; output="log">]>>""";
        RenderToFiles(templates, "t", ("a", "1"), ("b", "2"));
        Assert.Equal("12", File.ReadAllText(Path.Combine(OutputFolder, "log")));
        // the next rendering replaces what the file holds
        RenderToFiles(templates, "t", ("a", "3"), ("b", "4"));
        Assert.Equal("34", File.ReadAllText(Path.Combine(OutputFolder, "log")));
        Assert.Empty(Errors);
    }

    [Theory]
    [InlineData("../escaped")]
    [InlineData(".")]
    public void TestOutputOutsideFolderIsRefused(string name) {
        const string templates = """t(n) ::= <<[<"x"; output=n>]>>""";
        Assert.Equal("[]", RenderToFiles(templates, "t", ("n", name)));
        Assert.Single(Errors);
        Assert.False(File.Exists(Path.Combine(Root.FullName, "escaped")));
    }

    [Fact]
    public void TestFileBeingWrittenCannotBeOpenedAgain() {
        var resolver = new FileOutputResolver(OutputFolder);
        using var writer = resolver.Open("f", append: false);
        Assert.Throws<IOException>(() => resolver.Open("f", append: true));
    }

}
