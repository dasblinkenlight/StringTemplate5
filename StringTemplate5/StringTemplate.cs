using System.Collections.Generic;
using StringTemplate5.Runtime;

namespace StringTemplate5;

// Where users start: it creates the builders, and the objects that users pass to them,
// so that users name no other type of this project
public static class StringTemplate {

    public static ITemplateLibraryBuilder CreateLibraryBuilder() => new TemplateLibraryBuilder();

    public static ITemplateRendererBuilder CreateRendererBuilder() => new TemplateRendererBuilder();

    public static IRuntimeVariables RuntimeVariables() => new Runtime.RuntimeVariables();

    // Writes the outputs that the output option names into files under the folder, which must exist and be writable
    public static OutputResolverDelegate FileOutputResolver(string path) => new Runtime.FileOutputResolver(path).Open;

    // Writes the text of each output that the output option names into the dictionary, under its name
    public static OutputResolverDelegate InMemoryOutputResolver(IDictionary<string,string> outputs) =>
        new Runtime.InMemoryOutputResolver(outputs).Open;

}
