using StringTemplate5;
using StringTemplate5.Compiler;
using StringTemplate5.Runtime;
// ReSharper disable UnusedMember.Local

namespace Test_StringTemplate5;

public class TestCoreBasics : AbstractParserTester {

    public TestCoreBasics(ITestOutputHelper output) : base(output) {
    }

    [Fact]
    public void TestNullAttr() {
        const string template = "hi <name>!";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("name", null)));
        const string expected = "hi !";
        var result = Render(template, ["name"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestAttr() {
        const string template = "hi <name>!";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("name", "Ter")));
        const string expected = "hi Ter!";
        var result = Render(template, ["name"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestChainAttr() {
        const string template = "<x>:<names>!";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("names", "Ter"), ("names", "Tom"), ("x", 1)));
        const string expected = "1:TerTom!";
        var result = Render(template, ["names", "x"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestMultiAttr() {
        const string template = "hi <name>!";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("name", "Ter"), ("name", "Tom")));
        const string expected = "hi TerTom!";
        var result = Render(template, ["name"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestAttrIsList() {
        const string template = "hi <name>!";
        var vars = MakeRuntimeVariables();
        var names = new List<string> { "Ter", "Tom" };
        vars.Add("name", names);
        vars.Add("name", "Sumana"); // shouldn't alter my version of names list!
        var ctx = MakeRuntimeContext(runtimeVars: vars);
        const string expected =
            "hi TerTomSumana!";  // Template sees 3 names
        var result = Render(template, ["name"], ctx);
        Assert.Equal(expected, result);
        Assert.Equal(2, names.Count); // my names list is still just 2
    }

    [Fact]
    public void TestAttrIsArray() {
        const string template = "hi <name>!";
        var vars = MakeRuntimeVariables();
        var names = new[] { "Ter", "Tom" };
        vars.Add("name", names);
        vars.Add("name", "Sumana"); // shouldn't alter my version of names list!
        var ctx = MakeRuntimeContext(runtimeVars: vars);
        const string expected =
            "hi TerTomSumana!";  // Template sees 3 names
        var result = Render(template, ["name"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestProp() {
        const string template = "<u.id>: <u.name>"; // checks field and method getter
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("u", new User(1, "parrt"))));
        const string expected = "1: parrt";
        var result = Render(template, ["u"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestPropWithNoAttr() {
        const string template = "<foo.a>: <ick>";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(
            ("foo", new Dictionary<string,string> { { "a", "b" } })));
        const string expected = "b: ";
        var result = Render(template, ["foo"], ctx, expectErrors: true);
        Assert.Equal(expected, result);
        Assert.Equal(["attribute ick isn't defined"], Errors);
    }

    [Fact]
    public void TestMapAcrossDictionaryUsesKeys() {
        const string template = "<foo:{f | <i0>=<f>:<foo.(f)>@<i>;}>"; // checks field and method getter
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(
            ("foo", new SortedDictionary<string,string>(StringComparer.Ordinal) { { "a", "b" }, { "c", "d" } })));
        const string expected = "0=a:b@1;1=c:d@2;";
        var result = Render(template, ["foo"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestBooleanISProp() {
        const string template = "<t.isManager>"; // call isManager
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("t", new User(32, "Ter"))));
        const string expected = "true";
        var result = Render(template, ["t"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestBooleanHASProp() {
        const string template = "<t.hasParkingSpot>"; // call hasParkingSpot
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("t", new User(32, "Ter"))));
        const string expected = "true";
        var result = Render(template, ["t"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestStaticMethod() {
        const string template = "<t.StaticMethod>";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("t", new User(32, "Ter"))));
        const string expected = "method_result";
        var result = Render(template, ["t"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestStaticProperty() {
        const string template = "<t.StaticProperty>";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("t", new User(32, "Ter"))));
        const string expected = "property_result";
        var result = Render(template, ["t"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestStaticField() {
        const string template = "<t.StaticField>";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("t", new User(32, "Ter"))));
        const string expected = "field_value";
        var result = Render(template, ["t"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestNullAttrProp() {
        const string template = "<u.id>: <u.name>";
        var ctx = MakeRuntimeContext();
        const string expected = ": ";
        var result = Render(template, ["u"], ctx, expectErrors: true);
        Assert.Equal(expected, result);
        string[] expectedErrors = [
            "no such property or can't access: null.id",
            "no such property or can't access: null.name"];
        Assert.Equal(expectedErrors, Errors);
    }

    [Fact]
    public void TestIndexerMultiArgWithDefaults() {
        const string template = "<u.missing>";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("u", new WithIndexer())));
        var result = Render(template, ["u"], ctx);
        const string expected = "val_missing_123";
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestIndexerMultiArgNoDefaults() {
        const string template = "<u.missing>";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("u", new WithIndexerMissingDefault())));
        var result = Render(template, ["u"], ctx);
        const string expected = "missing";
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestNoSuchProp() {
        const string template = "<u.qqq>";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("u", new User(1, "parrt"))));
        var result = Render(template, ["u"], ctx, expectErrors: true);
        Assert.Equal(string.Empty, result);
        Assert.Equal(["no such property or can't access: Test_StringTemplate5.AbstractParserTester+User.qqq"], Errors);
    }

    [Fact]
    public void TestNullIndirectProp() {
        const string template = "<u.(qqq)>";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("u", new User(1, "parrt")), ("qqq", null)));
        var result = Render(template, ["u", "qqq"], ctx, expectErrors: true);
        Assert.Equal(string.Empty, result);
        Assert.Equal(["no such property or can't access: Test_StringTemplate5.AbstractParserTester+User.null"], Errors);
    }

    [Fact]
    public void TestPropConvertsToString() {
        const string template = "<u.(name)>";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("u", new User(1, "parrt")), ("name", 100)));
        var result = Render(template, ["u", "name"], ctx, expectErrors: true);
        Assert.Equal(string.Empty, result);
        Assert.Equal(["no such property or can't access: Test_StringTemplate5.AbstractParserTester+User.100"], Errors);
    }

    [Fact]
    public void TestInclude() {
        const string template = "Load <box()>;";
        var ctx = MakeRuntimeContext();
        UseAdditionalTemplates("""
            box() ::= <<
            kewl
            daddy
            >>
            """);
        const string expected = """
            Load kewl
            daddy;
            """;
        var result = Render(template, ["box"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestIncludeWithArg() {
        const string template = "Load <box(\"arg\")>;";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("name", "Ter")));
        UseAdditionalTemplates("""
            box(x) ::= "kewl <x> daddy"
            """);
        const string expected = "Load kewl arg daddy;";
        var result = Render(template, ["name"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestIncludeWithArg2() {
        const string template = "Load <box(\"arg\", foo())>;";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("name", "Ter")));
        UseAdditionalTemplates("""
            box(x, y) ::= "kewl <x> <y> daddy"
            foo() ::= "bleach"
            """);
        const string expected = "Load kewl arg bleach daddy;";
        var result = Render(template, ["name"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestIncludeWithEmptySubtemplateArg() {
        const string template = "load <box({})>;";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("name", "Ter")));
        UseAdditionalTemplates("""
            box(x) ::= "kewl <x> daddy"
            """);
        const string expected = "load kewl  daddy;";
        var result = Render(template, ["name"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestIncludeWithNestedArgs() {
        const string template = "Load <box(foo(\"arg\"))>;";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("name", "Ter")));
        UseAdditionalTemplates("""
            box(y) ::= "kewl <y> daddy"
            foo(x) ::= "bleach <x>"
            """);
        const string expected = "Load kewl bleach arg daddy;";
        var result = Render(template, ["name"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestDefineTemplate() {
        const string template = "hi <name>!";
        var ctx = MakeRuntimeContext(
            runtimeVars: MakeRuntimeVariables(("name", "Ter"), ("name", "Tom"), ("name", "Sumana")));
        UseAdditionalTemplates("""
            inc(x) ::= "<x>+1"
            """);
        const string expected = "hi TerTomSumana!";
        var result = Render(template, ["name"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestMap() {
        const string template = "hi <name:inc()>!";
        var ctx = MakeRuntimeContext(
            runtimeVars: MakeRuntimeVariables(("name", "Ter"), ("name", "Tom"), ("name", "Sumana")));
        UseAdditionalTemplates("""
            inc(x) ::= "[<x>]"
            """);
        const string expected = "hi [Ter][Tom][Sumana]!";
        var result = Render(template, ["name"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestIndirectMap() {
        const string template = "<name:(t)()>!";
        var ctx = MakeRuntimeContext(
            runtimeVars: MakeRuntimeVariables(("t", "inc"), ("name", "Ter"), ("name", "Tom"), ("name", "Sumana")));
        UseAdditionalTemplates("""
            inc(x) ::= "[<x>]"
            """);
        const string expected = "[Ter][Tom][Sumana]!";
        var result = Render(template, ["name", "t"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestParallelMap() {
        const string template = "hi <names,phones:{n,p | <n>:<p>;}>";
        var ctx = MakeRuntimeContext(
            runtimeVars: MakeRuntimeVariables(
            ("names", "Ter"), ("names", "Tom"), ("names", "Sumana"),
            ("phones", "x5001"), ("phones", "x5002"), ("phones", "x5003")));
        const string expected = "hi Ter:x5001;Tom:x5002;Sumana:x5003;";
        var result = Render(template, ["names", "phones"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestParallelMapWith3Versus2Elements() {
        const string template = "hi <names,phones:{n,p | <n>:<p>;}>";
        var ctx = MakeRuntimeContext(
            runtimeVars: MakeRuntimeVariables(
            ("names", "Ter"), ("names", "Tom"), ("names", "Sumana"),
            ("phones", "x5001"), ("phones", "x5002")));
        const string expected = "hi Ter:x5001;Tom:x5002;Sumana:;";
        var result = Render(template, ["names", "phones"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestParallelMapThenMap() {
        const string template = "hi <names,phones:{n,p | <n>:<p>;}:bold()>";
        var ctx = MakeRuntimeContext(
            runtimeVars: MakeRuntimeVariables(
            ("names", "Ter"), ("names", "Tom"), ("names", "Sumana"),
            ("phones", "x5001"), ("phones", "x5002")));
        UseAdditionalTemplates("""
            bold(x) ::= "[<x>]"
            """);
        const string expected = "hi [Ter:x5001;][Tom:x5002;][Sumana:;]";
        var result = Render(template, ["names", "phones"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestMapThenParallelMap() {
        const string template = "hi <[names:bold()],phones:{n,p | <n>:<p>;}>";
        var ctx = MakeRuntimeContext(
            runtimeVars: MakeRuntimeVariables(
                ("names", "Ter"), ("names", "Tom"), ("names", "Sumana"),
                ("phones", "x5001"), ("phones", "x5002")));
        UseAdditionalTemplates("""
            bold(x) ::= "[<x>]"
            """);
        const string expected = "hi [Ter]:x5001;[Tom]:x5002;[Sumana]:;";
        var result = Render(template, ["names", "phones"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestMapIndexes() {
        const string template = "<name:{n|<inc(n,i)>}; separator=\", \">";
        // don't count null
        var ctx = MakeRuntimeContext(
            runtimeVars: MakeRuntimeVariables(("name", "Ter"), ("name", "Tom"), ("name", null), ("name", "Sumana")));
        UseAdditionalTemplates("""
            inc(x, i) ::= "<i>:<x>"
            """);
        const string expected = "1:Ter, 2:Tom, 3:Sumana";
        var result = Render(template, ["name", "inc"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestMapIndexes2() {
        const string template = "<name:{n | <i>:<n>}; separator=\", \">";
        // don't count null; still can't apply subtemplate to null value
        var ctx = MakeRuntimeContext(
            runtimeVars: MakeRuntimeVariables(("name", "Ter"), ("name", "Tom"), ("name", null), ("name", "Sumana")));
        const string expected = "1:Ter, 2:Tom, 3:Sumana";
        var result = Render(template, ["name"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestMapSingleValue() {
        const string template = "hi <name:a()>!";
        var ctx = MakeRuntimeContext(
            runtimeVars: MakeRuntimeVariables(("name", "Ter")));
        UseAdditionalTemplates("""
            a(x) ::= "[<x>]"
            """);
        const string expected = "hi [Ter]!";
        var result = Render(template, ["name"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestMapNullValue() {
        const string template = "hi <name:a()>!";
        var ctx = MakeRuntimeContext(
            runtimeVars: MakeRuntimeVariables(("name", null)));
        UseAdditionalTemplates("""
            a(x) ::= "[<x>]"
            """);
        const string expected = "hi !";
        var result = Render(template, ["name"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestMapNullValueInList() {
        const string template = "<name; separator=\", \">";
        // don't print null
        var ctx = MakeRuntimeContext(
            runtimeVars: MakeRuntimeVariables(("name", "Ter"), ("name", "Tom"), ("name", null), ("name", "Sumana")));
        const string expected = "Ter, Tom, Sumana";
        var result = Render(template, ["name"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestRepeatedMap() {
        const string template = "hi <name:a():b()>!";
        var ctx = MakeRuntimeContext(
            runtimeVars: MakeRuntimeVariables(("name", "Ter"), ("name", "Tom"), ("name", "Sumana")));
        UseAdditionalTemplates("""
            a(x) ::= "[<x>]"
            b(x) ::= "(<x>)"
            """);
        const string expected = "hi ([Ter])([Tom])([Sumana])!";
        var result = Render(template, ["name"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestRepeatedMapWithNullValue() {
        const string template = "hi <name:a():b()>!";
        var ctx = MakeRuntimeContext(
            runtimeVars: MakeRuntimeVariables(("name", "Ter"), ("name", null), ("name", "Sumana")));
        UseAdditionalTemplates("""
            a(x) ::= "[<x>]"
            b(x) ::= "(<x>)"
            """);
        const string expected = "hi ([Ter])([Sumana])!";
        var result = Render(template, ["name"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestRepeatedMapWithNullValueAndNullOption() {
        const string template = "hi <name:a():b(); null={x}>!";
        var ctx = MakeRuntimeContext(
            runtimeVars: MakeRuntimeVariables(("name", "Ter"), ("name", null), ("name", "Sumana")));
        UseAdditionalTemplates("""
            a(x) ::= "[<x>]"
            b(x) ::= "(<x>)"
            """);
        const string expected = "hi ([Ter])x([Sumana])!";
        var result = Render(template, ["name"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestRoundRobinMap() {
        const string template = "hi <name:a(),b()>!";
        var ctx = MakeRuntimeContext(
            runtimeVars: MakeRuntimeVariables(("name", "Ter"), ("name", "Tom"), ("name", "Sumana")));
        UseAdditionalTemplates("""
            a(x) ::= "[<x>]"
            b(x) ::= "(<x>)"
            """);
        const string expected = "hi [Ter](Tom)[Sumana]!";
        var result = Render(template, ["name"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestTrueCond() {
        const string template = "<if(name)>works<endif>";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("name", "Ter")));
        const string expected = "works";
        var result = Render(template, ["name"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestTrueCondNonEmptyEnum() {
        const string template = "<if(enum)>works<endif>";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("enum", new [] {""}.Where(_ => true))));
        const string expected = "works";
        var result = Render(template, ["enum"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestFalseCondEmptyEnum() {
        const string template = "<if(enum)>broken<else>works<endif>";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("enum", new [] {""}.Where(_ => false))));
        const string expected = "works";
        var result = Render(template, ["enum"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestEmptyIFTemplate() {
        const string template = "<if(x)>fail<elseif(name)><endif>";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("name", "Ter"),("x", null)));
        var result = Render(template, ["name", "x"], ctx);
        Assert.Equal(string.Empty, result);
    }

    [Fact]
    public void TestCondParens() {
        const string template = "<if(!(x||y)&&!z)>works<endif>";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("x", null), ("y", null), ("z", null)));
        const string expected = "works";
        var result = Render(template, ["x", "y", "z"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestFalseCond() {
        const string template = "<if(name)>works<endif>";
        var ctx = MakeRuntimeContext();
        var result = Render(template, ["name"], ctx);
        Assert.Equal(string.Empty, result);
    }

    [Fact]
    public void TestFalseCond2() {
        const string template = "<if(name)>works<endif>";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("name", null)));
        var result = Render(template, ["name"], ctx);
        Assert.Equal(string.Empty, result);
    }

    [Fact]
    public void TestElseIf2() {
        const string template =
            "<if(x)>fail1<elseif(y)>fail2<elseif(z)>works<else>fail3<endif>";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("z", "blort"), ("x", null), ("y", null)));
        const string expected = "works";
        var result = Render(template, ["x", "y", "z"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestElseIf3() {
        const string template =
            "<if(x)><elseif(y)><elseif(z)>works<else><endif>";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("z", "blort"), ("x", null), ("y", null)));
        const string expected = "works";
        var result = Render(template, ["x", "y", "z"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestNotTrueCond() {
        const string template = "<if(!name)>works<endif>";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("name", "Ter")));
        var result = Render(template, ["name"], ctx);
        Assert.Equal(string.Empty, result);
    }

    [Fact]
    public void TestNotFalseCond() {
        const string template = "<if(!name)>works<endif>";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("name", null)));
        const string expected = "works";
        var result = Render(template, ["name"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestParensInConditional() {
        const string template = "<if((a||b)&&(c||d))>works<endif>";
        var ctx = MakeRuntimeContext(
            runtimeVars: MakeRuntimeVariables(("a", true), ("b", true), ("c", true), ("d", true)));
        const string expected = "works";
        var result = Render(template, ["a", "b", "c", "d"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestParensInConditional2() {
        const string template = "<if((!a||b)&&!(c||d))>broken<else>works<endif>";
        var ctx = MakeRuntimeContext(
            runtimeVars: MakeRuntimeVariables(("a", true), ("b", true), ("c", true), ("d", true)));
        const string expected = "works";
        var result = Render(template, ["a", "b", "c", "d"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestTrueConditionalConst() {
        const string template = "<if(true)>works<endif>";
        var ctx = MakeRuntimeContext();
        const string expected = "works";
        var result = Render(template, ["name"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestFalseConditionalConst() {
        const string template = "<if(false)>fail<else>works<endif>";
        var ctx = MakeRuntimeContext();
        const string expected = "works";
        var result = Render(template, ["name"], ctx);
        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData("<true>", "true")]
    [InlineData("<false>", "false")]
    [InlineData("<(true || false)>", "true")]
    [InlineData("<[true, false]>", "truefalse")]
    [InlineData("<true:{b | <b>!}>", "true!")]
    [InlineData("<[\"a\", \"b\"]; separator=true>", "atrueb")]
    public void TestBooleanValueOutsideConditional(string template, string expected) {
        var ctx = MakeRuntimeContext();
        var result = Render(template, [], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestTrueCondWithElse() {
        const string template = "<if(name)>works<else>fail<endif>";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("name", "Ter")));
        const string expected = "works";
        var result = Render(template, ["name"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestFalseCondWithElse() {
        const string template = "<if(name)>fail<else>works<endif>";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("name", null)));
        const string expected = "works";
        var result = Render(template, ["name"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestElseIf() {
        const string template = "<if(name)>fail<elseif(id)>works<else>fail<endif>";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("id", "2DF3DF")));
        const string expected = "works";
        var result = Render(template, ["name", "id"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestElseIfNoElseAllFalse() {
        const string template = "<if(name)>fail<elseif(id)>fail<endif>";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("name", null), ("id", null)));
        var result = Render(template, ["name", "id"], ctx);
        Assert.Equal(string.Empty, result);
    }

    [Fact]
    public void TestElseIfAllExprFalse() {
        const string template = "<if(name)>fail<elseif(id)>fail<else>works<endif>";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("name", null), ("id", null)));
        const string expected = "works";
        var result = Render(template, ["name", "id"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestOr() {
        const string template = "<if(name||notThere)>works<else>fail<endif>";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("name", "Ter")));
        const string expected = "works";
        var result = Render(template, ["name"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestMapConditionAndEscapeInside() {
        const string template = @"<if(m.name)>works \\<endif>";
        IDictionary<string,string> m = new Dictionary<string,string> {
            ["name"] = "Ter"
        };
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("m", m)));
        const string expected= "works \\";
        var result = Render(template, ["m"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestAnd() {
        const string template = "<if(name&&notThere)>fail<else>works<endif>";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("name", "Ter")));
        const string expected= "works";
        var result = Render(template, ["name"], ctx, expectErrors: true);
        Assert.Equal(expected, result);
        Assert.Equal(["attribute notThere isn't defined"], Errors);
    }

    [Fact]
    public void TestAndWithFalseLeftSkipsRight() {
        // notThere would report an error if it were evaluated
        const string template = "<if(id&&notThere)>fail<else>works<endif>";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("id", null)));
        const string expected = "works";
        var result = Render(template, ["id"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestOrWithFalseLeftEvaluatesRight() {
        const string template = "<if(id||notThere)>fail<else>works<endif>";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("id", null)));
        const string expected = "works";
        var result = Render(template, ["id"], ctx, expectErrors: true);
        Assert.Equal(expected, result);
        Assert.Equal(["attribute notThere isn't defined"], Errors);
    }

    [Fact]
    public void TestAndNot() {
        const string template = "<if(name&&!notThere)>works<else>fail<endif>";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("name", "Ter")));
        const string expected= "works";
        var result = Render(template, ["name"], ctx, expectErrors: true);
        Assert.Equal(expected, result);
        Assert.Equal(["attribute notThere isn't defined"], Errors);
    }

    [Fact]
    public void TestCharLiterals() {
        var ctx = MakeRuntimeContext("\n"); // force \n as newline
        var result = Render("Foo <\\n><\\n><\\t> bar\n", [], ctx);
        const string expected1 = "Foo \n\n\t bar\n";  // expect \n in output
        Assert.Equal(expected1, result);
        ctx = MakeRuntimeContext("\n");
        result = Render($@"Foo <\n><\t> bar{Environment.NewLine}", [], ctx);
        const string expected2 = "Foo \n\t bar\n";    // expect \n in output
        Assert.Equal(expected2, result);
        ctx = MakeRuntimeContext("\n");
        result = Render(@"Foo<\ >bar<\n>", [], ctx);
        const string expected3 = "Foo bar\n"; // forced \n
        Assert.Equal(expected3, result);
    }

    [Fact]
    public void TestUnicodeLiterals() {
        var ctx = MakeRuntimeContext();
        var result = Render("Foo <\\uFEA5><\\n><\\u00C2> bar\n", [], ctx);
        var expected1 = $"Foo \ufea5{Environment.NewLine}\u00C2 bar{Environment.NewLine}";
        Assert.Equal(expected1, result);
        ctx = MakeRuntimeContext();
        result = Render($@"Foo <\uFEA5><\n><\u00C2> bar{Environment.NewLine}", [], ctx);
        var expected2 = $"Foo \ufea5{Environment.NewLine}\u00C2 bar{Environment.NewLine}";
        Assert.Equal(expected2, result);
        ctx = MakeRuntimeContext();
        result = Render("Foo<\\ >bar<\\n>", [], ctx);
        var expected3 = $"Foo bar{Environment.NewLine}";
        Assert.Equal(expected3, result);
    }

    [Fact]
    public void TestSubtemplateExpr() {
        const string template = "<{name\n}>";
        var ctx = MakeRuntimeContext();
        var expected = $"name{Environment.NewLine}";
        var result = Render(template, [], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestSeparator() {
        const string template = "<names:{n | case <n>}; separator=\", \">";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("names", "Ter"), ("names", "Tom")));
        const string expected = "case Ter, case Tom";
        var result = Render(template, ["names"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestSeparatorInList() {
        const string template = "<names:{n | case <n>}; separator=\", \">";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("names", new List<string> { "Ter", "Tom" })));
        const string expected = "case Ter, case Tom";
        var result = Render(template, ["names"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestSeparatorInList2() {
        const string template = "<names:{n | case <n>}; separator=\", \">";
        var ctx = MakeRuntimeContext(
            runtimeVars: MakeRuntimeVariables(("names", "Ter"), ("names", new List<string>(["Tom", "Sriram"]))));
        const string expected = "case Ter, case Tom, case Sriram";
        var result = Render(template, ["names"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestSeparatorInArray() {
        const string template = "<names:{n | case <n>}; separator=\", \">";
        var ctx = MakeRuntimeContext(
            runtimeVars: MakeRuntimeVariables(("names", new[] { "Ter", "Tom" })));
        const string expected = "case Ter, case Tom";
        var result = Render(template, ["names"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestSeparatorInArray2() {
        const string template = "<names:{n | case <n>}; separator=\", \">";
        var ctx = MakeRuntimeContext(
            runtimeVars: MakeRuntimeVariables( ("names", "Ter"), ("names", new[] { "Tom", "Sriram" })));
        const string expected = "case Ter, case Tom, case Sriram";
        var result = Render(template, ["names"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestSeparatorInPrimitiveArray() {
        const string template = "<names:{n | case <n>}; separator=\", \">";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("names", new[] { 0, 1 })));
        const string expected = "case 0, case 1";
        var result = Render(template, ["names"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestSeparatorInPrimitiveArray2() {
        const string template = "<names:{n | case <n>}; separator=\", \">";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("names", 0), ("names", new[] { 1, 2 })));
        const string expected = "case 0, case 1, case 2";
        var result = Render(template, ["names"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestSimpleSubtemplate() {
        const string template = "<names:{xyz}; separator=\", \">";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("names", 0), ("names", new[] { 1, 2 })));
        const string expected = "xyz, xyz, xyz";
        var result = Render(template, ["names"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestArrayOfTemplates() {
        const string template = "<foo>!";
        var t = new [] {
            CompileTemplate("hi", "hi"),
            CompileTemplate("mom", "mom")
        };
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("foo", t)));
        const string expected = "himom!";
        var result = Render(template, [], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestArrayOfTemplatesInTemplate() {
        const string template = "<foo>!";
        var t = new [] {
            CompileTemplate("hi", "hi"),
            CompileTemplate("mom", "mom")
        };
        var vars = MakeRuntimeVariables(("foo", t));
        var ctx = MakeRuntimeContext(runtimeVars:vars);
        var st = CompileTemplate(template, "foo");
        vars.Add("x", st);
        const string expected = "himom!";
        var result = Render("<x>", [], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestListOfTemplates() {
        const string template = "<foo>!";
        var t = new List<CompiledTemplate> {
            CompileTemplate("hi", "hi"),
            CompileTemplate("mom", "mom")
        };
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("foo", t)));
        const string expected = "himom!";
        var result = Render(template, [], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestListOfTemplatesInTemplate() {
        const string template = "<foo>!";
        var t = new List<CompiledTemplate> {
            CompileTemplate("hi", "hi"),
            CompileTemplate("mom", "mom")
        };
        var vars = MakeRuntimeVariables(("foo", t));
        var ctx = MakeRuntimeContext(runtimeVars: vars);
        var st = CompileTemplate(template, "foo");
        vars.Add("x", st);
        const string expected = "himom!";
        var result = Render("<x>", [], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestDefaultErrorListener() {
        const string template = "<if(notThere)>fail<else>works<endif>";
        var ctx = MakeRuntimeContext(errorListener: new DefaultTemplateErrorListener());
        const string expected= "works";
        var result = Render(template, ["name"], ctx, expectErrors: true);
        Assert.Equal(expected, result);
        // with DefaultTemplateErrorListener runtime errors are ignored
        Assert.Equal([], Errors);
    }

    [Fact]
    public void TestInvalidZipGroupError() {
        const string template = "<x,y>";
        var ctx = MakeRuntimeContext();
        Render(template, ["x", "y"], ctx, expectErrors: true);
        Assert.Equal(
            ["<anonymous> 0:4: extraneous input '>' expecting {COLON, COMMA}",
            "<anonymous> 0:3: Zip group of 2 elements needs to be mapped to a template group with 2 parameters"],
            Errors);
    }

    [Fact]
    public void TestInconsistentFormalParametersInRotationGroup() {
        const string templates = """
            main() ::= <<
            <["a", "b", "c"],["x", "y", "z"]:foo(),bar()>
            >>
            foo(x,y) ::= "FOO:<x><y>"
            bar(x) ::= "BAR:<x>"
            """;
        var group = ParseGroup(templates);
        Assert.True(group.TryGetTemplate("main", out var st));
        var ctx = MakeRuntimeContext();
        Render(st, ctx, expectErrors: true);
        Assert.Equal(["all templates in rotation group must have the same number of formal parameters; got [2, 1]"], Errors);
    }

    [Fact]
    public void TestNamedFormalParameterMismatchInRotationGroup() {
        const string templates = """
            main() ::= <<
            <["a", "b", "c"],["x", "y", "z"]:foo(),bar()>
            >>
            foo(x) ::= "FOO:<x><y>"
            bar(x) ::= "BAR:<x>"
            """;
        var group = ParseGroup(templates);
        Assert.True(group.TryGetTemplate("main", out var st));
        var ctx = MakeRuntimeContext();
        Render(st, ctx, expectErrors: true);
        Assert.Equal(["template has 1 declared parameter(s) but mapped across 2 value(s)"], Errors);
    }

    [Fact]
    public void TestAnonymousFormalParameterMismatchInRotationGroup() {
        const string template = """
            main() ::= <<
            <["a", "b", "c"],["x", "y", "z"],["p","q","r"]:{x|<x>},{y|<y>}>
            >>
            """;
        var st = CompileTemplateDef(template);
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext();
        Render(st, ctx, expectErrors: true);
        Assert.Equal(["anonymous template has 1 declared parameter(s) but mapped across 3 value(s)"], Errors);
    }

    [Fact]
    public void TestStackOverflow() {
        const string templates = """
            foo() ::= "<bar()>"
            bar() ::= "<foo()>"
            """;
        var group = ParseGroup(templates);
        Assert.True(group.TryGetTemplate("foo", out var st));
        var ctx = MakeRuntimeContext();
        // 150 templates can run inside one another; the 151st ends the render, which reports it once
        var result = Render(st, ctx, expectErrors: true);
        Assert.Equal(string.Empty, result);
        var expectedMessage = $"Template stack overflow: root-frame foo {string.Join(" ", Enumerable.Repeat("bar foo", 75))}";
        Assert.Equal([expectedMessage], Errors);
    }

    private sealed class WithIndexer {
        // An indexer with defaults on all parameters except the initial one will be discovered and used
        public object this[string key, int x = 123] => $"val_{key}_{x}";
    }

    private sealed class WithIndexerMissingDefault {
        // An indexer with missing defaults will cause run-time error
        public object this[string key, int x] => $"val_{key}{x}";
        public const string missing = "missing";
    }

    // A controller whose output fails, as a writer to a closed file or a full disk would
    private sealed class FailingWritingController : ITemplateWritingController {
        public string NewLine => "\n";
        public int CurrentIndex => 0;
        public int LineWidth { get; set; } = ITemplateWritingController.NoWrapLineWidth;
        public void PushIndentation(string indent) { }
        public void PopIndentation() { }
        public void BeginIgnoringIndentation() { }
        public void EndIgnoringIndentation() { }
        public void PushAnchorPoint() { }
        public void PopAnchorPoint() { }
        public int Write(TextWriter writer, string str, string? wrap = null) => throw new IOException("write failed");
        public int WriteWrap(TextWriter writer, string? wrap) => throw new IOException("write failed");
        public int WriteSeparator(TextWriter writer, string str) => throw new IOException("write failed");
        public ITemplateWritingController Clone() => this;
    }

    [Fact]
    public void TestWriteErrorIsReported() {
        var template = CompileTemplate("<x>", "t");
        var ctx = MakeRuntimeContext(
            runtimeVars: MakeRuntimeVariables(("x", "v")),
            controller: new FailingWritingController());
        Assert.Equal("", Render(template, ctx, expectErrors: true));
        Assert.Equal(["error writing output caused by"], Errors);
    }

    [Fact]
    public void TestDefaultErrorListenerIgnoresErrors() {
        var listener = new DefaultTemplateErrorListener();
        var msg = new GenericTemplateMessage(TemplateErrorType.WriteIoError, null, []);
        listener.CompileTimeError(msg);
        listener.RuntimeError(msg);
        listener.IOError(msg);
        listener.Warning(msg);
    }

}
