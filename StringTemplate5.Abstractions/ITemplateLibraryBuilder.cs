namespace StringTemplate5;

// Configures where the templates of a library are read from
public interface ITemplateLibraryBuilder {

    // Adds the templates of a folder, found under the given name: "mail/welcome" for the template
    // welcome.st in a folder added as "mail"; with no name, under their names in the folder
    ITemplateLibraryBuilder AddFileSystem(string root, string mountAs = "");

    // Builds a library of the templates added so far. A frozen library reads and checks all of them now,
    // and reads nothing afterward; what is found goes to the listener, and given none, Build throws
    // a TemplateException if any of it is an error. A library that is not frozen reads templates as they are
    // asked for, and reports what compiling them finds to the listener; given none, to no one.
    ITemplateLookup Build(ITemplateErrorListener? errorListener = null, bool freeze = true);

}
