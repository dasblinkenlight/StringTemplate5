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
    private readonly FormalArgument[] _parameters;
    internal int NumExplicitParameters { get; }
    private readonly IDictionary<string,int> _argLookup;
    private readonly List<CompiledTemplate> _subTemplates;
    private readonly CompiledTemplateDelegate _impl;

    public CompiledTemplate(
        string name,
        FormalArgument[] arguments,
        int numExplicitParameters,
        CompiledTemplateDelegate impl,
        IEnumerable<CompiledTemplate>? subTemplates = null
    ) {
        Debug.Assert(arguments.Length >= numExplicitParameters);
        Name = name;
        _parameters = arguments;
        NumExplicitParameters = numExplicitParameters;
        _argLookup = new SortedList<string,int>(arguments.ToDictionary(a => a.Name, a => a.Index));
        _subTemplates = subTemplates?.ToList() ?? [];
        _impl = impl;
    }

    internal int Execute(TextWriter writer, TemplateRuntimeContext ctx, object?[] arguments, int? iterationCount = null) {
        if (arguments.Length > NumExplicitParameters) {
            throw new InvalidOperationException(
                $"Passing {arguments.Length} arguments to a template with {NumExplicitParameters} parameters");
        }
        // prepare locals
        var locals = new object?[_parameters.Length];
        // copy arguments into parameter positions
        arguments.CopyTo(locals, 0);
        // provide values for the omitted parameters
        for (var i = arguments.Length ; i != NumExplicitParameters ; i++) {
            locals[i] = null; // TODO: use the defaults
        }
        for (var i = NumExplicitParameters; i != locals.Length; ++i) {
            locals[i] = ctx.GetContextVariable(_parameters[i].Name);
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
