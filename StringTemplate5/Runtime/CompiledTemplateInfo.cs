using System.Collections.Generic;

namespace StringTemplate5.Runtime;

// A template "instance": compiled code plus the context it runs in.
// NativeGroup is the "defined-in" group, used for super/imported lookups.
// NativeLookup is the "resolve-from" lookup, used for names called from the template;
// it can differ from NativeGroup, which is what makes polymorphic lookup possible.
internal record CompiledTemplateInfo(
    CompiledTemplate Template,
    TemplateGroup NativeGroup,
    ITemplateLookup NativeLookup) : ITemplate {

    public string Name => Template.Name;

    public string Description => Template.Description;

    public IReadOnlyList<IFormalParameter> Parameters => Template.Parameters;

    // Transitional: binds a template to the group and lookup stored on it.
    // Goes away together with CompiledTemplate.NativeGroup / NativeLookup.
    public static CompiledTemplateInfo FromNative(CompiledTemplate template) => new(
        template,
        template.NativeGroup ?? TemplateGroup.InvariantGroup,
        template.NativeLookup ?? ITemplateLookup.NullLookup);
}
