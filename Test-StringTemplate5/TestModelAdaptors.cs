using StringTemplate5.Runtime;
using Xunit.Abstractions;

namespace Test_StringTemplate5;

public class TestModelAdaptors : AbstractParserTester {

    public TestModelAdaptors(ITestOutputHelper output) : base(output) {
    }

    private static object GetUserProperty(object? o, object? property, string propertyName) {
        return propertyName switch {
            "id" => ((User?)o)?.id ?? -1,
            "name" => $"<{((User?)o)?.Name}>",
            _ => throw new TemplateNoSuchPropertyException(null, $"User.{propertyName}")
        };
    }

    private static object GetUserPropertyConst(object o, object? property, string propertyName) {
        return propertyName switch {
            "id" => "const id value",
            "name" => "const name value",
            _ => throw new TemplateNoSuchPropertyException(null, $"User.{propertyName}")
        };
    }

    private class SuperUser : User {
        #pragma warning disable CS0414 // Field is assigned but its value is never used
        private readonly int bitmask;
        #pragma warning restore CS0414 // Field is assigned but its value is never used
        public SuperUser(int id, string name) : base(id, name) {
            bitmask = 0x8080;
        }
        public override string Name => $"super {base.Name}";
    }

    [Fact]
    public void TestSimpleAdaptor() {
        const string templates = "foo(x) ::= \"<x.id>: <x.name>\"\n";
        var group = ParseGroup(templates);
        var ctx = MakeRuntimeContext().WithAttributes(("x", new User(100, "parrt")));
        ctx.RegisterModelAdaptor(typeof(User), GetUserProperty);
        var st = group.FindTemplate("foo");
        Assert.NotNull(st);
        const string expected = "100: <parrt>";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestAdaptorAndBadProp() {
        const string templates = "foo(x) ::= \"<x.qqq>\"\n";
        var group = ParseGroup(templates);
        var ctx = MakeRuntimeContext().WithAttributes(("x", new User(100, "parrt")));
        ctx.RegisterModelAdaptor(typeof(User), GetUserProperty);
        var st = group.FindTemplate("foo");
        Assert.NotNull(st);
        var result = Render(st, ctx, expectErrors: true);
        Assert.Equal(string.Empty, result);
        Assert.Equal(["no such property or can't access: User.qqq"], Errors);
    }

    [Fact]
    public void TestAdaptorCoversSubclass() {
        const string templates = "foo(x) ::= \"<x.id>: <x.name>\"\n";
        var group = ParseGroup(templates);
        var ctx = MakeRuntimeContext()
            .WithAttributes(("x", new SuperUser(100, "parrt"))); // create subclass of User
        ctx.RegisterModelAdaptor(typeof(User), GetUserProperty);
        var st = group.FindTemplate("foo");
        Assert.NotNull(st);
        const string expected = "100: <super parrt>";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestWeCanResetAdaptorCacheInvalidatedUponAdaptorReset() {
        const string templates = "foo(x) ::= \"<x.id>: <x.name>\"\n";
        var group = ParseGroup(templates);
        var ctx = MakeRuntimeContext().WithAttributes(("x", new User(100, "parrt")));
        ctx.RegisterModelAdaptor(typeof(User), GetUserProperty);
        Assert.NotNull(ctx.GetModelAdaptor(typeof(User))); // get User, SuperUser into cache
        Assert.NotNull(ctx.GetModelAdaptor(typeof(SuperUser)));
        ctx.RegisterModelAdaptor(typeof(User), GetUserPropertyConst);
        // cache should be reset so we see new adaptor
        var st = group.FindTemplate("foo");
        Assert.NotNull(st);
        const string expected = "const id value: const name value"; // sees UserAdaptorConst
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestSeesMostSpecificAdaptor() {
        const string templates = "foo(x) ::= \"<x.id>: <x.name>\"\n";
        var group = ParseGroup(templates);
        var ctx = MakeRuntimeContext().WithAttributes(("x", new User(100, "parrt")));
        ctx.RegisterModelAdaptor(typeof(User), GetUserProperty);
        ctx.RegisterModelAdaptor(typeof(SuperUser), GetUserPropertyConst); // most specific
        var st = group.FindTemplate("foo");
        Assert.NotNull(st);
        const string expected1 = "100: <parrt>";
        var result = Render(st, ctx);
        Assert.Equal(expected1, result);
        ctx.Remove("x");
        ctx.Add("x", new SuperUser(100, "parrt"));
        const string expected2 = "const id value: const name value"; // sees UserAdaptorConst
        result = Render(st, ctx);
        Assert.Equal(expected2, result);
    }

    [Fact]
    public void TestAccessViaIndexer() {
        var dict = new TestDict();
        const string templates = """
            foo(x) ::= "<x.hello>"
            """;
        var group = ParseGroup(templates);
        var ctx = MakeRuntimeContext().WithAttributes(("x", dict));
        var st = group.FindTemplate("foo");
        Assert.NotNull(st);
        const string expected = "world";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    private sealed class TestDict {
        // ReSharper disable once UnusedMember.Local
        // ReSharper disable once UnusedParameter.Local
        public string this[string _] => "world";
    }

}
