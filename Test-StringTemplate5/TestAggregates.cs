// ReSharper disable NotAccessedPositionalProperty.Local
namespace Test_StringTemplate5;

// The properties of the items a template gets: records and anonymous types for data known in the code,
// dictionaries for data whose shape is known only at run time
public class TestAggregates : AbstractParserTester {

    public TestAggregates(ITestOutputHelper output) : base(output) {
    }

    [Fact]
    public void TestApplyAnonymousTemplateToAggregateAttribute() {
        const string template = "<items:{it|<it.id>: <it.lastName>, <it.firstName>\n}>";
        var vars = MakeRuntimeVariables(("items", new[] {
            new { firstName = "Ter", lastName = "Parr", id = 99 },
            new { firstName = "Tom", lastName = "Burns", id = 34 }
        }));
        var ctx = MakeRuntimeContext(runtimeVars: vars);
        var expecting =
            "99: Parr, Ter" + Environment.NewLine +
            "34: Burns, Tom" + Environment.NewLine;
        Assert.Equal(expecting, Render(template, ["items"], ctx));
    }

    [Fact]
    public void TestApplyAnonymousTemplateToDictionaries() {
        // the columns of a file whose header is read at run time
        const string template = "<rows:{r|<r.id>: <r.(\"last name\")>\n}>";
        string[] header = ["id", "last name"];
        string[][] rows = [["99", "Parr"], ["34", "Burns"]];
        var vars = MakeRuntimeVariables(("rows",
            rows.Select(row => header.Zip(row).ToDictionary(c => c.First, c => c.Second)).ToList()));
        var ctx = MakeRuntimeContext(runtimeVars: vars);
        var expecting =
            "99: Parr" + Environment.NewLine +
            "34: Burns" + Environment.NewLine;
        Assert.Equal(expecting, Render(template, ["rows"], ctx));
    }

    private sealed record Decl(string Name, string Type);

    [Fact]
    public void TestComplicatedIndirectTemplateApplication() {
        const string template = "<variables:{ v | <v.decl:(v.format)()>}; separator=\"\\n\">";
        var vars = MakeRuntimeVariables(("variables", new[] {
            new { decl = new Decl("i", "int"), format = "intdecl" },
            new { decl = new Decl("a", "int-array"), format = "intarray" }
        }));
        var ctx = MakeRuntimeContext(runtimeVars: vars);
        UseAdditionalTemplates("""
            intdecl(decl) ::= "int <decl.name> = 0;"
            intarray(decl) ::= "int[] <decl.name> = null;"
            """);
        const string expecting = """ 
            int i = 0;
            int[] a = null;
            """;
        var result = Render(template, ["variables"], ctx);
        Assert.Equal(expecting, result);
    }

}
