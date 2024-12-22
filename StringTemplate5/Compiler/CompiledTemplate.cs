using System;
using System.IO;
using System.Linq;
using StringTemplate5.Runtime;

namespace StringTemplate5.Compiler;

// writer, controller, invocation depth -> number of chars written
using CompiledTemplateDelegate = Func<TemplateRuntimeContext,int,int>;

internal class CompiledTemplate {

    public string Name { get; }
    public FormalArgument[] Arguments { get; }
    private readonly CompiledTemplateDelegate _impl;

    public CompiledTemplate(string name, FormalArgument[] arguments, CompiledTemplateDelegate impl) {
        Name = name;
        Arguments = arguments;
        _impl = impl;
    }

    internal int Execute(TemplateRuntimeContext ctx) {
        // prepare locals
        var locals = Arguments.Select(a => ctx.GetContextVariable(a.Name)).ToArray();
        ctx.PushFrame(this, locals);
        var result = _impl(ctx, 0);
        ctx.PopFrame();
        return result;
    }

}
