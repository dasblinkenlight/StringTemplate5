namespace StringTemplate5;

// Configures where the templates of a library are read from
public interface ITemplateLibraryBuilder {

    // Adds the templates of a folder, found under the given name: "mail/welcome" for the template
    // welcome.st in a folder added as "mail"; with no name, under their names in the folder
    ITemplateLibraryBuilder AddFileSystem(string root, string mountAs = "");

    // Builds a library of the templates added so far, reads all of them and checks them.
    // What is found goes to the listener; given none, Build throws a TemplateException if any of it is an error.
    ITemplateLookup Build(ITemplateErrorListener? errorListener = null);

}
