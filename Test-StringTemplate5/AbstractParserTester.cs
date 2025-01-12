using System.Globalization;
using StringTemplate5.Compiler;
using StringTemplate5.Runtime;
using Xunit.Abstractions;

namespace Test_StringTemplate5;

public class AbstractParserTester {

    protected readonly ITestOutputHelper _output;

    protected BufferedErrorListener ErrorListener { get; } = new ();

    protected AbstractParserTester(ITestOutputHelper output) {
        _output = output;
        Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
    }

    internal TemplateRuntimeContext MakeRuntimeContext(
        string? newLine = null,
        CultureInfo? culture = null,
        bool noIndent = false) {
        var ctrl = noIndent ?
            new TemplateRuntimeContext.NoIndentWritingController() :
            new AutoIndentWritingController(newLine ?? Environment.NewLine);
        var res = new TemplateRuntimeContext(ctrl, ErrorListener, culture);
        return res;
    }

    internal CompiledTemplate CompileTemplate(string template, string name, params FormalParameter[] parameters) =>
        TemplateCompiler.Compile(template, name, name, ErrorListener, parameters: parameters);

    protected string Render(
        string template,
        string[] paramNames,
        TemplateRuntimeContext context,
        bool expectErrors = false
    ) {
        var compiledTemplate = CompileTemplate(template, "<anonymous>",
            paramNames.Select((name, index) => new FormalParameter(name, index)).ToArray());
        var res = context.RunTemplate(compiledTemplate, TemplateArguments.Empty, preserveIndentation: true);
        _output.WriteLine("--- begin ---");
        _output.WriteLine(res);
        _output.WriteLine("--- end ---");
        if (!expectErrors) {
            Assert.Empty(ErrorListener.Errors);
        }
        return res;
    }

    protected class User {
        public int id;
        public string name;
        public static string StaticField = "field_value";

        public User(int id, string name) {
            this.id = id;
            this.name = name;
        }

        public bool IsManager => true;
        public bool HasParkingSpot => true;
        public string Name => name;
        public static string GetStaticMethod() => "method_result";
        public static string StaticProperty => "property_result";
    }

    protected class HashableUser : User {
        public HashableUser(int id, string name) : base(id, name) {
        }
        public override int GetHashCode() => id;
        public override bool Equals(object? o) =>
            (o is HashableUser hu) && (id == hu.id && string.Equals(name, hu.name));
    }

}
