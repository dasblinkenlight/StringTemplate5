namespace StringTemplate5;

// What a folder of a template source holds directly: the paths of its items, and of its folders
public sealed record TemplateSourceFolder(IEnumerable<string> Items, IEnumerable<string> Folders);
