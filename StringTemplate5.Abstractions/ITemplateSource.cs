namespace StringTemplate5;

// Where the files of a template library are kept. Items and folders are named by paths relative
// to the source's root, separated by '/' on every platform, with no leading '/': "mail/welcome.st".
// Empty path references the root folder.
public interface ITemplateSource {

    // Opens an item for reading, or returns null if there is no such item
    TextReader? OpenItem(string path);

    // The paths of the items directly in a folder, or null if there is no such folder
    IEnumerable<string>? ListItems(string folder);

    // The paths of the folders directly in a folder that exists
    IEnumerable<string> ListFolders(string folder);

    // How messages name an item, such as its full path on disk
    string DescribeItem(string path);

}
