using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using StringTemplate5;
using StringTemplate5.Extensions.DependencyInjection;

namespace Microsoft.Extensions.DependencyInjection;

// Registers a template library and a renderer as two independent singletons, each built the first time it is asked
// for. Both also register an ITemplateErrorListener that writes to the log, unless a listener is registered already;
// render calls can take it from the container.
public static class StringTemplateServiceCollectionExtensions {

    // Registers a library and a renderer, as AddTemplateLibrary and AddTemplateRenderer do
    public static IServiceCollection AddStringTemplate(
        this IServiceCollection services,
        Action<ITemplateLibraryBuilder> configureLibrary,
        Action<ITemplateRendererBuilder>? configureRenderer = null,
        bool freeze = true
    ) => services.AddTemplateLibrary(configureLibrary, freeze).AddTemplateRenderer(configureRenderer);

    // The library is frozen unless asked otherwise: what its build finds is reported to the registered listener,
    // and an error makes asking for the library throw a TemplateException. A library that is not frozen reports
    // what compiling finds later to the listener, and throws nothing.
    public static IServiceCollection AddTemplateLibrary(
        this IServiceCollection services,
        Action<ITemplateLibraryBuilder> configure,
        bool freeze = true
    ) {
        AddTemplateErrorListener(services);
        services.AddSingleton<ITemplateLookup>(provider =>
            BuildLibrary(configure, provider.GetRequiredService<ITemplateErrorListener>(), freeze));
        return services;
    }

    // The renderer starts from the options configured for TemplateRendererOptions, as with
    // services.Configure<TemplateRendererOptions>(...), which the callback can change further
    public static IServiceCollection AddTemplateRenderer(
        this IServiceCollection services,
        Action<ITemplateRendererBuilder>? configure = null
    ) {
        AddTemplateErrorListener(services);
        services.AddOptions();
        services.AddSingleton<ITemplateRenderer>(provider => {
            var options = provider.GetRequiredService<IOptions<TemplateRendererOptions>>().Value;
            var builder = StringTemplate.CreateRendererBuilder().Configure(target => {
                target.Culture = options.Culture;
                target.NewLine = options.NewLine;
                target.LineWidth = options.LineWidth;
                target.MaxTemplateDepth = options.MaxTemplateDepth;
            });
            configure?.Invoke(builder);
            return builder.Build();
        });
        return services;
    }

    private static void AddTemplateErrorListener(IServiceCollection services) =>
        services.TryAddSingleton<ITemplateErrorListener>(provider => new LoggingTemplateErrorListener(
            (provider.GetService<ILoggerFactory>() ?? NullLoggerFactory.Instance).CreateLogger("StringTemplate5")));

    // A library that is not frozen keeps its listener for the compiles that happen later, so it gets only the
    // registered one; a frozen library reports only while it is built, also to a collector checked afterward
    private static ITemplateLookup BuildLibrary(
        Action<ITemplateLibraryBuilder> configure,
        ITemplateErrorListener errorListener,
        bool freeze
    ) {
        var builder = StringTemplate.CreateLibraryBuilder();
        configure(builder);
        if (!freeze) {
            return builder.Build(errorListener, freeze: false);
        }
        var collector = new CollectingErrorListener();
        var library = builder.Build(new CompositeTemplateErrorListener(errorListener, collector));
        if (collector.HasErrors) {
            throw new TemplateException("building the template library", collector.Errors);
        }
        return library;
    }

}
