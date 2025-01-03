using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using StringTemplate5.Runtime;

namespace StringTemplate5.Compiler;

// Runtime context, iteration number -> number of chars written
using CompiledTemplateDelegate = Func<TextWriter,TemplateRuntimeContext,int,int>;

internal class CompiledTemplate : ITemplate {

    public string Name { get; }
    public string Description { get; }
    public ITemplateGroup Group => _nativeGroup;
    public IReadOnlyList<IFormalParameter> Parameters => _parameters;

    private readonly IReadOnlyList<FormalParameter> _parameters;
    private readonly SortedList<string,int> _argLookup;
    private readonly List<CompiledTemplate> _subTemplates;
    private readonly CompiledTemplateDelegate _impl;
    private TemplateGroup _nativeGroup = TemplateGroup.InvariantGroup;

    public TemplateGroup NativeGroup {
        get => _nativeGroup;
        internal set {
            _nativeGroup = value;
            foreach (var template in _subTemplates) {
                template.NativeGroup = _nativeGroup;
            }
        }
    }

    public bool TryGetFrameVariableIndex(string name, out int index) => _argLookup.TryGetValue(name, out index);

    public static CompiledTemplate Empty { get; } = new CompiledTemplate("#EMPTY#", string.Empty, [], (_,_,_) => 0);

    public CompiledTemplate(
        string name,
        string description,
        FormalParameter[] parameters,
        CompiledTemplateDelegate impl,
        IEnumerable<CompiledTemplate>? subTemplates = null
    ) {
        Name = name;
        Description = description.RemoveUnnecessarySlashes();
        _parameters = parameters;
        _argLookup = new SortedList<string,int>(parameters.ToDictionary(a => a.Name, a => a.Index));
        _subTemplates = subTemplates?.ToList() ?? [];
        _impl = impl;
    }

    internal int Execute(TextWriter writer,
        TemplateRuntimeContext ctx,
        object?[] arguments,
        string[]? argNames,
        bool hasPassThrough,
        int? iterationCount = null
    ) {
        if (arguments.Length > _parameters.Count) {
            ctx.ErrorListener.RuntimeError(
                TemplateErrorType.ArgumentCountMismatch, null, arguments.Length, Name, _parameters.Count);
            return 0;
        }
        var locals = ctx.BuildFrameForTemplate(this, arguments, argNames, hasPassThrough);
        ctx.PushFrame(this, locals);
        var result = _impl(writer, ctx, iterationCount ?? 0);
        ctx.PopFrame();
        return result;
    }

}
