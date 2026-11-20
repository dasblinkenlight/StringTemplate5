using System.Reflection;

namespace StringTemplate5;

// Configures where the templates of a library are read from. The templates of each source are found
// under the name it is added as: "mail/welcome" for the template welcome.st of a source added as "mail";
// with no name, under their paths in the source.
public interface ITemplateLibraryBuilder {

    // Adds the files under a folder, which must exist
    ITemplateLibraryBuilder AddFileSystem(string root, string mountAs = "");

    // Adds the resources embedded in the assembly whose names start with the root, such as "MyApp.Templates";
    // dots separate the folders in their names, as in "MyApp.Templates.mail.welcome.st"
    ITemplateLibraryBuilder AddEmbeddedResources(Assembly assembly, string root, string mountAs = "");

    // Adds templates kept in strings, by their paths, as in ["mail/welcome.st"] = "welcome(user) ::= ...";
    // the dictionary is copied
    ITemplateLibraryBuilder AddStrings(IReadOnlyDictionary<string,string> items, string mountAs = "");

    ITemplateLibraryBuilder AddSource(ITemplateSource source, string mountAs = "");

    // Builds a library of the templates added so far. A frozen library reads and checks all of them now,
    // and reads nothing afterward; what is found goes to the listener, and given none, Build throws
    // a TemplateException if any of it is an error. A library that is not frozen reads templates as they are
    // asked for, and reports what compiling them finds to the listener; given none, to no one.
    ITemplateLookup Build(ITemplateErrorListener? errorListener = null, bool freeze = true);

}
