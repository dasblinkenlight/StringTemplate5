using System.Globalization;
using StringTemplate5;
using StringTemplate5.Compiler;
using StringTemplate5.Runtime;

namespace Test_StringTemplate5;

public class AbstractParserTester : IDisposable {

    private readonly ITestOutputHelper _output;

    private readonly CollectingErrorListener _errorListener = new ();

    protected IReadOnlyList<string> Errors => _errorListener.Errors.Select(m => m.Message).ToList();

    protected IReadOnlyList<string> Warnings => _errorListener.Warnings.Select(m => m.Message).ToList();

    protected ITemplateErrorListener ErrorListener => _errorListener;

    private DirectoryInfo? _root;

    protected DirectoryInfo Root => _root ??= Directory.CreateTempSubdirectory("st-test-");

    private TemplateGroup? _auxGroup;

    protected AbstractParserTester(ITestOutputHelper output) {
        _output = output;
        Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
    }

    // A name given more than once gets the list of its values, with the items of lists among them,
    // as the ported tests expect from the repeated Add of ST4
    internal static RuntimeVariables MakeRuntimeVariables(params (string Attr, object? Val)[] attr) {
        var res = new RuntimeVariables();
        foreach (var group in attr.GroupBy(a => a.Attr)) {
            res.Add(group.Key, group.Count() == 1 ? group.Single().Val : group.SelectMany(ItemsOf).ToList());
        }
        return res;
    }

    private static IEnumerable<object?> ItemsOf((string Attr, object? Val) attr) =>
        attr.Val is System.Collections.IList list ? list.Cast<object?>() : [attr.Val];

    internal TemplateRuntimeContext MakeRuntimeContext(
        string? newLine = null,
        CultureInfo? culture = null,
        ITemplateErrorListener? errorListener = null,
        ModelAdaptorLookupDelegate? adaptorLookup = null,
        AttributeRendererLookupDelegate? attributeRendererLookup = null,
        ITemplateGroup? templateGroupForLookup = null,
        ICompiledTemplateLookup? templateLookup = null,
        RuntimeVariables? runtimeVars = null,
        bool noIndent = false,
        int? lineWidth = null,
        OutputResolverDelegate? outputResolver = null
    ) {
        AutoIndentWritingController ctrl = noIndent ?
            new TemplateRuntimeContext.NoIndentWritingController() :
            new AutoIndentWritingController(newLine ?? Environment.NewLine, lineWidth);
        var res = new TemplateRuntimeContext(
            ctrl,
            errorListener ?? _errorListener,
            adaptorLookup: adaptorLookup,
            rendererLookup: attributeRendererLookup,
            templateLookup: templateLookup ??
                (templateGroupForLookup != null ? new TestTemplateLookup(templateGroupForLookup) : null),
            variableLookup: runtimeVars != null ? runtimeVars.TryGetValue : null,
            culture: culture,
            outputResolver: outputResolver);
        return res;
    }

    internal CompiledTemplate CompileTemplate(string template, string name, params string[] parameters) =>
        TemplateCompiler.Compile(template, name, name, _errorListener,
            parameters: parameters.Select((p, i) => new FormalParameter(p, i)).ToArray());

    private CompiledTemplate CompileTemplate(string template, string name, FormalParameter[] parameters) =>
        TemplateCompiler.Compile(template, name, name, _errorListener, parameters: parameters);

    internal CompiledTemplate? CompileTemplateDef(string template) =>
        TemplateGroupReader.ReadTemplate(new StringReader(template), "<str>", _errorListener)?.Template;

    internal TemplateGroup ParseGroup(string content, ITemplateErrorListener? errorListener = null) =>
        TemplateGroupReader.ReadGroup(content, errorListener ?? _errorListener).Group;

    internal void CheckReferences(params TemplateGroup[] groups) =>
        TemplateReferenceChecker.Check(groups, _errorListener);

    internal void CheckReferences(ICompiledTemplateLookup lookup, params TemplateGroup[] groups) =>
        TemplateReferenceChecker.Check(groups, _errorListener, lookup);

    internal TemplateLookupFilesystem MakeFilesystemLookup(string logicalName = "", string prefix = "") =>
        new (Path.Combine(Root.FullName, prefix), _errorListener, logicalName);

    internal TemplateLookupResource MakeResourceLookup(string logicalName = "", string prefix = "") {
        var resourcePrefix = prefix.Length > 0 ?
            $"{GetType().Namespace}.TestResources.{prefix}":
            $"{GetType().Namespace}.TestResources";
        return new (resourcePrefix, _errorListener, logicalName);
    }

    protected void UseAdditionalTemplates(string groupText) =>
        _auxGroup = TemplateGroupReader.ReadGroup(groupText, _errorListener).Group;

    internal string Render(
        string templateText,
        string[] paramNames,
        TemplateRuntimeContext context,
        bool expectErrors = false
    ) {
        var template = CompileTemplate(
            templateText,
            "<anonymous>",
            paramNames.Select((name, index) => new FormalParameter(name, index)).ToArray());
        var group = _auxGroup ?? TemplateGroup.InvariantGroup;
        var templateInfo = new CompiledTemplateInfo(template, group, group);
        return Render(templateInfo, context, expectErrors);
    }

    // Standalone compiled templates are not bound to any group
    internal string Render(CompiledTemplate template, TemplateRuntimeContext context, bool expectErrors = false) =>
        Render(new CompiledTemplateInfo(template, TemplateGroup.InvariantGroup, TemplateGroup.InvariantGroup),
            context, expectErrors);

    internal string Render(ITemplate template, TemplateRuntimeContext context, bool expectErrors = false) {
        var templateInfo = template as CompiledTemplateInfo;
        Assert.NotNull(templateInfo);
        var writer = new StringWriter();
        context.RunTopLevelTemplate(templateInfo, writer);
        var res = writer.ToString();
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

    protected void WriteFile(string fileName, string content) {
        if (Path.IsPathRooted(fileName)) {
            throw new ArgumentException("Expected a non-rooted path", nameof(fileName));
        }
        var fullPath = Path.GetFullPath(Path.Combine(Root.FullName, fileName));
        var absDir = Path.GetDirectoryName(fullPath);
        if (!Directory.Exists(absDir)) {
            Directory.CreateDirectory(absDir!);
        }
        File.WriteAllText(fullPath, content);
    }

    public void Dispose() {
        if (_root != null) {
            Directory.Delete(_root.FullName, recursive: true);
        }
        GC.SuppressFinalize(this);
    }

    // Finds templates by name in a group, as a lookup finds them by their full names
    private class TestTemplateLookup : ICompiledTemplateLookup {
        private readonly TemplateGroup _group;

        public TestTemplateLookup(ITemplateGroup group) {
            _group = (TemplateGroup)group;
        }

        public CompiledTemplateInfo? FindTemplateInfo(string name) => _group.FindTemplateInfo(name);

        public TemplateGroup FindTemplateGroup(string name) =>
            throw new NotImplementedException();

        public TemplateDictionaryInfo FindDictionaryInfo(string name) =>
            throw new NotImplementedException();

    }

}
