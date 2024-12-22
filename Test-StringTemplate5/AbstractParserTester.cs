using StringTemplate5;
using StringTemplate5.Compiler;
using StringTemplate5.Runtime;
using Xunit.Abstractions;

namespace Test_StringTemplate5;

public class AbstractParserTester {

    private readonly ITestOutputHelper _output;

    protected BufferedErrorListener ErrorListener { get; } = new ();

    protected AbstractParserTester(ITestOutputHelper output) {
        _output = output;
    }

    protected TemplateRuntimeContext MakeRuntimeContext(string? newLine = null) {
        var writer = new StringWriter();
        var ctrl = new AutoIndentWritingController(newLine ?? Environment.NewLine);
        return new TemplateRuntimeContext(writer, ctrl, ErrorListener);
    }

    protected string Render(string template, TemplateRuntimeContext context) {
        var errorListener = new BufferedErrorListener();
        var group = new TemplateGroup(errorListener);
        var compiled = TemplateCompiler.Compile(template, group, "<anonymous>");
        var res = compiled.Execute(context);
        _output.WriteLine("--- begin ---");
        _output.WriteLine(context.Writer.ToString());
        _output.WriteLine("--- end ---");
        _output.WriteLine($"Returned: {res}");
        return context.Writer.ToString() ?? "";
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
