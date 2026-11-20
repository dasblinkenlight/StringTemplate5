using System.Collections.Generic;
using System.Linq;

namespace StringTemplate5.Runtime;

internal sealed class TemplateLibraryBuilder : ITemplateLibraryBuilder {

    // the folders added so far; each build makes lookups of its own for them
    private readonly List<(string Root, string MountAs)> _fileSystems = [];

    public ITemplateLibraryBuilder AddFileSystem(string root, string mountAs = "") {
        _fileSystems.Add((root, mountAs));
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
        var lookups = _fileSystems.Select(fileSystem =>
            new TemplateLookupFilesystem(fileSystem.Root, errorListener, fileSystem.MountAs));
        var library = new TemplateLookupAggregate(lookups);
        if (freeze) {
            library.Freeze(errorListener);
        }
        return library;
    }

}
