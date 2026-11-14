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
    public IReadOnlyList<FormalParameter> Parameters { get; }
    public int RequiredParameterCount { get; }
    public bool IsEmpty => ReferenceEquals(_impl, EmptyImplementation);
    public bool IsAnonymous => Name.StartsWith(AnonymousSubtemplatePrefix);

    private readonly SortedList<string,int> _argLookup;

    public IReadOnlyList<CompiledTemplate> RegionTemplates { get; }

    // The names this template refers to, once per kind and name, including those in its
    // anonymous subtemplates; region templates keep their own references.
    public IReadOnlyList<TemplateReference> References { get; init; } = [];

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
        Parameters = parameters;
        RequiredParameterCount = parameters.Count(p => p.IsRequired);
        _argLookup = new SortedList<string,int>(parameters.ToDictionary(a => a.Name, a => a.Index), StringComparer.Ordinal);
        RegionTemplates = regionTemplates?.ToList() ?? [];
        _impl = impl;
    }

    public int Execute(TextWriter writer, TemplateRuntimeContext ctx, int iterationCount) =>
        _impl(writer, ctx, iterationCount);

}
