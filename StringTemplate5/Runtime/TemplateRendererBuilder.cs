using System;
using System.Linq;

namespace StringTemplate5.Runtime;

internal sealed class TemplateRendererBuilder : ITemplateRendererBuilder {

    private readonly TypeRegistry<ModelAdaptorDelegate> _adaptors = BuiltinModelAdaptors.DefaultAdaptors;

    private readonly TypeRegistry<AttributeRendererDelegate> _renderers = new();

    private readonly TemplateRendererOptions _options = new();

    public ITemplateRendererBuilder AddModelAdaptor(Type type, ModelAdaptorDelegate adaptor) {
        _adaptors[type] = adaptor;
        return this;
    }

    public ITemplateRendererBuilder AddAttributeRenderer(Type type, AttributeRendererDelegate renderer) {
        _renderers[type] = renderer;
        return this;
    }

    // The delegates of the built-in renderers are created with new: the compiler caches a delegate converted
    // from a method group in a field it checks for null, a branch that a method called once never takes

    public ITemplateRendererBuilder AddDateRenderer() {
        var renderer = new AttributeRendererDelegate(Renderer.ForDate);
        return AddAttributeRenderer(typeof(DateTime), renderer).AddAttributeRenderer(typeof(DateTimeOffset), renderer);
    }

    private static readonly Type[] NumericTypes = [
        typeof(byte), typeof(sbyte), typeof(short), typeof(ushort), typeof(int), typeof(uint),
        typeof(long), typeof(ulong), typeof(float), typeof(double), typeof(decimal)
    ];

    public ITemplateRendererBuilder AddNumberRenderer() {
        var renderer = new AttributeRendererDelegate(Renderer.ForNumber);
        foreach (var type in NumericTypes) {
            AddAttributeRenderer(type, renderer);
        }
        return this;
    }

    public ITemplateRendererBuilder AddStringRenderer() =>
        AddAttributeRenderer(typeof(string), new AttributeRendererDelegate(Renderer.ForString));

    public ITemplateRendererBuilder Configure(Action<TemplateRendererOptions> configure) {
        configure(_options);
        return this;
    }

    // The renderer gets registries and options of its own, which nothing changes afterward
    public ITemplateRenderer Build() => new TemplateRenderer(
        Copy(_adaptors),
        Copy(_renderers),
        new TemplateRendererOptions {
            Culture = _options.Culture,
            NewLine = _options.NewLine,
            LineWidth = _options.LineWidth,
            MaxTemplateDepth = _options.MaxTemplateDepth
        });

    private static TypeRegistry<T> Copy<T>(TypeRegistry<T> registry) => new(registry.ToArray());

}
