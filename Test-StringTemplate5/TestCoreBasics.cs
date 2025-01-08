using Xunit.Abstractions;

namespace Test_StringTemplate5;

public class TestCoreBasics : AbstractParserTester {

    public TestCoreBasics(ITestOutputHelper output) : base(output) {
    }

    [Fact]
    public void TestNullAttr() {
        const string template = "hi <name>!";
        var ctx = MakeRuntimeContext();
        ctx.Add("name", null);
        const string expected = "hi !";
        var result = Render(template, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestAttr() {
        const string template = "hi <name>!";
        var ctx = MakeRuntimeContext();
        ctx.Add("name", "Ter");
        const string expected = "hi Ter!";
        var result = Render(template, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestChainAttr() {
        const string template = "<x>:<names>!";
        var ctx = MakeRuntimeContext();
        ctx
            .Add("names", "Ter")
            .Add("names", "Tom")
            .Add("x", 1);
        const string expected = "1:TerTom!";
        var result = Render(template, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestMultiAttr() {
        const string template = "hi <name>!";
        var ctx = MakeRuntimeContext();
        ctx.Add("name", "Ter");
        ctx.Add("name", "Tom");
        const string expected = "hi TerTom!";
        var result = Render(template, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestAttrIsList() {
        const string template = "hi <name>!";
        var ctx = MakeRuntimeContext();
        var names = new List<string>() { "Ter", "Tom" };
        ctx.Add("name", names);
        ctx.Add("name", "Sumana"); // shouldn't alter my version of names list!
        const string expected =
            "hi TerTomSumana!";  // Template sees 3 names
        var result = Render(template, ctx);
        Assert.Equal(expected, result);
        Assert.Equal(2, names.Count); // my names list is still just 2
    }

    [Fact]
    public void TestAttrIsArray() {
        const string template = "hi <name>!";
        var ctx = MakeRuntimeContext();
        var names = new[] { "Ter", "Tom" };
        ctx.Add("name", names);
        ctx.Add("name", "Sumana"); // shouldn't alter my version of names list!
        const string expected =
            "hi TerTomSumana!";  // Template sees 3 names
        var result = Render(template, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestProp() {
        const string template = "<u.id>: <u.name>"; // checks field and method getter
        var ctx = MakeRuntimeContext();
        ctx.Add("u", new User(1, "parrt"));
        const string expected = "1: parrt";
        var result = Render(template, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestPropWithNoAttr() {
        const string template = "<foo.a>: <ick>";
        var ctx = MakeRuntimeContext();
        ctx.Add("foo", new Dictionary<string,string> { { "a", "b" } });
        const string expected = "b: ";
        var result = Render(template, ctx, expectErrors: true);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestMapAcrossDictionaryUsesKeys() {
        const string template = "<foo:{f | <i0>=<f>:<foo.(f)>@<i>;}>"; // checks field and method getter
        var ctx = MakeRuntimeContext();
        ctx.Add("foo", new SortedDictionary<string,string> { { "a", "b" }, { "c", "d" } });
        const string expected = "0=a:b@1;1=c:d@2;";
        var result = Render(template, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestBooleanISProp() {
        const string template = "<t.isManager>"; // call isManager
        var ctx = MakeRuntimeContext();
        ctx.Add("t", new User(32, "Ter"));
        const string expected = "true";
        var result = Render(template, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestBooleanHASProp() {
        const string template = "<t.hasParkingSpot>"; // call hasParkingSpot
        var ctx = MakeRuntimeContext();
        ctx.Add("t", new User(32, "Ter"));
        const string expected = "true";
        var result = Render(template, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestStaticMethod() {
        const string template = "<t.StaticMethod>";
        var ctx = MakeRuntimeContext();
        ctx.Add("t", new User(32, "Ter"));
        const string expected = "method_result";
        var result = Render(template, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestStaticProperty() {
        const string template = "<t.StaticProperty>";
        var ctx = MakeRuntimeContext();
        ctx.Add("t", new User(32, "Ter"));
        const string expected = "property_result";
        var result = Render(template, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestStaticField() {
        const string template = "<t.StaticField>";
        var ctx = MakeRuntimeContext();
        ctx.Add("t", new User(32, "Ter"));
        const string expected = "field_value";
        var result = Render(template, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestNullAttrProp() {
        const string template = "<u.id>: <u.name>";
        var ctx = MakeRuntimeContext();
        const string expected = ": ";
        var result = Render(template, ctx, expectErrors: true);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestNoSuchProp() {
        var ctx = MakeRuntimeContext();
        const string template = "<u.qqq>";
        ctx.Add("u", new User(1, "parrt"));
        var result = Render(template, ctx, expectErrors: true);
        Assert.Equal(string.Empty, result);
        var msg = ErrorListener.Errors.First();
        Assert.Equal("no such property or can't access: User.qqq", msg);
    }

    [Fact]
    public void TestNullIndirectProp() {
        var ctx = MakeRuntimeContext();
        const string template = "<u.(qqq)>";
        ctx.Add("u", new User(1, "parrt"));
        ctx.Add("qqq", null);
        var result = Render(template, ctx, expectErrors: true);
        Assert.Equal(string.Empty, result);
        var msg = ErrorListener.Errors.First();
        Assert.Equal("no such property or can't access: User.null", msg);
    }

    [Fact]
    public void TestPropConvertsToString() {
        var ctx = MakeRuntimeContext();
        const string template = "<u.(name)>";
        ctx.Add("u", new User(1, "parrt"));
        ctx.Add("name", 100);
        var result = Render(template, ctx, expectErrors: true);
        Assert.Equal(string.Empty, result);
        var msg = ErrorListener.Errors.First();
        Assert.Equal("no such property or can't access: User.100", msg);
    }

    [Fact]
    public void TestInclude() {
        const string template = "Load <box()>;";
        var ctx = MakeRuntimeContext();
        var expected = $"Load kewl{Environment.NewLine}daddy;";
        var result = Render(template, ctx, ("box", "kewl\ndaddy", []));
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestIncludeWithArg() {
        const string template = "Load <box(\"arg\")>;";
        var ctx = MakeRuntimeContext();
        ctx.Add("name", "Ter");
        const string expected = "Load kewl arg daddy;";
        var result = Render(template, ctx, ("box", "kewl <x> daddy", ["x"]));
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestIncludeWithArg2() {
        const string template = "Load <box(\"arg\", foo())>;";
        var ctx = MakeRuntimeContext();
        ctx.Add("name", "Ter");
        const string expected = "Load kewl arg bleach daddy;";
        var result = Render(template, ctx,
            ("box", "kewl <x> <y> daddy", ["x", "y"]),
            ("foo", "bleach", []));
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestIncludeWithEmptySubtemplateArg() {
        const string template = "load <box({})>;";
        var ctx = MakeRuntimeContext();
        ctx.Add("name", "Ter");
        const string expected = "load kewl  daddy;";
        var result = Render(template, ctx,
            ("box", "kewl <x> daddy", ["x"]));
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestIncludeWithNestedArgs() {
        const string template = "Load <box(foo(\"arg\"))>;";
        var ctx = MakeRuntimeContext();
        ctx.Add("name", "Ter");
        const string expected = "Load kewl bleach arg daddy;";
        var result = Render(template, ctx,
            ("box", "kewl <y> daddy", ["y"]),
            ("foo", "bleach <x>", ["x"]));
        Assert.Equal(expected, result);
    }


    [Fact]
    public void TestDefineTemplate() {
        const string template = "hi <name>!";
        var ctx = MakeRuntimeContext();
        ctx.Add("name", "Ter");
        ctx.Add("name", "Tom");
        ctx.Add("name", "Sumana");
        const string expected = "hi TerTomSumana!";
        var result = Render(template, ctx, ("inc", "<x>+1", ["x"]));
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestMap() {
        const string template = "hi <name:inc()>!";
        var ctx = MakeRuntimeContext();
        ctx.Add("name", "Ter");
        ctx.Add("name", "Tom");
        ctx.Add("name", "Sumana");
        const string expected = "hi [Ter][Tom][Sumana]!";
        var result = Render(template, ctx, ("inc", "[<x>]", ["x"]));
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestIndirectMap() {
        const string template = "<name:(t)()>!";
        var ctx = MakeRuntimeContext();
        ctx.Add("t", "inc");
        ctx.Add("name", "Ter");
        ctx.Add("name", "Tom");
        ctx.Add("name", "Sumana");
        const string expected = "[Ter][Tom][Sumana]!";
        var result = Render(template, ctx, ("inc", "[<x>]", ["x"]));
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestParallelMap() {
        const string template = "hi <names,phones:{n,p | <n>:<p>;}>";
        var ctx = MakeRuntimeContext();
        ctx.Add("names", "Ter");
        ctx.Add("names", "Tom");
        ctx.Add("names", "Sumana");
        ctx.Add("phones", "x5001");
        ctx.Add("phones", "x5002");
        ctx.Add("phones", "x5003");
        const string expected = "hi Ter:x5001;Tom:x5002;Sumana:x5003;";
        var result = Render(template, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestParallelMapWith3Versus2Elements() {
        const string template = "hi <names,phones:{n,p | <n>:<p>;}>";
        var ctx = MakeRuntimeContext();
        ctx.Add("names", "Ter");
        ctx.Add("names", "Tom");
        ctx.Add("names", "Sumana");
        ctx.Add("phones", "x5001");
        ctx.Add("phones", "x5002");
        const string expected = "hi Ter:x5001;Tom:x5002;Sumana:;";
        var result = Render(template, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestParallelMapThenMap() {
        const string template = "hi <names,phones:{n,p | <n>:<p>;}:bold()>";
        var ctx = MakeRuntimeContext();
        ctx.Add("names", "Ter");
        ctx.Add("names", "Tom");
        ctx.Add("names", "Sumana");
        ctx.Add("phones", "x5001");
        ctx.Add("phones", "x5002");
        const string expected = "hi [Ter:x5001;][Tom:x5002;][Sumana:;]";
        var result = Render(template, ctx, ("bold", "[<x>]", ["x"]));
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestMapThenParallelMap() {
        const string template = "hi <[names:bold()],phones:{n,p | <n>:<p>;}>";
        var ctx = MakeRuntimeContext();
        ctx.Add("names", "Ter");
        ctx.Add("names", "Tom");
        ctx.Add("names", "Sumana");
        ctx.Add("phones", "x5001");
        ctx.Add("phones", "x5002");
        const string expected = "hi [Ter]:x5001;[Tom]:x5002;[Sumana]:;";
        var result = Render(template, ctx, ("bold", "[<x>]", ["x"]));
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestMapIndexes() {
        const string template = "<name:{n|<inc(n,i)>}; separator=\", \">";
        var ctx = MakeRuntimeContext();
        ctx.Add("name", "Ter");
        ctx.Add("name", "Tom");
        ctx.Add("name", null); // don't count this one
        ctx.Add("name", "Sumana");
        const string expected = "1:Ter, 2:Tom, 3:Sumana";
        var result = Render(template, ctx, ("inc", "<i>:<x>", ["x", "i"]));
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestMapIndexes2() {
        const string template = "<name:{n | <i>:<n>}; separator=\", \">";
        var ctx = MakeRuntimeContext();
        ctx.Add("name", "Ter");
        ctx.Add("name", "Tom");
        ctx.Add("name", null); // don't count this one. still can't apply subtemplate to null value
        ctx.Add("name", "Sumana");
        const string expected = "1:Ter, 2:Tom, 3:Sumana";
        var result = Render(template, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestMapSingleValue() {
        const string template = "hi <name:a()>!";
        var ctx = MakeRuntimeContext();
        ctx.Add("name", "Ter");
        const string expected = "hi [Ter]!";
        var result = Render(template, ctx, ("a", "[<x>]", ["x"]));
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestMapNullValue() {
        const string template = "hi <name:a()>!";
        var ctx = MakeRuntimeContext();
        ctx.Add("name", null);
        const string expected = "hi !";
        var result = Render(template, ctx, ("a", "[<x>]", ["x"]));
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestMapNullValueInList() {
        const string template = "<name; separator=\", \">";
        var ctx = MakeRuntimeContext();
        ctx.Add("name", "Ter");
        ctx.Add("name", "Tom");
        ctx.Add("name", null); // don't print this one
        ctx.Add("name", "Sumana");
        const string expected = "Ter, Tom, Sumana";
        var result = Render(template, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestRepeatedMap() {
        const string template = "hi <name:a():b()>!";
        var ctx = MakeRuntimeContext();
        ctx.Add("name", "Ter");
        ctx.Add("name", "Tom");
        ctx.Add("name", "Sumana");
        const string expected = "hi ([Ter])([Tom])([Sumana])!";
        var result = Render(template, ctx,
            ("a", "[<x>]", ["x"]),
            ("b", "(<x>)", ["x"]));
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestRepeatedMapWithNullValue() {
        const string template = "hi <name:a():b()>!";
        var ctx = MakeRuntimeContext();
        ctx.Add("name", "Ter");
        ctx.Add("name", null);
        ctx.Add("name", "Sumana");
        const string expected = "hi ([Ter])([Sumana])!";
        var result = Render(template, ctx,
            ("a", "[<x>]", ["x"]),
            ("b", "(<x>)", ["x"]));
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestRepeatedMapWithNullValueAndNullOption() {
        const string template = "hi <name:a():b(); null={x}>!";
        var ctx = MakeRuntimeContext();
        ctx.Add("name", "Ter");
        ctx.Add("name", null);
        ctx.Add("name", "Sumana");
        const string expected = "hi ([Ter])x([Sumana])!";
        var result = Render(template, ctx,
            ("a", "[<x>]", ["x"]),
            ("b", "(<x>)", ["x"]));
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestRoundRobinMap() {
        const string template = "hi <name:a(),b()>!";
        var ctx = MakeRuntimeContext();
        ctx.Add("name", "Ter");
        ctx.Add("name", "Tom");
        ctx.Add("name", "Sumana");
        const string expected = "hi [Ter](Tom)[Sumana]!";
        var result = Render(template, ctx,
            ("a", "[<x>]", ["x"]),
            ("b", "(<x>)", ["x"]));
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestTrueCond() {
        const string template = "<if(name)>works<endif>";
        var ctx = MakeRuntimeContext();
        ctx.Add("name", "Ter");
        const string expected = "works";
        var result = Render(template, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestEmptyIFTemplate() {
        const string template = "<if(x)>fail<elseif(name)><endif>";
        var ctx = MakeRuntimeContext();
        ctx.Add("name", "Ter");
        ctx.Add("x", null);
        var result = Render(template, ctx);
        Assert.Equal(string.Empty, result);
    }

    [Fact]
    public void TestCondParens() {
        const string template = "<if(!(x||y)&&!z)>works<endif>";
        var ctx = MakeRuntimeContext();
        ctx.Add("x", null);
        ctx.Add("y", null);
        ctx.Add("z", null);
        const string expected = "works";
        var result = Render(template, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestFalseCond() {
        const string template = "<if(name)>works<endif>";
        var ctx = MakeRuntimeContext();
        var result = Render(template, ctx, expectErrors: true);
        Assert.Equal(string.Empty, result);
        Assert.Equal(["attribute name isn't defined"], ErrorListener.Errors);
    }

    [Fact]
    public void TestFalseCond2() {
        const string template = "<if(name)>works<endif>";
        var ctx = MakeRuntimeContext();
        ctx.Add("name", null);
        var result = Render(template, ctx);
        Assert.Equal(string.Empty, result);
    }

    [Fact]
    public void TestElseIf2() {
        const string template =
            "<if(x)>fail1<elseif(y)>fail2<elseif(z)>works<else>fail3<endif>";
        var ctx = MakeRuntimeContext();
        ctx.Add("z", "blort");
        ctx.Add("x", null);
        ctx.Add("y", null);
        const string expected = "works";
        var result = Render(template, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestElseIf3() {
        const string template =
            "<if(x)><elseif(y)><elseif(z)>works<else><endif>";
        var ctx = MakeRuntimeContext();
        ctx.Add("z", "blort");
        ctx.Add("x", null);
        ctx.Add("y", null);
        const string expected = "works";
        var result = Render(template, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestNotTrueCond() {
        const string template = "<if(!name)>works<endif>";
        var ctx = MakeRuntimeContext();
        ctx.Add("name", "Ter");
        var result = Render(template, ctx);
        Assert.Equal(string.Empty, result);
    }

    [Fact]
    public void TestNotFalseCond() {
        const string template = "<if(!name)>works<endif>";
        var ctx = MakeRuntimeContext();
        ctx.Add("name", null);
        const string expected = "works";
        var result = Render(template, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestParensInConditional() {
        const string template = "<if((a||b)&&(c||d))>works<endif>";
        var ctx = MakeRuntimeContext();
        ctx.Add("a", true);
        ctx.Add("b", true);
        ctx.Add("c", true);
        ctx.Add("d", true);
        const string expected = "works";
        var result = Render(template, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestParensInConditional2() {
        const string template = "<if((!a||b)&&!(c||d))>broken<else>works<endif>";
        var ctx = MakeRuntimeContext();
        ctx.Add("a", true);
        ctx.Add("b", true);
        ctx.Add("c", true);
        ctx.Add("d", true);
        const string expected = "works";
        var result = Render(template, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestTrueCondWithElse() {
        const string template = "<if(name)>works<else>fail<endif>";
        var ctx = MakeRuntimeContext();
        ctx.Add("name", "Ter");
        const string expected = "works";
        var result = Render(template, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestFalseCondWithElse() {
        const string template = "<if(name)>fail<else>works<endif>";
        var ctx = MakeRuntimeContext();
        ctx.Add("name", null);
        const string expected = "works";
        var result = Render(template, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestElseIf() {
        const string template = "<if(name)>fail<elseif(id)>works<else>fail<endif>";
        var ctx = MakeRuntimeContext();
        ctx.Add("id", "2DF3DF");
        const string expected = "works";
        var result = Render(template, ctx, expectErrors: true);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestElseIfNoElseAllFalse() {
        const string template = "<if(name)>fail<elseif(id)>fail<endif>";
        var ctx = MakeRuntimeContext();
        ctx.Add("name", null);
        ctx.Add("id", null);
        var result = Render(template, ctx);
        Assert.Equal(string.Empty, result);
    }

    [Fact]
    public void TestElseIfAllExprFalse() {
        const string template = "<if(name)>fail<elseif(id)>fail<else>works<endif>";
        var ctx = MakeRuntimeContext();
        ctx.Add("name", null);
        ctx.Add("id", null);
        const string expected = "works";
        var result = Render(template, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestOr() {
        const string template = "<if(name||notThere)>works<else>fail<endif>";
        var ctx = MakeRuntimeContext();
        ctx.Add("name", "Ter");
        const string expected = "works";
        var result = Render(template, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestMapConditionAndEscapeInside() {
        const string template = @"<if(m.name)>works \\<endif>";
        var ctx = MakeRuntimeContext();
        IDictionary<string, string> m = new Dictionary<string, string>();
        m["name"] = "Ter";
        ctx.Add("m", m);
        const string expected= "works \\";
        var result = Render(template, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestAnd() {
        const string template = "<if(name&&notThere)>fail<else>works<endif>";
        var ctx = MakeRuntimeContext();
        ctx.Add("name", "Ter");
        const string expected= "works";
        var result = Render(template, ctx, expectErrors: true);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestAndNot() {
        const string template = "<if(name&&!notThere)>works<else>fail<endif>";
        var ctx = MakeRuntimeContext();
        ctx.Add("name", "Ter");
        const string expected= "works";
        var result = Render(template, ctx, expectErrors: true);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestCharLiterals() {
        var ctx = MakeRuntimeContext("\n"); // force \n as newline
        var result = Render("Foo <\\n><\\n><\\t> bar\n", ctx);
        const string expected1 = "Foo \n\n\t bar\n";  // expect \n in output
        Assert.Equal(expected1, result);
        ctx = MakeRuntimeContext("\n");
        result = Render($@"Foo <\n><\t> bar{Environment.NewLine}", ctx);
        const string expected2 = "Foo \n\t bar\n";    // expect \n in output
        Assert.Equal(expected2, result);
        ctx = MakeRuntimeContext("\n");
        result = Render(@"Foo<\ >bar<\n>", ctx);
        const string expected3 = "Foo bar\n"; // forced \n
        Assert.Equal(expected3, result);
    }

    [Fact]
    public void TestUnicodeLiterals() {
        var ctx = MakeRuntimeContext();
        var result = Render("Foo <\\uFEA5><\\n><\\u00C2> bar\n", ctx);
        var expected1 = $"Foo \ufea5{Environment.NewLine}\u00C2 bar{Environment.NewLine}";
        Assert.Equal(expected1, result);
        ctx = MakeRuntimeContext();
        result = Render($@"Foo <\uFEA5><\n><\u00C2> bar{Environment.NewLine}", ctx);
        var expected2 = $"Foo \ufea5{Environment.NewLine}\u00C2 bar{Environment.NewLine}";
        Assert.Equal(expected2, result);
        ctx = MakeRuntimeContext();
        result = Render("Foo<\\ >bar<\\n>", ctx);
        var expected3 = $"Foo bar{Environment.NewLine}";
        Assert.Equal(expected3, result);
    }

    [Fact]
    public void TestSubtemplateExpr() {
        const string template = "<{name\n}>";
        var ctx = MakeRuntimeContext();
        var expected = $"name{Environment.NewLine}";
        var result = Render(template, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestSeparator() {
        const string template = "<names:{n | case <n>}; separator=\", \">";
        var ctx = MakeRuntimeContext();
        ctx.Add("names", "Ter");
        ctx.Add("names", "Tom");
        const string expected = "case Ter, case Tom";
        var result = Render(template, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestSeparatorInList() {
        const string template = "<names:{n | case <n>}; separator=\", \">";
        var ctx = MakeRuntimeContext();
        ctx.Add("names", new List<string>() { "Ter", "Tom" });
        const string expected = "case Ter, case Tom";
        var result = Render(template, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestSeparatorInList2() {
        const string template = "<names:{n | case <n>}; separator=\", \">";
        var ctx = MakeRuntimeContext();
        ctx.Add("names", "Ter");
        ctx.Add("names", new List<string>(["Tom", "Sriram"]));
        const string expected = "case Ter, case Tom, case Sriram";
        var result = Render(template, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestSeparatorInArray() {
        const string template = "<names:{n | case <n>}; separator=\", \">";
        var ctx = MakeRuntimeContext();
        ctx.Add("names", new[] { "Ter", "Tom" });
        const string expected = "case Ter, case Tom";
        var result = Render(template, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestSeparatorInArray2() {
        const string template = "<names:{n | case <n>}; separator=\", \">";
        var ctx = MakeRuntimeContext();
        ctx.Add("names", "Ter");
        ctx.Add("names", new[] { "Tom", "Sriram" });
        const string expected = "case Ter, case Tom, case Sriram";
        var result = Render(template, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestSeparatorInPrimitiveArray() {
        const string template = "<names:{n | case <n>}; separator=\", \">";
        var ctx = MakeRuntimeContext();
        ctx.Add("names", new[] { 0, 1 });
        const string expected = "case 0, case 1";
        var result = Render(template, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestSeparatorInPrimitiveArray2() {
        const string template = "<names:{n | case <n>}; separator=\", \">";
        var ctx = MakeRuntimeContext();
        ctx.Add("names", 0);
        ctx.Add("names", new[] { 1, 2 });
        const string expected = "case 0, case 1, case 2";
        var result = Render(template, ctx);
        Assert.Equal(expected, result);
    }

}
