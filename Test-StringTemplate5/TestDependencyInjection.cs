using System.Globalization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using StringTemplate5;
using StringTemplate5.Compiler;
using StringTemplate5.Extensions.DependencyInjection;

namespace Test_StringTemplate5;

// The registrations of StringTemplate5.Extensions.DependencyInjection
public class TestDependencyInjection {

    // Keeps what is logged, as the level and the message
    private sealed class ListLoggerProvider : ILoggerProvider {
        public List<(LogLevel Level, string Message)> Entries { get; } = [];
        public ILogger CreateLogger(string categoryName) => new ListLogger(Entries);
        public void Dispose() {
        }
    }

    private sealed class ListLogger(List<(LogLevel Level, string Message)> entries) : ILogger {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;
        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState,Exception?,string> formatter
        ) => entries.Add((logLevel, formatter(state, exception)));
    }

    private readonly ListLoggerProvider _log = new();

    private ServiceCollection MakeServices() {
        var services = new ServiceCollection();
        services.AddLogging(logging => logging.AddProvider(_log));
        return services;
    }

    private static Dictionary<string,string> Templates(params (string Path, string Text)[] items) =>
        items.ToDictionary(item => item.Path, item => item.Text);

    [Fact]
    public void TestLibraryAndRenderer() {
        var services = MakeServices()
            .AddTemplateLibrary(library => library.AddStrings(Templates(("hello.st", "hello(name) ::= \"Hello, <name>!\""))))
            .AddTemplateRenderer();
        using var provider = services.BuildServiceProvider();
        var library = provider.GetRequiredService<ITemplateLookup>();
        var renderer = provider.GetRequiredService<ITemplateRenderer>();
        Assert.Same(library, provider.GetRequiredService<ITemplateLookup>());
        Assert.Same(renderer, provider.GetRequiredService<ITemplateRenderer>());
        var data = StringTemplate.RuntimeVariables().Add("name", "Ter");
        Assert.Equal("Hello, Ter!", renderer.Render(library.GetRequiredTemplate("hello"), data));
    }

    [Fact]
    public void TestStringTemplate() {
        var services = MakeServices().AddStringTemplate(
            library => library.AddStrings(Templates(("t.st", "t(n) ::= <<[<n; format=\"{0:F1}\">]>>"))),
            renderer => renderer.AddNumberRenderer().Configure(options => options.Culture = CultureInfo.InvariantCulture));
        using var provider = services.BuildServiceProvider();
        var template = provider.GetRequiredService<ITemplateLookup>().GetRequiredTemplate("t");
        var renderer = provider.GetRequiredService<ITemplateRenderer>();
        Assert.Equal("[1.5]", renderer.Render(template, StringTemplate.RuntimeVariables().Add("n", 1.5)));
    }

    [Fact]
    public void TestLibraryWithErrorsIsLoggedAndThrows() {
        var services = MakeServices()
            .AddTemplateLibrary(library => library.AddStrings(Templates(("a.st", "a() ::= \"<missing()>\""))));
        using var provider = services.BuildServiceProvider();
        var e = Assert.Throws<TemplateException>(() => provider.GetRequiredService<ITemplateLookup>());
        Assert.Equal("building the template library resulted in 1 error", e.Message);
        var (level, message) = Assert.Single(_log.Entries);
        Assert.Equal(LogLevel.Error, level);
        Assert.EndsWith("no such template: missing", message);
    }

    [Fact]
    public void TestLibraryWithWarningsIsLogged() {
        // h is not public and nothing uses it
        var services = MakeServices().AddTemplateLibrary(library => library.AddStrings(Templates(
            ("a.st", "public a() ::= \"a\""),
            ("h.st", "h() ::= \"h\""))));
        using var provider = services.BuildServiceProvider();
        Assert.NotNull(provider.GetRequiredService<ITemplateLookup>().FindTemplate("a"));
        Assert.Equal([(LogLevel.Warning, "template h is not public and is never used")], _log.Entries);
    }

    [Fact]
    public void TestLibraryThatIsNotFrozenLogsLater() {
        var services = MakeServices().AddTemplateLibrary(
            library => library.AddStrings(Templates(("broken.st", "broken( ::= \"broken\""))),
            freeze: false);
        using var provider = services.BuildServiceProvider();
        var library = provider.GetRequiredService<ITemplateLookup>();
        Assert.Empty(_log.Entries);
        Assert.Null(library.FindTemplate("broken"));
        Assert.NotEmpty(_log.Entries);
    }

    [Fact]
    public void TestLibraryWithoutLogging() {
        var services = new ServiceCollection()
            .AddTemplateLibrary(library => library.AddStrings(Templates(("a.st", "a() ::= \"<missing()>\""))));
        using var provider = services.BuildServiceProvider();
        Assert.Throws<TemplateException>(() => provider.GetRequiredService<ITemplateLookup>());
    }

    [Fact]
    public void TestErrorListenerRegisteredFirstIsKept() {
        var listener = new CollectingErrorListener();
        var services = MakeServices();
        services.AddSingleton<ITemplateErrorListener>(listener);
        services.AddTemplateLibrary(library => library.AddStrings(Templates(("a.st", "a() ::= \"<missing()>\""))));
        using var provider = services.BuildServiceProvider();
        Assert.Throws<TemplateException>(() => provider.GetRequiredService<ITemplateLookup>());
        Assert.Single(listener.Errors);
        Assert.Empty(_log.Entries);
    }

    [Fact]
    public void TestRendererOptionsAndListener() {
        // the options come from the configuration of TemplateRendererOptions, and the callback changes them
        var services = MakeServices()
            .AddTemplateLibrary(library => library.AddStrings(Templates(("t.st", "t(x) ::= <<[<x>]\n[<notThere>]>>"))))
            .AddTemplateRenderer(renderer => renderer.Configure(options => options.NewLine = "/"));
        services.Configure<TemplateRendererOptions>(options => {
            options.NewLine = "|";
            options.LineWidth = 80;
        });
        using var provider = services.BuildServiceProvider();
        var renderer = provider.GetRequiredService<ITemplateRenderer>();
        var template = provider.GetRequiredService<ITemplateLookup>().GetRequiredTemplate("t");
        // a render takes the logging listener from the container
        var errorListener = provider.GetRequiredService<ITemplateErrorListener>();
        var output = renderer.Render(template, StringTemplate.RuntimeVariables().Add("x", "x"), errorListener);
        Assert.Equal("[x]/[]", output);
        Assert.Equal([(LogLevel.Error, "attribute notThere isn't defined")], _log.Entries);
    }

    [Fact]
    public void TestRendererWithoutCallback() {
        var services = new ServiceCollection().AddTemplateRenderer();
        services.Configure<TemplateRendererOptions>(options => options.NewLine = "|");
        using var provider = services.BuildServiceProvider();
        Assert.NotNull(provider.GetRequiredService<ITemplateRenderer>());
    }

    private static TemplateMessage MakeMessage(Exception? cause = null) =>
        new GenericTemplateMessage(TemplateErrorType.WriteIoError, cause, []);

    [Fact]
    public void TestLoggingListener() {
        var logger = _log.CreateLogger("test");
        var listener = new LoggingTemplateErrorListener(logger);
        listener.CompileTimeError(MakeMessage());
        listener.RuntimeError(MakeMessage());
        listener.IOError(MakeMessage(new IOException("cannot write")));
        listener.Warning(MakeMessage());
        Assert.Equal(
            [LogLevel.Error, LogLevel.Error, LogLevel.Error, LogLevel.Warning],
            _log.Entries.Select(entry => entry.Level));
    }

    [Fact]
    public void TestCompositeListener() {
        var first = new CollectingErrorListener();
        var second = new CollectingErrorListener();
        var composite = new CompositeTemplateErrorListener(first, second);
        var (c, r, i, w) = (MakeMessage(), MakeMessage(), MakeMessage(), MakeMessage());
        composite.CompileTimeError(c);
        composite.RuntimeError(r);
        composite.IOError(i);
        composite.Warning(w);
        foreach (var listener in new[] { first, second }) {
            Assert.Equal(new[] { c, r, i }, listener.Errors);
            Assert.Equal(new[] { w }, listener.Warnings);
        }
    }

}
