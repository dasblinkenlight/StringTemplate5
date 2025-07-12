using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace StringTemplate5.Runtime;

// Runtime context, iteration number -> number of chars written
using CompiledTemplateDelegate = Func<TextWriter,TemplateRuntimeContext,int,int>;

internal class CompiledTemplate : ITemplate {

    public const string AnonymousSubtemplatePrefix = "_sub";
    private static readonly CompiledTemplateDelegate EmptyImplementation = (_, _, _) => 0;

    public string Name { get; }
    public string Description { get; }
    public IReadOnlyList<IFormalParameter> Parameters => _parameters;
    public int RequiredParameterCount { get; }
    public bool IsEmpty => ReferenceEquals(_impl, EmptyImplementation);
    public bool IsAnonymous => Name.StartsWith(AnonymousSubtemplatePrefix);

    private readonly IReadOnlyList<FormalParameter> _parameters;
    private readonly SortedList<string,int> _argLookup;
    private readonly IReadOnlyList<CompiledTemplate> _subTemplates;
    private readonly CompiledTemplateDelegate _impl;
    private TemplateGroup _group = TemplateGroup.InvariantGroup;
    private ITemplateLookup _nativeLookup = TemplateGroup.InvariantGroup;

    public TemplateGroup NativeGroup {
        get => _group;
        internal set {
            _group = value;
            foreach (var template in _subTemplates) {
                template.NativeGroup = _group;
            }
        }
    }

    public ITemplateLookup NativeLookup {
        get => _nativeLookup;
        internal set {
            _nativeLookup = value;
            foreach (var template in _subTemplates) {
                template.NativeLookup = _nativeLookup;
            }
        }
    }

    public bool TryGetFrameVariableIndex(string name, out int index) => _argLookup.TryGetValue(name, out index);

    public static CompiledTemplate MakeEmpty(string name) => new(name, string.Empty, [], EmptyImplementation);

    public CompiledTemplate(
        string name,
        string description,
        FormalParameter[] parameters,
        CompiledTemplateDelegate impl,
        IEnumerable<CompiledTemplate>? subTemplates = null
    ) {
        Name = name;
        Description = description;
        _parameters = parameters;
        RequiredParameterCount = parameters.Count(p => p.DefaultValueText == null);
        _argLookup = new SortedList<string,int>(parameters.ToDictionary(a => a.Name, a => a.Index));
        _subTemplates = subTemplates?.ToList() ?? [];
        _impl = impl;
    }

    public int Execute(TextWriter writer, TemplateRuntimeContext ctx, int iterationCount) =>
        _impl(writer, ctx, iterationCount);

    public IEnumerable<CompiledTemplate> RegionTemplates => _subTemplates.Where(r => r.Name.StartsWith("/region__"));

}
