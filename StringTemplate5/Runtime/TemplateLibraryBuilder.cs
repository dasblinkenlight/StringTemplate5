using System;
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

    public ITemplateLookup Build(ITemplateErrorListener? errorListener = null) {
        CollectingErrorListener? collector = null;
        var res = BuildFrozenLibrary(errorListener ?? (collector = new CollectingErrorListener()));
        return collector is not { HasErrors: true } ?
            res : throw new TemplateException("building the template library", collector.Errors);
    }

    // The lookups keep the listener for what compiling finds after the build; the frozen library compiles nothing
    // after it, so the listener of a build that was given none is not used again
    private TemplateLookupAggregate BuildFrozenLibrary(ITemplateErrorListener errorListener) {
        var lookups = _fileSystems.Select(fileSystem =>
            new TemplateLookupFilesystem(fileSystem.Root, errorListener, fileSystem.MountAs));
        var library = new TemplateLookupAggregate(lookups);
        library.Freeze(errorListener);
        return library;
    }

}
