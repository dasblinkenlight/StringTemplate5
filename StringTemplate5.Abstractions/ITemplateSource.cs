namespace StringTemplate5;

// An interface for exploring and accessing template sources.
// Sources and folders are named by paths relative to the source's root, separated by '/'
// with no leading '/', for example "mail/welcome.st". Empty path refers to the root folder.
public interface ITemplateSource {

    // Opens an item for reading, or returns null if there is no such item
    TextReader? OpenItem(string path);

    // What a folder holds, or null if there is no such folder
    TemplateSourceFolder? ListFolder(string folder);

    // How messages name an item, such as its full path on disk
    string DescribeItem(string path);

}
