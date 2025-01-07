using StringTemplate5;
using StringTemplate5.Compiler;
using StringTemplate5.Runtime;
using Xunit.Abstractions;

namespace Test_StringTemplate5;

public class AbstractGroupTester : AbstractParserTester {

    protected readonly string TmpDir;
    private static int sequenceNum = 10000;

    protected AbstractGroupTester(ITestOutputHelper output) : base(output) {
        TmpDir = Path.GetFullPath(Path.Combine(Path.GetTempPath(), $"st5-{sequenceNum++}-{DateTime.Now.ToFileTime()}"));
    }

    protected static void WriteFile(string dir, string fileName, string content) {
        if (Path.IsPathRooted(fileName)) {
            throw new ArgumentException("Expected a non-rooted path", nameof(fileName));
        }
        var fullPath = Path.GetFullPath(Path.Combine(dir, fileName));
        var absDir = Path.GetDirectoryName(fullPath);
        if (!Directory.Exists(absDir)) {
            Directory.CreateDirectory(absDir!);
        }
        File.WriteAllText(fullPath, content);
    }

    protected ITemplateGroup ParseGroup(string path) {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        using var reader = new StreamReader(stream);
        return TemplateGroupReader.ReadGroup(string.Empty, reader, Path.GetFileName(path), ErrorListener);
    }

    protected ITemplateGroup ParseStringGroup(string group) {
        using var reader = new StringReader(group);
        return TemplateGroupReader.ReadGroup(string.Empty, reader, "<str>", ErrorListener);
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
