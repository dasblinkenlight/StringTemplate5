using StringTemplate5;
using StringTemplate5.Runtime;
using Xunit.Abstractions;

namespace Test_StringTemplate5;

public class AbstractGroupTester : AbstractParserTester {

    protected static readonly string newline = Environment.NewLine;

    protected readonly string TmpDir;

    protected AbstractGroupTester(ITestOutputHelper output) : base(output) {
        TmpDir = Path.GetFullPath(Path.Combine(Path.GetTempPath(), $"st5-{DateTime.Now.ToFileTime() / 10000}"));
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
        return null; // TODO:
    }

    protected string Render(ITemplate template, TemplateRuntimeContext context) {
        return ""; // TODO:
    }

}
