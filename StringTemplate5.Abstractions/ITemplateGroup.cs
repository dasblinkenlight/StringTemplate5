namespace StringTemplate5;

// The templates and dictionaries of one group: a folder or a group file.
// Names are relative to the group, or paths from it into other groups.
public interface ITemplateGroup {

    // A template instance that resolves the names it calls from this group,
    // even when the template itself is defined in a group that this one imports
    ITemplate? FindTemplate(string name);

    ITemplateDictionary? FindDictionary(string name);

    string Description { get; }

}
