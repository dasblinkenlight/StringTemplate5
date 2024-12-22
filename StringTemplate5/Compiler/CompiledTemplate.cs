using System;
using System.IO;
using StringTemplate5.Runtime;

namespace StringTemplate5.Compiler;

// writer, controller, invocation depth -> number of chars written
using CompiledTemplateDelegate = Func<TemplateRuntimeContext,int,int>;

internal class CompiledTemplate {

    private readonly CompiledTemplateDelegate _compiledTemplate;

    public CompiledTemplate(CompiledTemplateDelegate compiledTemplate) {
        _compiledTemplate = compiledTemplate;
    }

    internal int Execute(TemplateRuntimeContext ctx) => _compiledTemplate(ctx, 0);

}
