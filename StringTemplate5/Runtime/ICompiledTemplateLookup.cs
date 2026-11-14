namespace StringTemplate5.Runtime;

internal interface ICompiledTemplateLookup {
    CompiledTemplateInfo? FindTemplateInfo(string name);
    TemplateGroup? FindTemplateGroup(string name);
    TemplateDictionaryInfo? FindDictionaryInfo(string name);
}
