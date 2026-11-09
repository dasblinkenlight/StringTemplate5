namespace StringTemplate5.Runtime;

internal record CompiledTemplateInfo(
    CompiledTemplate Template,
    TemplateGroup NativeGroup,
    ITemplateLookup NativeLookup);
