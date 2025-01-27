using System.Collections.Generic;

namespace StringTemplate5;

public interface ITemplate {
    string Name { get; }
    string Description { get; }
    IReadOnlyList<IFormalParameter> Parameters { get; }
    ITemplateGroup Group { get; }
    bool TryGetFrameVariableIndex(string name, out int index);
}
