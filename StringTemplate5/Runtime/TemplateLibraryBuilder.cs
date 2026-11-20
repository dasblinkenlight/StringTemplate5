using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace StringTemplate5.Runtime;

internal sealed class TemplateLibraryBuilder : ITemplateLibraryBuilder {

    // the sources added so far; each build makes lookups of its own for them
    private readonly List<(ITemplateSource Source, string MountAs)> _sources = [];

    public ITemplateLibraryBuilder AddFileSystem(string root, string mountAs = "") =>
        AddSource(new FileSystemTemplateSource(root), mountAs);

    public ITemplateLibraryBuilder AddEmbeddedResources(Assembly assembly, string root, string mountAs = "") =>
        AddSource(new EmbeddedResourceTemplateSource(assembly, root), mountAs);

    public ITemplateLibraryBuilder AddStrings(IReadOnlyDictionary<string,string> items, string mountAs = "") =>
        AddSource(new InMemoryTemplateSource(items), mountAs);

    public ITemplateLibraryBuilder AddSource(ITemplateSource source, string mountAs = "") {
        _sources.Add((source, mountAs));
        return this;
    }

    public ITemplateLookup Build(ITemplateErrorListener? errorListener = null, bool freeze = true) {
        CollectingErrorListener? collector = null;
        var res = BuildLibrary(errorListener ?? (collector = new CollectingErrorListener()), freeze);
        return collector is not { HasErrors: true } ?
            res : throw new TemplateException("building the template library", collector.Errors);
    }

    // The lookups keep the listener for what compiling finds after the build. A frozen library compiles nothing
    // after it; one that is not frozen and was built with no listener reports to a collector no one reads.
    private TemplateLookupAggregate BuildLibrary(ITemplateErrorListener errorListener, bool freeze) {
        var lookups = _sources.Select(source => new HierarchicalLookup(source.Source, source.MountAs, errorListener));
        var library = new TemplateLookupAggregate(lookups);
        if (freeze) {
            library.Freeze(errorListener);
        }
        return library;
    }

}
