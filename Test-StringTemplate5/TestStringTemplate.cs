using StringTemplate5;

namespace Test_StringTemplate5;

// The public path: what users reach through the StringTemplate class
public class TestStringTemplate : AbstractParserTester {

    public TestStringTemplate(ITestOutputHelper output) : base(output) {
    }

    [Fact]
    public void TestLibraryFindsTemplatesOfItsFolders() {
        WriteFile(Path.Combine("a", "x.st"), "x() ::= \"x\"");
        WriteFile(Path.Combine("b", "y.st"), "y() ::= \"y\"");
        var library = StringTemplate.CreateLibraryBuilder()
            .AddFileSystem(Path.Combine(Root.FullName, "a"))
            .AddFileSystem(Path.Combine(Root.FullName, "b"), mountAs: "b")
            .Build();
        Assert.NotNull(library.FindTemplate("x"));
        Assert.NotNull(library.FindTemplate("b/y"));
        Assert.Null(library.FindTemplate("y"));
    }

    [Fact]
    public void TestLibraryIsFrozen() {
        WriteFile("x.st", "x() ::= \"x\"");
        var library = StringTemplate.CreateLibraryBuilder().AddFileSystem(Root.FullName).Build();
        WriteFile("late.st", "late() ::= \"late\"");
        Assert.NotNull(library.FindTemplate("x"));
        Assert.Null(library.FindTemplate("late"));
    }

    [Fact]
    public void TestBuildWithoutListenerThrowsOnErrors() {
        WriteFile("x.st", "x() ::= \"<missing()>\"");
        var builder = StringTemplate.CreateLibraryBuilder().AddFileSystem(Root.FullName);
        var e = Assert.Throws<TemplateException>(() => builder.Build());
        Assert.Equal("building the template library resulted in 1 error", e.Message);
        Assert.EndsWith("no such template: missing", Assert.Single(e.Messages).Message);
    }

    [Fact]
    public void TestBuildWithListenerReportsErrors() {
        WriteFile("x.st", "x() ::= \"<missing()>\"");
        var listener = new CollectingErrorListener();
        var library = StringTemplate.CreateLibraryBuilder().AddFileSystem(Root.FullName).Build(listener);
        Assert.EndsWith("no such template: missing", Assert.Single(listener.Errors).Message);
        Assert.NotNull(library.FindTemplate("x"));
    }

    [Fact]
    public void TestBuildWithoutListenerDoesNotThrowOnWarnings() {
        // h is not public and nothing uses it, which is only a warning
        WriteFile("a.st", "public a() ::= \"a\"");
        WriteFile("h.st", "h() ::= \"h\"");
        var library = StringTemplate.CreateLibraryBuilder().AddFileSystem(Root.FullName).Build();
        Assert.NotNull(library.FindTemplate("a"));
    }

    [Fact]
    public void TestRuntimeVariables() {
        var variables = StringTemplate.RuntimeVariables().Add("x", 1).Add("x", 2);
        Assert.True(variables.TryGetValue("x", out var value));
        Assert.Equal(new object[] { 1, 2 }, Assert.IsAssignableFrom<IEnumerable<object>>(value));
    }

}
