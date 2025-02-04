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
        Assert.Equal(expecting, Render(template, ["items"], ctx));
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
        var ctx = MakeRuntimeContext().WithTemplates(
            ("intdecl", "int <decl.name> = 0;", ["decl"]),
            ("intarray", "int[] <decl.name> = null;", ["decl"]));
        ctx.AddMany("variables.{ decl,format }", new Decl("i", "int"), "intdecl");
        ctx.AddMany("variables.{decl ,  format}", new Decl("a", "int-array"), "intarray");
        const string expecting = """ 
            int i = 0;
            int[] a = null;
            """;
        var result = Render(template, ["variables"], ctx);
        Assert.Equal(expecting, result);
    }

    [Fact]
    public void TestAddManyErrors() {
        var ctx = MakeRuntimeContext();
        Assert.Throws<ArgumentException>(() => ctx.AddMany("x.{y,z}")); // no values
        Assert.Throws<ArgumentException>(() => ctx.AddMany("x{y,z}", 1, 2)); // no dot
        Assert.Throws<ArgumentException>(() => ctx.AddMany("x.y,z}", 1, 2)); // no opening brace
        Assert.Throws<ArgumentException>(() => ctx.AddMany("x.{y,z", 1, 2)); // no closing brace
        Assert.Throws<ArgumentException>(() => ctx.AddMany("x.{ }", 1, 2)); // empty prop list
        Assert.Throws<ArgumentException>(() => ctx.AddMany("x.{,}", 1, 2)); // empty props
        Assert.Throws<ArgumentException>(() => ctx.AddMany("x.{y}", 1, 2)); // number of attributes and values mismatch
    }

}
