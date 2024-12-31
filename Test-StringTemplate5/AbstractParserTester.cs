using System.Globalization;
using StringTemplate5;
using StringTemplate5.Compiler;
using StringTemplate5.Runtime;
using Xunit.Abstractions;

namespace Test_StringTemplate5;

public class AbstractParserTester {

    protected readonly ITestOutputHelper _output;

    protected BufferedErrorListener ErrorListener { get; private set; } = new ();

    protected AbstractParserTester(ITestOutputHelper output) {
        _output = output;
        Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
    }

    internal TemplateRuntimeContext MakeRuntimeContext(
        string? newLine = null,
        CultureInfo? culture = null,
        ITemplateGroup? group = null,
        bool noIndent = false) {
        var ctrl = noIndent ?
            new TemplateRuntimeContext.NoIndentWritingController() :
            new AutoIndentWritingController(newLine ?? Environment.NewLine);
        var res = new TemplateRuntimeContext(ctrl, ErrorListener, culture);
        if (group is TemplateGroup templateGroup) {
            res.TemplateLookup = templateGroup._templates;
            res.DictionaryLookup = templateGroup._dictionaries;
        }
        return res;
    }

    protected string Render(
        string template,
        TemplateRuntimeContext context,
        params (string name, string template, string[] paramNames)[] other
    ) {
        var compiled = TemplateCompiler.Compile(template, "<anonymous>", ErrorListener);
        var oldOtherTemplates = context.TemplateLookup;
        context.TemplateLookup = other.ToDictionary(
            t => t.name,
            t => TemplateCompiler.Compile(
                t.template,
                t.name,
                ErrorListener,
                parameters:t.paramNames.Select((name, index) => new FormalArgument(name, index)).ToArray()));
        using var writer = new StringWriter();
        var res = compiled.Execute(writer, context, []);
        context.TemplateLookup = oldOtherTemplates;
        _output.WriteLine("--- begin ---");
        _output.WriteLine(writer.ToString());
        _output.WriteLine("--- end ---");
        _output.WriteLine($"Returned: {res}");
        return writer.ToString() ?? "";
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
