using System.Globalization;
using StringTemplate5;
using StringTemplate5.Compiler;
using StringTemplate5.Runtime;
using Xunit.Abstractions;

namespace Test_StringTemplate5;

public class AbstractParserTester {

    protected readonly ITestOutputHelper _output;

    private readonly BufferedErrorListener _errorListener = new ();

    protected IList<string> Errors => _errorListener.Errors;

    protected AbstractParserTester(ITestOutputHelper output) {
        _output = output;
        Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
    }

    internal TemplateRuntimeContext MakeRuntimeContext(
        string? newLine = null,
        CultureInfo? culture = null,
        ITemplateErrorListener? errorListener = null,
        bool noIndent = false,
        int? lineWidth = null) {
        var ctrl = noIndent ?
            new TemplateRuntimeContext.NoIndentWritingController() :
            new AutoIndentWritingController(newLine ?? Environment.NewLine, lineWidth);
        var res = new TemplateRuntimeContext(ctrl, errorListener  ?? _errorListener, culture);
        return res;
    }

    internal CompiledTemplate CompileTemplate(string template, string name, params string[] parameters) =>
        TemplateCompiler.Compile(template, name, name, _errorListener,
            parameters: parameters.Select((p, i) => new FormalParameter(p, i)).ToArray());

    private CompiledTemplate CompileTemplate(string template, string name, FormalParameter[] parameters) =>
        TemplateCompiler.Compile(template, name, name, _errorListener, parameters: parameters);

    protected ITemplateGroup ParseGroup(string name, string content, ITemplateErrorListener? errorListener = null) {
        using var reader = new StringReader(content);
        return TemplateGroupReader.ReadGroup(string.Empty, reader, name, errorListener ?? _errorListener);
    }

    protected string Render(
        string template,
        string[] paramNames,
        TemplateRuntimeContext context,
        bool expectErrors = false
    ) => Render(
        CompileTemplate(
            template,
            "<anonymous>",
            paramNames.Select((name, index) => new FormalParameter(name, index)).ToArray()),
        context,
        expectErrors);

    protected string Render(ITemplate template, TemplateRuntimeContext context, bool expectErrors = false) {
        var compiledTemplate = template as CompiledTemplate;
        Assert.NotNull(compiledTemplate);
        var res = context.RunTopLevelTemplate(compiledTemplate);
        _output.WriteLine("--- begin ---");
        _output.WriteLine(res);
        _output.WriteLine("--- end ---");
        if (!expectErrors) {
            Assert.Empty(Errors);
        }
        return res;
    }

   // ReSharper disable UnusedMember.Global
    protected class User {
        public readonly int id;
        // ReSharper disable once MemberCanBeProtected.Global
        public readonly string name;
        public static string StaticField = "field_value";

        public User(int id, string name) {
            this.id = id;
            this.name = name;
        }

        public bool IsManager => true;
        public bool HasParkingSpot => true;
        public virtual string Name => name;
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
