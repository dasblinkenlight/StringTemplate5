namespace StringTemplate5.Runtime;

internal class TemplateLookupFilesystem : HierarchicalLookup {

    public TemplateLookupFilesystem(string root, ITemplateErrorListener errorListener, string logicalName) :
        base(new FileSystemTemplateSource(root), logicalName, errorListener) {
    }

}
