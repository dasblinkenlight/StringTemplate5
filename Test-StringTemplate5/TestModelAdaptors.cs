using StringTemplate5;
using StringTemplate5.Runtime;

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
    public void TestGroupDictionaryWithCustomAdaptors() {
        // custom adaptor registries start from the default adaptors, which must cover group dictionaries
        const string templates = """
            d ::= ["k":"v"]
            foo() ::= "<d.k>"
            """;
        var group = ParseGroup(templates);
        var adaptors = BuiltinModelAdaptors.DefaultAdaptors;
        adaptors.Add(typeof(User), GetUserProperty);
        var ctx = MakeRuntimeContext(adaptorLookup: adaptors.TryGetValue);
        Assert.True(group.TryGetTemplate("foo", out var st));
        Assert.Equal("v", Render(st, ctx));
    }

    [Fact]
    public void TestSimpleAdaptor() {
        const string templates = "foo(x) ::= \"<x.id>: <x.name>\"\n";
        var group = ParseGroup(templates);
        var adaptors = BuiltinModelAdaptors.DefaultAdaptors;
        adaptors.Add(typeof(User), GetUserProperty);
        var ctx = MakeRuntimeContext(
            adaptorLookup: adaptors.TryGetValue,
            runtimeVars: MakeRuntimeVariables(("x", new User(100, "parrt"))));
        Assert.True(group.TryGetTemplate("foo", out var st));
        const string expected = "100: <parrt>";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestAdaptorAndBadProp() {
        const string templates = "foo(x) ::= \"<x.qqq>\"\n";
        var group = ParseGroup(templates);
        var adaptors = BuiltinModelAdaptors.DefaultAdaptors;
        adaptors.Add(typeof(User), GetUserProperty);
        var ctx = MakeRuntimeContext(
            adaptorLookup: adaptors.TryGetValue,
            runtimeVars: MakeRuntimeVariables(("x", new User(100, "parrt"))));
        Assert.True(group.TryGetTemplate("foo", out var st));
        var result = Render(st, ctx, expectErrors: true);
        Assert.Equal(string.Empty, result);
        Assert.Equal(["no such property or can't access: User.qqq"], Errors);
    }

    [Fact]
    public void TestAdaptorCoversSubclass() {
        const string templates = "foo(x) ::= \"<x.id>: <x.name>\"\n";
        var group = ParseGroup(templates);
        var adaptors = BuiltinModelAdaptors.DefaultAdaptors;
        adaptors.Add(typeof(User), GetUserProperty);
        var ctx = MakeRuntimeContext(
            adaptorLookup: adaptors.TryGetValue,
            runtimeVars: MakeRuntimeVariables(
            ("x", new SuperUser(100, "parrt")))); // create subclass of User
        Assert.True(group.TryGetTemplate("foo", out var st));
        const string expected = "100: <super parrt>";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestWeCanResetAdaptorCacheInvalidatedUponAdaptorReset() {
        const string templates = "foo(x) ::= \"<x.id>: <x.name>\"\n";
        var group = ParseGroup(templates);
        var adaptors = BuiltinModelAdaptors.DefaultAdaptors;
        adaptors[typeof(User)] = GetUserProperty;
        adaptors[typeof(User)] = GetUserPropertyConst;
        var ctx = MakeRuntimeContext(
            adaptorLookup: adaptors.TryGetValue,
            runtimeVars: MakeRuntimeVariables(("x", new User(100, "parrt"))));
        // cache should be reset so we see new adaptor
        Assert.True(group.TryGetTemplate("foo", out var st));
        const string expected = "const id value: const name value"; // sees UserAdaptorConst
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestSeesMostSpecificAdaptor() {
        const string templates = "foo(x) ::= \"<x.id>: <x.name>\"\n";
        var group = ParseGroup(templates);
        var vars = MakeRuntimeVariables(("x", new User(100, "parrt")));
        var adaptors = BuiltinModelAdaptors.DefaultAdaptors;
        adaptors.Add(typeof(User), GetUserProperty);
        adaptors.Add(typeof(SuperUser), GetUserPropertyConst); // most specific
        var ctx = MakeRuntimeContext(adaptorLookup: adaptors.TryGetValue, runtimeVars: vars);
        Assert.True(group.TryGetTemplate("foo", out var st));
        const string expected1 = "100: <parrt>";
        var result = Render(st, ctx);
        Assert.Equal(expected1, result);
        vars.Remove("x");
        vars.Add("x", new SuperUser(100, "parrt"));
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
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("x", dict)));
        Assert.True(group.TryGetTemplate("foo", out var st));
        const string expected = "world";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestRemovedModelAdaptor() {
        const string templates = "foo(x) ::= \"<x.name>\"";
        var group = ParseGroup(templates);
        var adaptors = BuiltinModelAdaptors.DefaultAdaptors;
        adaptors.Remove(typeof(object));
        var ctx = MakeRuntimeContext(
            adaptorLookup: adaptors.TryGetValue,
            runtimeVars: MakeRuntimeVariables(("x", new User(1, ""))));
        Assert.True(group.TryGetTemplate("foo", out var st));
        var result = Render(st, ctx);
        Assert.Equal(string.Empty, result);
    }

    private sealed class TestDict {
        // ReSharper disable once UnusedMember.Local
        // ReSharper disable once UnusedParameter.Local
        public string this[string _] => "world";
    }

}
