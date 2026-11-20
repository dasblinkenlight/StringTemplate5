namespace StringTemplate5;

public static class TemplateLibraryBuilderExtensions {

    // Adds the resources embedded in the assembly that defines TMarker, whose names start with the root
    public static ITemplateLibraryBuilder AddEmbeddedResources<TMarker>(
        this ITemplateLibraryBuilder builder,
        string root,
        string mountAs = ""
    ) => builder.AddEmbeddedResources(typeof(TMarker).Assembly, root, mountAs);

}
