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
    internal IDictionary<string,int> ArgLookup { get; }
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
        ArgLookup = new SortedList<string,int>(arguments.ToDictionary(a => a.Name, a => a.Index));
        _subTemplates = subTemplates?.ToList() ?? [];
        _impl = impl;
    }

    internal int Execute(TextWriter writer,
        TemplateRuntimeContext ctx,
        object?[] arguments,
        string[]? argNames,
        int? iterationCount = null) {
        if (arguments.Length > NumExplicitParameters) {
            ctx.ErrorListener.RuntimeError(
                TemplateErrorType.ArgumentCountMismatch, null, arguments.Length, Name, NumExplicitParameters);
            return 0;
        }
        // validate names and decide if we need to re-order arguments
        var needReordering = false;
        if (argNames != null) {
            for (var i = 0; i < argNames.Length; ++i) {
                if (ArgLookup.TryGetValue(argNames[i], out var idx)) {
                    if (idx != i) {
                        needReordering = true;
                    }
                } else {
                    ctx.ErrorListener.RuntimeError(
                        TemplateErrorType.ArgumentNameUnknown, null, argNames[i]);
                    return 0;
                }
            }
        }
        // prepare locals
        var locals = new object?[Parameters.Length];
        // copy arguments into parameter positions
        if (!needReordering) {
            arguments.CopyTo(locals, 0);
        } else {
            Debug.Assert(argNames != null);
            for (var i = 0; i < argNames.Length; ++i) {
                // We know the lookup is going to succeed
                locals[ArgLookup[argNames[i]]] = arguments[i];
            }
        }
        // provide values for the omitted parameters
        for (var i = arguments.Length ; i != NumExplicitParameters ; i++) {
            var param = Parameters[i];
            locals[i] = ctx.GetContextVariable(param.Name) ?? param.DefaultValue;
            if (locals[i] == null && param.TemplateDefault != null) {
                locals[i] = ctx.RunTemplate(param.TemplateDefault, [], null, 0);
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

}
