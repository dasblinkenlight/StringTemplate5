using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using StringTemplate5.Runtime;

namespace StringTemplate5.Compiler;

// Runtime context, iteration number -> number of chars written
using CompiledTemplateDelegate = Func<TextWriter,TemplateRuntimeContext,int,int>;

internal class CompiledTemplate : ITemplate {

    public string Name { get; }
    public string Description { get; }
    public FormalArgument[] Parameters { get; }
    internal int NumExplicitParameters { get; }
    private readonly IDictionary<string,int> _argLookup;
    private readonly List<CompiledTemplate> _subTemplates;
    private readonly CompiledTemplateDelegate _impl;
    public TemplateGroup NativeGroup { get; internal set; } = TemplateGroup.InvariantGroup;

    public static CompiledTemplate Empty { get; } = new CompiledTemplate("#EMPTY#", string.Empty, [], 0, (_,_,_) => 0);

    public CompiledTemplate(
        string name,
        string description,
        FormalArgument[] arguments,
        int numExplicitParameters,
        CompiledTemplateDelegate impl,
        IEnumerable<CompiledTemplate>? subTemplates = null
    ) {
        Debug.Assert(arguments.Length >= numExplicitParameters);
        Name = name;
        Description = description.RemoveUnnecessarySlashes();
        Parameters = arguments;
        NumExplicitParameters = numExplicitParameters;
        _argLookup = new SortedList<string,int>(arguments.ToDictionary(a => a.Name, a => a.Index));
        _subTemplates = subTemplates?.ToList() ?? [];
        _impl = impl;
    }

    internal int Execute(TextWriter writer,
        TemplateRuntimeContext ctx,
        object?[] arguments,
        int? iterationCount = null) {
        if (arguments.Length > NumExplicitParameters) {
            ctx.ErrorListener.RuntimeError(
                TemplateErrorType.ArgumentCountMismatch, null, arguments.Length, Name, NumExplicitParameters);
            return 0;
        }
        // prepare locals
        var locals = new object?[Parameters.Length];
        // copy arguments into parameter positions
        arguments.CopyTo(locals, 0);
        // provide values for the omitted parameters
        for (var i = arguments.Length ; i != NumExplicitParameters ; i++) {
            var param = Parameters[i];
            locals[i] = ctx.GetContextVariable(param.Name) ?? param.DefaultValue;
            if (locals[i] == null) {
                // TODO: Evaluate template default
            }
        }
        for (var i = NumExplicitParameters; i != locals.Length; ++i) {
            locals[i] = ctx.GetContextVariable(Parameters[i].Name);
        }
        ctx.PushFrame(this, locals);
        var result = _impl(writer, ctx, iterationCount ?? 0);
        ctx.PopFrame();
        return result;
    }

    internal bool TryGetLocalFromFrame(TemplateFrame frame, string name, out object? value) {
        if (_argLookup.TryGetValue(name, out var index)) {
            value = frame[index];
            return true;
        }
        value = null;
        return false;
    }

}
