using StringTemplate5;
using StringTemplate5.Compiler;
using StringTemplate5.Runtime;
using Xunit.Abstractions;

namespace Test_StringTemplate5;

public class AbstractGroupTester : AbstractParserTester {

    protected AbstractGroupTester(ITestOutputHelper output) : base(output) {
    }

    protected ITemplateGroup ParseGroup(string name, string content) {
        using var reader = new StringReader(content);
        return TemplateGroupReader.ReadGroup(string.Empty, reader, name, ErrorListener);
    }

    protected string Render(ITemplate template, TemplateRuntimeContext context, bool expectErrors = false) {
        var compiledTemplate = template as CompiledTemplate;
        Assert.NotNull(compiledTemplate);
        var res = context.RunTemplate(compiledTemplate, TemplateArguments.Empty, preserveIndentation: true);
        _output.WriteLine("--- begin ---");
        _output.WriteLine(res);
        _output.WriteLine("--- end ---");
        if (!expectErrors) {
            Assert.Empty(ErrorListener.Errors);
        }
        return res;
    }

}
