using System;
using System.Linq;

namespace StringTemplate5.Runtime;

internal sealed class TemplateRendererBuilder : ITemplateRendererBuilder {

    private readonly TypeRegistry<ModelAdaptorDelegate> _adaptors = BuiltinModelAdaptors.DefaultAdaptors;

    private readonly TypeRegistry<AttributeRendererDelegate> _renderers = new();

    public ITemplateRendererBuilder AddModelAdaptor(Type type, ModelAdaptorDelegate adaptor) {
        _adaptors[type] = adaptor;
        return this;
    }

    public ITemplateRendererBuilder AddAttributeRenderer(Type type, AttributeRendererDelegate renderer) {
        _renderers[type] = renderer;
        return this;
    }

    // The renderer gets registries of its own, which nothing changes afterward
    public ITemplateRenderer Build() => new TemplateRenderer(Copy(_adaptors), Copy(_renderers));

    private static TypeRegistry<T> Copy<T>(TypeRegistry<T> registry) => new(registry.ToArray());

}
