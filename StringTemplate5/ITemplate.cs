using System.Collections.Generic;
using StringTemplate5.Compiler;

namespace StringTemplate5;

public interface ITemplate {
    string Name { get; }
    string Description { get; }
    IReadOnlyList<IFormalParameter> Parameters { get; }
    ITemplateGroup Group { get; }
    bool TryGetFrameVariableIndex(string name, out int index);
}
