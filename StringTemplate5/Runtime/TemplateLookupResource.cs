using System.Reflection;

namespace StringTemplate5.Runtime;

internal class TemplateLookupResource : HierarchicalLookup {

    // With no assembly given, the resources are those of the assembly that creates the lookup
    public TemplateLookupResource(
        string root,
        ITemplateErrorListener errorListener,
        string? logicalName = null,
        Assembly? assembly = null) :
        base(new EmbeddedResourceTemplateSource(assembly ?? Assembly.GetCallingAssembly(), root),
            logicalName ?? string.Empty, errorListener) {
    }

}
