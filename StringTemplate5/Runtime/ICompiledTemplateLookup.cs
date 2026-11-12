namespace StringTemplate5.Runtime;

internal interface ICompiledTemplateLookup {
    CompiledTemplateInfo? FindTemplateInfo(string name);
    TemplateGroup? FindTemplateGroup(string name);
    TemplateDictionary? FindTemplateDictionary(string name);
}
