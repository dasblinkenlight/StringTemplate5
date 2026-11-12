using System.Collections.Generic;

namespace StringTemplate5.Runtime;

internal record CompiledTemplateInfo(
    CompiledTemplate Template,
    TemplateGroup DefinedIn,
    TemplateGroup ResolveFrom) : ITemplate {

    public string Name => Template.Name;

    public string Description => Template.Description;

    public IReadOnlyList<IFormalParameter> Parameters => Template.Parameters;
}
