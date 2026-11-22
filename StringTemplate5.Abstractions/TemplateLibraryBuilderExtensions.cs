namespace StringTemplate5;

public static class TemplateLibraryBuilderExtensions {

    // Adds resources prefixed by root, embedded in TMarker's assembly.
    public static ITemplateLibraryBuilder AddEmbeddedResources<TMarker>(
        this ITemplateLibraryBuilder builder,
        string root,
        string mountAs = ""
    ) => builder.AddEmbeddedResources(typeof(TMarker).Assembly, root, mountAs);

}
