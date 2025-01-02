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
        return TemplateGroupReader.ReadGroup(string.Empty, reader, ErrorListener);
    }

    protected string Render(ITemplate template, TemplateRuntimeContext context) {
        var compiledTemplate = template as CompiledTemplate;
        Assert.NotNull(compiledTemplate);
        using var writer = new StringWriter();
        var res = compiledTemplate.Execute(writer, context, [], null, false);
        _output.WriteLine("--- begin ---");
        _output.WriteLine(writer.ToString());
        _output.WriteLine("--- end ---");
        _output.WriteLine($"Returned: {res}");
        return writer.ToString();
    }

}
