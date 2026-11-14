using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace StringTemplate5.Runtime;

// Runtime context, iteration number -> number of chars written
using CompiledTemplateDelegate = Func<TextWriter,TemplateRuntimeContext,int,int>;

internal class CompiledTemplate {

    public const string AnonymousSubtemplatePrefix = "_sub";
    private static readonly CompiledTemplateDelegate EmptyImplementation = (_, _, _) => 0;

    public string Name { get; }
    public string Description { get; }
    public IReadOnlyList<FormalParameter> Parameters => _parameters;
    public int RequiredParameterCount { get; }
    public bool IsEmpty => ReferenceEquals(_impl, EmptyImplementation);
    public bool IsAnonymous => Name.StartsWith(AnonymousSubtemplatePrefix);

    private readonly IReadOnlyList<FormalParameter> _parameters;
    private readonly SortedList<string,int> _argLookup;
    // Region templates defined inside this template, kept only so that the group reader can register them;
    // anonymous subtemplates are not kept here, because they are bound at runtime by the frame that uses them
    private readonly IReadOnlyList<CompiledTemplate> _regionTemplates;
    private readonly CompiledTemplateDelegate _impl;

    public bool TryGetFrameVariableIndex(string name, out int index) => _argLookup.TryGetValue(name, out index);

    public static CompiledTemplate MakeEmpty(string name) => new(name, string.Empty, [], EmptyImplementation);

    public CompiledTemplate(
        string name,
        string description,
        FormalParameter[] parameters,
        CompiledTemplateDelegate impl,
        IEnumerable<CompiledTemplate>? regionTemplates = null
    ) {
        Name = name;
        Description = description;
        _parameters = parameters;
        RequiredParameterCount = parameters.Count(p => p.DefaultValueText == null);
        _argLookup = new SortedList<string,int>(parameters.ToDictionary(a => a.Name, a => a.Index));
        _regionTemplates = regionTemplates?.ToList() ?? [];
        _impl = impl;
    }

    public int Execute(TextWriter writer, TemplateRuntimeContext ctx, int iterationCount) =>
        _impl(writer, ctx, iterationCount);

    public IReadOnlyList<CompiledTemplate> RegionTemplates => _regionTemplates;

    // The names this template refers to, once per kind and name, including those in its
    // anonymous subtemplates; region templates keep their own references
    public IReadOnlyList<TemplateReference> References { get; init; } = [];

}
