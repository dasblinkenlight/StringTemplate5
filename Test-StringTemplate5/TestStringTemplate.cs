using System.Globalization;
using StringTemplate5;
// ReSharper disable NotAccessedPositionalProperty.Local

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
    public void TestLibraryThatIsNotFrozenReadsTemplatesAsTheyAreAskedFor() {
        var listener = new CollectingErrorListener();
        var library = StringTemplate.CreateLibraryBuilder().AddFileSystem(Root.FullName).Build(listener, freeze: false);
        WriteFile("late.st", "late() ::= \"late\"");
        // finding a template reads the group of its folder too, which compiles all the files in it
        Assert.NotNull(library.FindTemplate("late"));
        Assert.False(listener.HasErrors);
        // what compiling finds goes to the listener of the build
        WriteFile("broken.st", "broken( ::= \"broken\"");
        Assert.Null(library.FindTemplate("broken"));
        Assert.True(listener.HasErrors);
    }

    [Fact]
    public void TestLibraryThatIsNotFrozenWithoutListener() {
        WriteFile("broken.st", "broken( ::= \"broken\"");
        // nothing is read while building, and what compiling finds later is reported to no one
        var library = StringTemplate.CreateLibraryBuilder().AddFileSystem(Root.FullName).Build(freeze: false);
        Assert.Null(library.FindTemplate("broken"));
    }

    [Fact]
    public void TestLibraryOfStrings() {
        var library = StringTemplate.CreateLibraryBuilder()
            .AddStrings(new Dictionary<string,string> {
                ["hello.st"] = "hello(name) ::= \"Hello, <mail/welcome(name)>!\"",
                ["mail/welcome.st"] = "welcome(name) ::= \"<name>, <g/x()>\"",
                ["mail/g.stg"] = "x() ::= \"x\"",
                ["mail/deep/d.std"] = "d ::= [\"k\":\"v\"]"
            })
            .Build();
        var hello = library.GetRequiredTemplate("hello");
        Assert.Equal("Hello, Ter, x!", Renderer.Render(hello, StringTemplate.RuntimeVariables().Add("name", "Ter")));
        Assert.NotNull(library.FindGroup("mail/deep"));
        Assert.NotNull(library.FindDictionary("mail/deep/d"));
        Assert.Null(library.FindGroup("missing"));
    }

    [Fact]
    public void TestLibraryOfStringsIsCopied() {
        var items = new Dictionary<string,string> { ["a.st"] = "a() ::= \"a\"" };
        var builder = StringTemplate.CreateLibraryBuilder().AddStrings(items);
        items["late.st"] = "late() ::= \"late\"";
        var library = builder.Build();
        Assert.NotNull(library.FindTemplate("a"));
        Assert.Null(library.FindTemplate("late"));
    }

    [Fact]
    public void TestLibraryOfStringsThatIsNotFrozen() {
        // a folder that holds no item is not there; a frozen library would not look for it in the source
        var library = StringTemplate.CreateLibraryBuilder()
            .AddStrings(new Dictionary<string,string> { ["d1/a.st"] = "a() ::= \"a\"" })
            .Build(freeze: false);
        Assert.NotNull(library.FindGroup("d1"));
        Assert.Null(library.FindGroup("missing"));
    }

    [Fact]
    public void TestLibraryOfNoStrings() {
        var library = StringTemplate.CreateLibraryBuilder().AddStrings(new Dictionary<string,string>()).Build();
        Assert.Null(library.FindTemplate("a"));
    }

    [Fact]
    public void TestLibraryOfEmbeddedResources() {
        // some of the resources are broken on purpose
        var library = StringTemplate.CreateLibraryBuilder()
            .AddEmbeddedResources<TestStringTemplate>($"{GetType().Namespace}.TestResources", mountAs: "res")
            .Build(new CollectingErrorListener());
        var template = library.GetRequiredTemplate("res/dir1/r");
        Assert.Equal("RRR", Renderer.Render(template, StringTemplate.RuntimeVariables()));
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

    private ITemplateLookup BuildLibrary() => StringTemplate.CreateLibraryBuilder().AddFileSystem(Root.FullName).Build();

    private static readonly ITemplateRenderer Renderer = StringTemplate.CreateRendererBuilder().Build();

    [Fact]
    public void TestRenderToString() {
        WriteFile("hello.st", "hello(name) ::= \"Hello, <name>!\"");
        var template = BuildLibrary().FindTemplate("hello");
        Assert.NotNull(template);
        Assert.Equal("Hello, Ter!", Renderer.Render(template, StringTemplate.RuntimeVariables().Add("name", "Ter")));
    }

    [Fact]
    public void TestRenderToWriter() {
        WriteFile("hello.st", "hello(name) ::= \"Hello, <name>!\"");
        var template = BuildLibrary().FindTemplate("hello");
        Assert.NotNull(template);
        var output = new StringWriter();
        Renderer.Render(template, StringTemplate.RuntimeVariables().Add("name", "Ter"), output, new CollectingErrorListener());
        Assert.Equal("Hello, Ter!", output.ToString());
    }

    [Fact]
    public void TestRenderCallsByFullNameThroughTheTemplatesLibrary() {
        WriteFile(Path.Combine("a", "x.st"), "x() ::= \"[<lib/y()>]\"");
        WriteFile(Path.Combine("b", "y.st"), "y() ::= \"y\"");
        var library = StringTemplate.CreateLibraryBuilder()
            .AddFileSystem(Path.Combine(Root.FullName, "a"))
            .AddFileSystem(Path.Combine(Root.FullName, "b"), mountAs: "lib")
            .Build();
        var template = library.FindTemplate("x");
        Assert.NotNull(template);
        Assert.Equal("[y]", Renderer.Render(template, StringTemplate.RuntimeVariables()));
    }

    [Fact]
    public void TestRenderWithoutListenerThrowsOnErrors() {
        WriteFile("a.st", "a() ::= \"[<notThere>]\"");
        var template = BuildLibrary().FindTemplate("a");
        Assert.NotNull(template);
        var e = Assert.Throws<TemplateException>(() => Renderer.Render(template, StringTemplate.RuntimeVariables()));
        Assert.Equal("rendering resulted in 1 error", e.Message);
        Assert.Equal("attribute notThere isn't defined", Assert.Single(e.Messages).Message);
    }

    [Fact]
    public void TestRenderWithListenerReportsErrors() {
        WriteFile("a.st", "a() ::= \"[<notThere>]\"");
        var template = BuildLibrary().FindTemplate("a");
        Assert.NotNull(template);
        var listener = new CollectingErrorListener();
        Assert.Equal("[]", Renderer.Render(template, StringTemplate.RuntimeVariables(), listener));
        Assert.Equal("attribute notThere isn't defined", Assert.Single(listener.Errors).Message);
    }

    private sealed record Marker;

    // Records what the output of a render holds at the moment a marker is written
    private sealed class OutputProbe(StringWriter output) {
        public string? Seen { get; private set; }
        public string Render(object value, string? format, CultureInfo culture) {
            Seen = output.ToString();
            return "-";
        }
    }

    [Fact]
    public void TestRenderWritesAsTemplatesRun() {
        WriteFile("t.st", "t(m) ::= \"before<m>after\"");
        var template = BuildLibrary().FindTemplate("t");
        Assert.NotNull(template);
        var output = new StringWriter();
        var probe = new OutputProbe(output);
        var renderer = StringTemplate.CreateRendererBuilder().AddAttributeRenderer<Marker>(probe.Render).Build();
        var data = StringTemplate.RuntimeVariables().Add("m", new Marker());
        renderer.Render(template, data, output, new CollectingErrorListener());
        // what comes before the marker has been written by then
        Assert.Equal("before", probe.Seen);
        Assert.Equal("before-after", output.ToString());
    }

    [Fact]
    public void TestRenderWritesNestedTemplatesAsTheyRun() {
        WriteFile("t.st", "t(m) ::= \"before<inner(m)>after\"");
        WriteFile("inner.st", "inner(m) ::= \"[<m>]\"");
        var template = BuildLibrary().FindTemplate("t");
        Assert.NotNull(template);
        var output = new StringWriter();
        var probe = new OutputProbe(output);
        var renderer = StringTemplate.CreateRendererBuilder().AddAttributeRenderer<Marker>(probe.Render).Build();
        var data = StringTemplate.RuntimeVariables().Add("m", new Marker());
        renderer.Render(template, data, output, new CollectingErrorListener());
        // the text of the called template reaches the output as the template runs, too
        Assert.Equal("before[", probe.Seen);
        Assert.Equal("before[-]after", output.ToString());
    }

    [Fact]
    public void TestStringRendererDoesNotRenderOutputOfCalledTemplate() {
        WriteFile("t.st", "t(s) ::= \"<inner(s)>\"");
        WriteFile("inner.st", "inner(s) ::= \"<s>\"");
        var template = BuildLibrary().FindTemplate("t");
        Assert.NotNull(template);
        var renderer = StringTemplate.CreateRendererBuilder().AddAttributeRenderer<string>(Bracket).Build();
        var data = StringTemplate.RuntimeVariables().Add("s", "a");
        // a renderer renders values; what a called template writes is not a value, so it is not rendered again
        Assert.Equal("[a]", renderer.Render(template, data));
    }

    private static string Bracket(object value, string? format, CultureInfo culture) => $"[{value}]";

    [Fact]
    public void TestRenderWritesMappedTemplatesAsTheyRun() {
        WriteFile("t.st", "t(ms) ::= \"before<ms:inner()>after\"");
        WriteFile("inner.st", "inner(m) ::= \"[<m>]\"");
        var template = BuildLibrary().FindTemplate("t");
        Assert.NotNull(template);
        var output = new StringWriter();
        var probe = new OutputProbe(output);
        var renderer = StringTemplate.CreateRendererBuilder().AddAttributeRenderer<Marker>(probe.Render).Build();
        var data = StringTemplate.RuntimeVariables().Add("ms", new[] { new Marker() });
        renderer.Render(template, data, output, new CollectingErrorListener());
        // the text of a mapped template reaches the output as the template runs, too
        Assert.Equal("before[", probe.Seen);
        Assert.Equal("before[-]after", output.ToString());
    }

    [Theory]
    [InlineData("t(m) ::= <<(<inner(m); anchor>)>>", false)]
    [InlineData("t(m) ::= <<(<m:inner(); anchor>)>>", true)]
    [InlineData("t(m) ::= <<(<inner(m); wrap>)>>", false)]
    [InlineData("t(m) ::= <<(<m:inner(); wrap>)>>", true)]
    public void TestRenderWritesTemplatesWithOptionsAsTheyRun(string t, bool mapped) {
        WriteFile("t.st", t);
        WriteFile("inner.st", "inner(m) ::= \"[<m>]\"");
        var template = BuildLibrary().FindTemplate("t");
        Assert.NotNull(template);
        var output = new StringWriter();
        var probe = new OutputProbe(output);
        var renderer = StringTemplate.CreateRendererBuilder().AddAttributeRenderer<Marker>(probe.Render).Build();
        object m = mapped ? new[] { new Marker() } : new Marker();
        var data = StringTemplate.RuntimeVariables().Add("m", m);
        renderer.Render(template, data, output, new CollectingErrorListener());
        // a call or map with anchor or wrap reaches the output as it runs, too
        Assert.Equal("([", probe.Seen);
        Assert.Equal("([-])", output.ToString());
    }

    [Theory]
    [InlineData("t(m) ::= <<(<inner(m); output=\"o\">)>>", false)]
    [InlineData("t(m) ::= <<(<m:inner(); output=\"o\">)>>", true)]
    public void TestRenderWritesTemplatesToNamedOutputAsTheyRun(string t, bool mapped) {
        WriteFile("t.st", t);
        WriteFile("inner.st", "inner(m) ::= \"[<m>]\"");
        var template = BuildLibrary().FindTemplate("t");
        Assert.NotNull(template);
        var named = new StringWriter();
        var probe = new OutputProbe(named);
        var renderer = StringTemplate.CreateRendererBuilder().AddAttributeRenderer<Marker>(probe.Render).Build();
        object m = mapped ? new[] { new Marker() } : new Marker();
        var data = StringTemplate.RuntimeVariables().Add("m", m);
        var output = new StringWriter();
        renderer.Render(template, data, output, new CollectingErrorListener(), (_, _) => named);
        // a call or map written to a named output reaches that output as it runs
        Assert.Equal("[", probe.Seen);
        Assert.Equal("[-]", named.ToString());
        Assert.Equal("()", output.ToString());
    }

    [Fact]
    public void TestTemplateForOutputWithoutResolverDoesNotRun() {
        WriteFile("t.st", "t() ::= <<(<inner(); output=\"o\">)>>");
        WriteFile("inner.st", "inner() ::= \"[<notThere>]\"");
        var template = BuildLibrary().FindTemplate("t");
        Assert.NotNull(template);
        var listener = new CollectingErrorListener();
        Assert.Equal("()", Renderer.Render(template, StringTemplate.RuntimeVariables(), listener));
        // the output has nowhere to go, so the template is not run, and reports nothing of its own
        Assert.Equal("no output resolver is configured to write o", Assert.Single(listener.Errors).Message);
    }

    [Fact]
    public void TestStringRendererDoesNotRenderOutputOfMappedTemplate() {
        WriteFile("t.st", "t(ss) ::= <<(<ss:inner(); separator=\",\">)>>");
        WriteFile("inner.st", "inner(s) ::= \"<s>\"");
        var template = BuildLibrary().FindTemplate("t");
        Assert.NotNull(template);
        var renderer = StringTemplate.CreateRendererBuilder().AddAttributeRenderer<string>(Bracket).Build();
        var data = StringTemplate.RuntimeVariables().Add("ss", new[] { "a", "b" });
        Assert.Equal("([a],[b])", renderer.Render(template, data));
    }

    [Fact]
    public void TestRenderWithOutputResolver() {
        WriteFile("a.st", "a(x) ::= <<[<x; output=\"o\">]>>");
        var template = BuildLibrary().FindTemplate("a");
        Assert.NotNull(template);
        var outputs = new Dictionary<string,string>();
        var data = StringTemplate.RuntimeVariables().Add("x", "text");
        Assert.Equal("[]", Renderer.Render(template, data, outputResolver: StringTemplate.InMemoryOutputResolver(outputs)));
        Assert.Equal("text", outputs["o"]);
    }

    [Fact]
    public void TestRenderWithFileOutputResolver() {
        WriteFile("a.st", "a(x) ::= <<[<x; output=\"o.txt\">]>>");
        var template = BuildLibrary().FindTemplate("a");
        Assert.NotNull(template);
        var folder = Directory.CreateDirectory(Path.Combine(Root.FullName, "out")).FullName;
        var data = StringTemplate.RuntimeVariables().Add("x", "text");
        Assert.Equal("[]", Renderer.Render(template, data, outputResolver: StringTemplate.FileOutputResolver(folder)));
        Assert.Equal("text", File.ReadAllText(Path.Combine(folder, "o.txt")));
    }

    [Fact]
    public void TestGetRequiredTemplate() {
        WriteFile("a.st", "public a() ::= \"<h()>\"");
        WriteFile("h.st", "h() ::= \"h\"");
        var library = BuildLibrary();
        Assert.Equal("a", library.GetRequiredTemplate("a").Name);
        var missing = Assert.Throws<TemplateException>(() => library.GetRequiredTemplate("missing"));
        Assert.Equal("no such template: missing", missing.Message);
        Assert.Single(missing.Messages);
        // the frozen library has h, but code outside the templates cannot use it
        var notPublic = Assert.Throws<TemplateException>(() => library.GetRequiredTemplate("h"));
        Assert.Equal("no such template: h", notPublic.Message);
    }

    private sealed class ForeignLookup : ITemplateLookup {
        public ITemplate? FindTemplate(string name) => null;
        public ITemplateGroup? FindGroup(string name) => null;
        public ITemplateDictionary? FindDictionary(string name) => null;
    }

    [Fact]
    public void TestGetRequiredTemplateFromLookupOfUser() {
        var e = Assert.Throws<TemplateException>(() => new ForeignLookup().GetRequiredTemplate("a"));
        Assert.Equal("no such template: a", e.Message);
    }

    private sealed class ForeignTemplate : ITemplate {
        public string Name => "foreign";
        public string Description => "";
        public IReadOnlyList<IFormalParameter> Parameters => [];
    }

    [Fact]
    public void TestRenderRefusesTemplateThatNoLibraryCreated() {
        Assert.Throws<ArgumentException>(() =>
            Renderer.Render(new ForeignTemplate(), StringTemplate.RuntimeVariables(), TextWriter.Null, new CollectingErrorListener()));
    }

    private sealed record Point(int X, int Y);

    private static readonly ModelAdaptorDelegate PointAdaptor = (obj, _, propertyName) =>
        propertyName == "sum" ? ((Point)obj).X + ((Point)obj).Y : throw new TemplateNoSuchPropertyException(propertyName);

    [Fact]
    public void TestRendererWithModelAdaptor() {
        var library = StringTemplate.CreateLibraryBuilder()
            .AddStrings(new Dictionary<string,string> { ["t.st"] = "t(p) ::= \"<p.sum>\"" })
            .Build();
        var renderer = StringTemplate.CreateRendererBuilder().AddModelAdaptor<Point>(PointAdaptor).Build();
        var data = StringTemplate.RuntimeVariables().Add("p", new Point(1, 2));
        Assert.Equal("3", renderer.Render(library.GetRequiredTemplate("t"), data));
    }

    [Fact]
    public void TestRendererWithAttributeRenderer() {
        var library = StringTemplate.CreateLibraryBuilder()
            .AddStrings(new Dictionary<string,string> { ["t.st"] = "t(n) ::= <<[<n; format=\"x\">]>>" })
            .Build();
        var builder = StringTemplate.CreateRendererBuilder();
        var plain = builder.Build();
        var renderer = builder.AddAttributeRenderer<int>((obj, format, _) => $"{obj}:{format}").Build();
        var data = StringTemplate.RuntimeVariables().Add("n", 7);
        Assert.Equal("[7:x]", renderer.Render(library.GetRequiredTemplate("t"), data));
        // what is added after a renderer is built changes nothing for it
        Assert.Equal("[7]", plain.Render(library.GetRequiredTemplate("t"), data));
    }

    [Theory]
    [InlineData(typeof(ArgumentException))]
    [InlineData(typeof(InvalidOperationException))]
    public void TestExceptionInExtensionPointIsReportedAsError(Type exceptionType) {
        var library = StringTemplate.CreateLibraryBuilder()
            .AddStrings(new Dictionary<string,string> { ["t.st"] = "t(n) ::= <<[<n>]>>" })
            .Build();
        var thrown = (Exception)Activator.CreateInstance(exceptionType, "renderer failed")!;
        var renderer = StringTemplate.CreateRendererBuilder()
            .AddAttributeRenderer<int>((_, _, _) => throw thrown)
            .Build();
        var data = StringTemplate.RuntimeVariables().Add("n", 7);
        // an exception in user code is an error of the render, whatever its type
        var e = Assert.Throws<TemplateException>(() => renderer.Render(library.GetRequiredTemplate("t"), data));
        var message = Assert.Single(e.Messages);
        Assert.Equal(TemplateErrorType.ErrorRunningTemplate, message.ErrorType);
        Assert.Same(thrown, message.Cause);
    }

    [Fact]
    public void TestRendererOptions() {
        var library = StringTemplate.CreateLibraryBuilder()
            .AddStrings(new Dictionary<string,string> {
                ["t.st"] = "t(xs, n) ::= <<\n<xs; wrap, separator=\",\">\n<n; format=\"f\">\n>>"
            })
            .Build();
        var builder = StringTemplate.CreateRendererBuilder()
            .AddAttributeRenderer<int>((obj, _, culture) => $"{obj}@{culture.Name}")
            .Configure(options => options.NewLine = "|")
            .Configure(options => {
                options.LineWidth = 5;
                options.Culture = CultureInfo.GetCultureInfo("fr-FR");
            });
        var renderer = builder.Build();
        // configuring the builder afterward changes nothing for the renderer
        builder.Configure(options => options.NewLine = "\n");
        var data = StringTemplate.RuntimeVariables().Add("xs", new[] { "aa", "bb", "cc" }).Add("n", 1);
        Assert.Equal("aa,bb,|cc|1@fr-FR", renderer.Render(library.GetRequiredTemplate("t"), data));
    }

    private sealed record Node(string Value, Node? Next);

    private static Node MakeList(int count) {
        Node? head = null;
        for (var i = count; i >= 1; i--) {
            head = new Node($"{i}", head);
        }
        return head!;
    }

    [Fact]
    public void TestMaxTemplateDepthLimitsRecursionOverData() {
        var library = StringTemplate.CreateLibraryBuilder()
            .AddStrings(new Dictionary<string,string> {
                ["item.st"] = "item(n) ::= \"<n.Value><if(n.Next)>,<item(n.Next)><endif>\""
            })
            .Build();
        var renderer = StringTemplate.CreateRendererBuilder()
            .Configure(options => options.MaxTemplateDepth = 3)
            .Build();
        // the template nests once per item, so the length of the list decides whether it fits
        var fits = StringTemplate.RuntimeVariables().Add("n", MakeList(3));
        Assert.Equal("1,2,3", renderer.Render(library.GetRequiredTemplate("item"), fits));
        var tooLong = StringTemplate.RuntimeVariables().Add("n", MakeList(4));
        var e = Assert.Throws<TemplateException>(() => renderer.Render(library.GetRequiredTemplate("item"), tooLong));
        Assert.Equal(TemplateErrorType.TemplateStackOverflow, Assert.Single(e.Messages).ErrorType);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(TemplateRendererOptions.MaxTemplateDepthLimit + 1)]
    public void TestMaxTemplateDepthOutOfRange(int depth) {
        var options = new TemplateRendererOptions();
        Assert.Throws<ArgumentOutOfRangeException>(() => options.MaxTemplateDepth = depth);
        Assert.Equal(TemplateRendererOptions.DefaultMaxTemplateDepth, options.MaxTemplateDepth);
    }

    [Fact]
    public void TestBuiltInRenderers() {
        var library = StringTemplate.CreateLibraryBuilder()
            .AddStrings(new Dictionary<string,string> {
                ["t.st"] = "t(d, n, s) ::= <<[<d; format=\"yyyy-MM-dd\"> <n; format=\"{0:F2}\"> <s; format=\"upper\">]>>"
            })
            .Build();
        var data = StringTemplate.RuntimeVariables()
            .Add("d", new DateTime(2026, 11, 20)).Add("n", 1.5).Add("s", "abc");
        var template = library.GetRequiredTemplate("t");
        var renderer = StringTemplate.CreateRendererBuilder()
            .AddDateRenderer()
            .AddNumberRenderer()
            .AddStringRenderer()
            .Configure(options => options.Culture = CultureInfo.InvariantCulture)
            .Build();
        Assert.Equal("[2026-11-20 1.50 ABC]", renderer.Render(template, data));
        // none of them applies unless it is added
        var plain = StringTemplate.CreateRendererBuilder()
            .Configure(options => options.Culture = CultureInfo.InvariantCulture)
            .Build();
        Assert.Equal($"[{new DateTime(2026, 11, 20)} 1.5 abc]", plain.Render(template, data));
    }

    [Fact]
    public void TestRuntimeVariables() {
        // several values go in a collection, which is passed as it is; a name added again is an error
        int[] values = [1, 2];
        var variables = StringTemplate.RuntimeVariables().Add("x", values);
        Assert.True(variables.TryGetValue("x", out var value));
        Assert.Same(values, value);
        Assert.Throws<ArgumentException>(() => variables.Add("x", 3));
    }

}
