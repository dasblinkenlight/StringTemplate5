using Xunit.Abstractions;

namespace Test_StringTemplate5;

public class TestAggregates : AbstractParserTester {

    public TestAggregates(ITestOutputHelper output) : base(output) {
    }

    [Fact]
    public void TestApplyAnonymousTemplateToAggregateAttribute() {
        const string template = "<items:{it|<it.id>: <it.lastName>, <it.firstName>\n}>";
        // also testing wacky spaces in aggregate spec
        var ctx = MakeRuntimeContext();
        ctx.AddMany("items.{ firstName ,lastName, id }", "Ter", "Parr", 99);
        ctx.AddMany("items.{firstName, lastName ,id}", "Tom", "Burns", 34);
        var expecting =
            "99: Parr, Ter" + Environment.NewLine +
            "34: Burns, Tom" + Environment.NewLine;
        Assert.Equal(expecting, Render(template, ctx));
    }

    private class Decl {
        public Decl(string name, string type) {
            Name = name;
            Type = type;
        }
        public string Name { get; }
        public string Type { get; }
    }

    [Fact]
    public void TestComplicatedIndirectTemplateApplication() {
        const string template = "<variables:{ v | <v.decl:(v.format)()>}; separator=\"\\n\">";
        var ctx = MakeRuntimeContext();
        ctx.AddMany("variables.{ decl,format }", new Decl("i", "int"), "intdecl");
        ctx.AddMany("variables.{decl ,  format}", new Decl("a", "int-array"), "intarray");
        //System.out.println("f='"+f+"'");
        var expecting = "int i = 0;" + Environment.NewLine +
                        "int[] a = null;";
        var result = Render(template, ctx,
            ("intdecl", "int <decl.name> = 0;", ["decl"]),
            ("intarray", "int[] <decl.name> = null;", ["decl"]));
        Assert.Equal(expecting, result);
    }

}
