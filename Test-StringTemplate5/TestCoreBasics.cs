using Xunit.Abstractions;

namespace Test_StringTemplate5;

public class TestCoreBasics : AbstractParserTester {

    public TestCoreBasics(ITestOutputHelper output) : base(output) {
    }

    [Fact]
    public void TestNullAttr() {
        const string template = "hi <name>!";
        var ctx = MakeRuntimeContext();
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

#if false
    [Fact]
    public void TestSetUnknownAttr() {
        const string templates =
            "t() ::= <<hi <name>!>>\n";
        WriteFile(TmpDir, "t.stg", templates);
        var group = _templateFactory.CreateTemplateGroupFile(Path.Combine(TmpDir, "t.stg")).Build();
        var st = group.FindTemplate("t");
        string result = null;
        try {
            ctx.Add("name", "Ter");
        } catch (ArgumentException iae) {
            result = iae.Message;
        }
        const string expected = "no such attribute: name";
        Assert.Equal(expected, result);
    }
#endif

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
        ctx.Add("foo", new Dictionary<string, string>() { { "a", "b" } });
        const string expected = "b: ";
        var result = Render(template, ctx);
        Assert.Equal(expected, result);
    }

#if false
    [Fact]
    public void TestMapAcrossDictionaryUsesKeys() {
        const string template = "<foo:{f | <f>}>"; // checks field and method getter
        var ctx = MakeRuntimeContext();
        ctx.Add("foo", new SortedDictionary<string,string> { { "a", "b" }, { "c", "d" } });
        const string expected = "ac";
        var result = Render(template, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestSTProp() {
        const string template = "<t.x>"; // get x attr of template t
        var ctx = MakeRuntimeContext();
        var t = _templateFactory.CreateTemplate("<x>");
        t.Add("x", "Ter");
        ctx.Add("t", t);
        const string expected = "Ter";
        var result = Render(template, ctx);
        Assert.Equal(expected, result);
    }
#endif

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
        var result = Render(template, ctx);
        Assert.Equal(expected, result);
    }
#if false
    [Fact]
    public void TestNoSuchProp() {
        var errors = new ErrorBufferAllErrors();
        const string template = "<u.qqq>";
        var group = _templateFactory.CreateTemplateGroup().WithErrorListener(errors).Build();
        var st = _templateFactory.CreateTemplateImplicit(template, group);
        ctx.Add("u", new User(1, "parrt"));
        var result = Render(template, ctx);
        Assert.Equal(string.Empty, result);
        var msg = (TemplateRuntimeMessage)errors.Errors[0];
        var e = (TemplateNoSuchPropertyException)msg.Cause;
        Assert.Equal("Antlr4.Test.StringTemplate.BaseTest+User.qqq", e.PropertyName);
    }

    [Fact]
    public void TestNullIndirectProp() {
        var errors = new ErrorBufferAllErrors();
        var group = _templateFactory.CreateTemplateGroup().WithErrorListener(errors).Build();
        const string template = "<u.(qqq)>";
        var st = _templateFactory.CreateTemplateImplicit(template, group);
        ctx.Add("u", new User(1, "parrt"));
        ctx.Add("qqq", null);
        var result = Render(template, ctx);
        Assert.Equal(string.Empty, result);
        var msg = (TemplateRuntimeMessage)errors.Errors[0];
        var e = (TemplateNoSuchPropertyException)msg.Cause;
        Assert.Equal("Antlr4.Test.StringTemplate.BaseTest+User.null", e.PropertyName);
    }

    [Fact]
    public void TestPropConvertsToString() {
        var errors = new ErrorBufferAllErrors();
        var group = _templateFactory.CreateTemplateGroup().WithErrorListener(errors).Build();
        const string template = "<u.(name)>";
        var st = _templateFactory.CreateTemplateImplicit(template, group);
        ctx.Add("u", new User(1, "parrt"));
        ctx.Add("name", 100);
        var result = Render(template, ctx);
        Assert.Equal(string.Empty, result);
        var msg = (TemplateRuntimeMessage)errors.Errors[0];
        var e = (TemplateNoSuchPropertyException)msg.Cause;
        Assert.Equal("Antlr4.Test.StringTemplate.BaseTest+User.100", e.PropertyName);
    }

    [Fact]
    public void TestInclude() {
        const string template = "Load <box()>;";
        var ctx = MakeRuntimeContext();
        st.GetNativeGroup().DefineTemplate("box", "kewl\ndaddy");
        var expected = $"Load kewl{newline}daddy;";
        var result = Render(template, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestIncludeWithArg() {
        const string template = "Load <box(\"arg\")>;";
        var ctx = MakeRuntimeContext();
        st.GetNativeGroup().DefineTemplate("box", "kewl <x> daddy", ["x"]);
        TestContext.WriteLine(st.GetNativeRepresentation());
        ctx.Add("name", "Ter");
        const string expected = "Load kewl arg daddy;";
        var result = Render(template, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestIncludeWithArg2() {
        const string template = "Load <box(\"arg\", foo())>;";
        var ctx = MakeRuntimeContext();
        st.GetNativeGroup().DefineTemplate("box", "kewl <x> <y> daddy", ["x", "y"]);
        st.GetNativeGroup().DefineTemplate("foo", "blech");
        ctx.Add("name", "Ter");
        const string expected = "Load kewl arg blech daddy;";
        var result = Render(template, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestIncludeWithEmptySubtemplateArg() {
        const string template = "load <box({})>;";
        var ctx = MakeRuntimeContext();
        st.GetNativeGroup().DefineTemplate("box", "kewl <x> daddy", ["x"]);
        TestContext.WriteLine(st.GetNativeRepresentation());
        ctx.Add("name", "Ter");
        const string expected = "load kewl  daddy;";
        var result = Render(template, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestIncludeWithNestedArgs() {
        const string template = "Load <box(foo(\"arg\"))>;";
        var ctx = MakeRuntimeContext();
        st.GetNativeGroup().DefineTemplate("box", "kewl <y> daddy", ["y"]);
        st.GetNativeGroup().DefineTemplate("foo", "blech <x>", ["x"]);
        ctx.Add("name", "Ter");
        const string expected = "Load kewl blech arg daddy;";
        var result = Render(template, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestPassThru() {
        const string templates =
            "a(x,y) ::= \"<b(...)>\"\n" +
            "b(x,y) ::= \"<x><y>\"\n";
        var group = _templateFactory.CreateTemplateGroupString(templates).Build();
        var a = group.FindTemplate("a");
        a.Add("x", "x");
        a.Add("y", "y");
        const string expected = "xy";
        var result = a.Render();
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestPassThruWithDefaultValue() {
        const string templates =
            "a(x,y) ::= \"<b(...)>\"\n" + // should not set y when it sees "no value" from above
            "b(x,y={99}) ::= \"<x><y>\"\n";
        var group = _templateFactory.CreateTemplateGroupString(templates).Build();
        var a = group.FindTemplate("a");
        a.Add("x", "x");
        const string expected = "x99";
        var result = a.Render();
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestPassThruWithDefaultValueThatLacksDefinitionAbove() {
        const string templates =
            "a(x) ::= \"<b(...)>\"\n" + // should not set y when it sees "no definition" from above
            "b(x,y={99}) ::= \"<x><y>\"\n";
        var group = _templateFactory.CreateTemplateGroupString(templates).Build();
        var a = group.FindTemplate("a");
        a.Add("x", "x");
        const string expected = "x99";
        var result = a.Render();
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestPassThruPartialArgs() {
        const string templates =
            "a(x,y) ::= \"<b(y={99},...)>\"\n" +
            "b(x,y) ::= \"<x><y>\"\n";
        var group = _templateFactory.CreateTemplateGroupString(templates).Build();
        var a = group.FindTemplate("a");
        a.Add("x", "x");
        a.Add("y", "y");
        const string expected= "x99";
        var result = a.Render();
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestPassThruNoMissingArgs() {
        const string templates =
            "a(x,y) ::= \"<b(y={99},x={1},...)>\"\n" +
            "b(x,y) ::= \"<x><y>\"\n";
        var group = _templateFactory.CreateTemplateGroupString(templates).Build();
        var a = group.FindTemplate("a");
        a.Add("x", "x");
        a.Add("y", "y");
        const string expected = "199";
        var result = a.Render();
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestDefineTemplate() {
        var group = _templateFactory.CreateTemplateGroup().Build();
        group.DefineTemplate("inc", "<x>+1", ["x"]);
        group.DefineTemplate("test", "hi <name>!", ["name"]);
        var st = group.FindTemplate("test");
        ctx.Add("name", "Ter");
        ctx.Add("name", "Tom");
        ctx.Add("name", "Sumana");
        const string expected = "hi TerTomSumana!";
        var result = Render(template, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestMap() {
        var group = _templateFactory.CreateTemplateGroup().Build();
        group.DefineTemplate("inc", "[<x>]", ["x"]);
        group.DefineTemplate("test", "hi <name:inc()>!", ["name"]);
        var st = group.FindTemplate("test");
        ctx.Add("name", "Ter");
        ctx.Add("name", "Tom");
        ctx.Add("name", "Sumana");
        const string expected = "hi [Ter][Tom][Sumana]!";
        var result = Render(template, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestIndirectMap() {
        var group = _templateFactory.CreateTemplateGroup().Build();
        group.DefineTemplate("inc", "[<x>]", ["x"]);
        group.DefineTemplate("test", "<name:(t)()>!", ["t", "name"]);
        var st = group.FindTemplate("test");
        ctx.Add("t", "inc");
        ctx.Add("name", "Ter");
        ctx.Add("name", "Tom");
        ctx.Add("name", "Sumana");
        const string expected = "[Ter][Tom][Sumana]!";
        var result = Render(template, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestMapWithExprAsTemplateName() {
        const string templates =
            "d ::= [\"foo\":\"bold\"]\n" +
            "test(name) ::= \"<name:(d.foo)()>\"\n" +
            "bold(x) ::= <<*<x>*>>\n";
        WriteFile(TmpDir, "t.stg", templates);
        var group = _templateFactory.CreateTemplateGroupFile(Path.Combine(TmpDir, "t.stg")).Build();
        var st = group.FindTemplate("test");
        ctx.Add("name", "Ter");
        ctx.Add("name", "Tom");
        ctx.Add("name", "Sumana");
        const string expected = "*Ter**Tom**Sumana*";
        var result = Render(template, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestParallelMap() {
        var group = _templateFactory.CreateTemplateGroup().Build();
        group.DefineTemplate("test", "hi <names,phones:{n,p | <n>:<p>;}>", ["names", "phones"]);
        var st = group.FindTemplate("test");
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
        var group = _templateFactory.CreateTemplateGroup().Build();
        group.DefineTemplate("test", "hi <names,phones:{n,p | <n>:<p>;}>", ["names", "phones"]);
        var st = group.FindTemplate("test");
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
        var group = _templateFactory.CreateTemplateGroup().Build();
        group.DefineTemplate("bold", "[<x>]", ["x"]);
        group.DefineTemplate("test", "hi <names,phones:{n,p | <n>:<p>;}:bold()>", ["names", "phones"]);
        var st = group.FindTemplate("test");
        ctx.Add("names", "Ter");
        ctx.Add("names", "Tom");
        ctx.Add("names", "Sumana");
        ctx.Add("phones", "x5001");
        ctx.Add("phones", "x5002");
        const string expected = "hi [Ter:x5001;][Tom:x5002;][Sumana:;]";
        var result = Render(template, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestMapThenParallelMap() {
        var group = _templateFactory.CreateTemplateGroup().Build();
        group.DefineTemplate("bold", "[<x>]", ["x"]);
        group.DefineTemplate("test", "hi <[names:bold()],phones:{n,p | <n>:<p>;}>", ["names", "phones"]);
        var st = group.FindTemplate("test");
        ctx.Add("names", "Ter");
        ctx.Add("names", "Tom");
        ctx.Add("names", "Sumana");
        ctx.Add("phones", "x5001");
        ctx.Add("phones", "x5002");
        const string expected = "hi [Ter]:x5001;[Tom]:x5002;[Sumana]:;";
        var result = Render(template, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestMapIndexes() {
        var group = _templateFactory.CreateTemplateGroup().Build();
        group.DefineTemplate("inc", "<i>:<x>", ["x", "i"]);
        group.DefineTemplate("test", "<name:{n|<inc(n,i)>}; separator=\", \">", ["name"]);
        var st = group.FindTemplate("test");
        ctx.Add("name", "Ter");
        ctx.Add("name", "Tom");
        ctx.Add("name", null); // don't count this one
        ctx.Add("name", "Sumana");
        const string expected = "1:Ter, 2:Tom, 3:Sumana";
        var result = Render(template, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestMapIndexes2() {
        var group = _templateFactory.CreateTemplateGroup().Build();
        group.DefineTemplate("test", "<name:{n | <i>:<n>}; separator=\", \">", ["name"]);
        var st = group.FindTemplate("test");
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
        var group = _templateFactory.CreateTemplateGroup().Build();
        group.DefineTemplate("a", "[<x>]", ["x"]);
        group.DefineTemplate("test", "hi <name:a()>!", ["name"]);
        var st = group.FindTemplate("test");
        ctx.Add("name", "Ter");
        const string expected = "hi [Ter]!";
        var result = Render(template, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestMapNullValue() {
        var group = _templateFactory.CreateTemplateGroup().Build();
        group.DefineTemplate("a", "[<x>]", ["x"]);
        group.DefineTemplate("test", "hi <name:a()>!", ["name"]);
        var st = group.FindTemplate("test");
        const string expected = "hi !";
        var result = Render(template, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestMapNullValueInList() {
        var group = _templateFactory.CreateTemplateGroup().Build();
        group.DefineTemplate("test", "<name; separator=\", \">", ["name"]);
        var st = group.FindTemplate("test");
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
        var group = _templateFactory.CreateTemplateGroup().Build();
        group.DefineTemplate("a", "[<x>]", ["x"]);
        group.DefineTemplate("b", "(<x>)", ["x"]);
        group.DefineTemplate("test", "hi <name:a():b()>!", ["name"]);
        var st = group.FindTemplate("test");
        ctx.Add("name", "Ter");
        ctx.Add("name", "Tom");
        ctx.Add("name", "Sumana");
        const string expected = "hi ([Ter])([Tom])([Sumana])!";
        var result = Render(template, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestRepeatedMapWithNullValue() {
        var group = _templateFactory.CreateTemplateGroup().Build();
        group.DefineTemplate("a", "[<x>]", ["x"]);
        group.DefineTemplate("b", "(<x>)", ["x"]);
        group.DefineTemplate("test", "hi <name:a():b()>!", ["name"]);
        var st = group.FindTemplate("test");
        ctx.Add("name", "Ter");
        ctx.Add("name", null);
        ctx.Add("name", "Sumana");
        const string expected = "hi ([Ter])([Sumana])!";
        var result = Render(template, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestRepeatedMapWithNullValueAndNullOption() {
        var group = _templateFactory.CreateTemplateGroup().Build();
        group.DefineTemplate("a", "[<x>]", ["x"]);
        group.DefineTemplate("b", "(<x>)", ["x"]);
        group.DefineTemplate("test", "hi <name:a():b(); null={x}>!", ["name"]);
        var st = group.FindTemplate("test");
        ctx.Add("name", "Ter");
        ctx.Add("name", null);
        ctx.Add("name", "Sumana");
        const string expected = "hi ([Ter])x([Sumana])!";
        var result = Render(template, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestRoundRobinMap() {
        var group = _templateFactory.CreateTemplateGroup().Build();
        group.DefineTemplate("a", "[<x>]", ["x"]);
        group.DefineTemplate("b", "(<x>)", ["x"]);
        group.DefineTemplate("test", "hi <name:a(),b()>!", ["name"]);
        var st = group.FindTemplate("test");
        ctx.Add("name", "Ter");
        ctx.Add("name", "Tom");
        ctx.Add("name", "Sumana");
        const string expected = "hi [Ter](Tom)[Sumana]!";
        var result = Render(template, ctx);
        Assert.Equal(expected, result);
    }
#endif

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
        var result = Render(template, ctx);
        Assert.Equal(string.Empty, result);
    }

    [Fact]
    public void TestCondParens() {
        const string template = "<if(!(x||y)&&!z)>works<endif>";
        var ctx = MakeRuntimeContext();
        const string expected = "works";
        var result = Render(template, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestFalseCond() {
        const string template = "<if(name)>works<endif>";
        var ctx = MakeRuntimeContext();
        var result = Render(template, ctx);
        Assert.Equal(string.Empty, result);
    }

    [Fact]
    public void TestFalseCond2() {
        const string template = "<if(name)>works<endif>";
        var ctx = MakeRuntimeContext();
        ctx.Add("name", null);
        var result = Render(template, ctx);
        Assert.Equal(string.Empty, result);
    }

#if false
    [Fact]
    public void TestFalseCondWithFormalArgs() {
        // insert of indent instr was not working; ok now
        var dir = TmpDir;
        const string groupFile =
            "a(scope) ::= <<\n" +
            "foo\n" +
            "    <if(scope)>oops<endif>\n" +
            "bar\n" +
            ">>\n";
        WriteFile(dir, "group.stg", groupFile);
        var group = _templateFactory.CreateTemplateGroupFile(dir + "/group.stg").Build();
        var st = group.FindTemplate("a");
        TestContext.WriteLine(st.GetCompiledTemplate().ToString());
        var expected = $"foo{newline}bar";
        var result = Render(template, ctx);
        Assert.Equal(expected, result);
    }
#endif

    [Fact]
    public void TestElseIf2() {
        const string template =
            "<if(x)>fail1<elseif(y)>fail2<elseif(z)>works<else>fail3<endif>";
        var ctx = MakeRuntimeContext();
        ctx.Add("z", "blort");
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
        var result = Render(template, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestElseIfNoElseAllFalse() {
        const string template = "<if(name)>fail<elseif(id)>fail<endif>";
        var ctx = MakeRuntimeContext();
        var result = Render(template, ctx);
        Assert.Equal(string.Empty, result);
    }

    [Fact]
    public void TestElseIfAllExprFalse() {
        const string template = "<if(name)>fail<elseif(id)>fail<else>works<endif>";
        var ctx = MakeRuntimeContext();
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
        var template = @"<if(m.name)>works \\<endif>";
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
        var template = "<if(name&&notThere)>fail<else>works<endif>";
        var ctx = MakeRuntimeContext();
        ctx.Add("name", "Ter");
        const string expected= "works";
        var result = Render(template, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestAndNot() {
        var template = "<if(name&&!notThere)>works<else>fail<endif>";
        var ctx = MakeRuntimeContext();
        ctx.Add("name", "Ter");
        const string expected= "works";
        var result = Render(template, ctx);
        Assert.Equal(expected, result);
    }

#if false
    [Fact]
    public void TestCharLiterals() {
        var st = _templateFactory.CreateTemplate(
            "Foo <\\n><\\n><\\t> bar\n"
        );
        var sw = new StringWriter();
        st.Write(new AutoIndentWriter(sw, "\n")); // force \n as newline
        var result = sw.ToString();
        const string expected1 = "Foo \n\n\t bar\n";     // expect \n in output
        Assert.Equal(expected1, result);

        st = _templateFactory.CreateTemplate($"Foo <\\n><\\t> bar{newline}");
        sw = new StringWriter();
        st.Write(new AutoIndentWriter(sw, "\n")); // force \n as newline
        const string expected2 = "Foo \n\t bar\n";     // expect \n in output
        result = sw.ToString();
        Assert.Equal(expected2, result);

        st = _templateFactory.CreateTemplate(@"Foo<\ >bar<\n>");
        sw = new StringWriter();
        st.Write(new AutoIndentWriter(sw, "\n")); // force \n as newline
        result = sw.ToString();
        const string expected3 = "Foo bar\n"; // forced \n
        Assert.Equal(expected3, result);
    }

    [Fact]
    public void TestUnicodeLiterals() {
        var st = _templateFactory.CreateTemplate(
            "Foo <\\uFEA5><\\n><\\u00C2> bar\n"
        );
        var expected1 = $"Foo \ufea5{newline}\u00C2 bar{newline}";
        var result = Render(template, ctx);
        Assert.Equal(expected1, result);

        st = _templateFactory.CreateTemplate($"Foo <\\uFEA5><\\n><\\u00C2> bar{newline}");
        var expected2 = $"Foo \ufea5{newline}\u00C2 bar{newline}";
        result = Render(template, ctx);
        Assert.Equal(expected2, result);

        st = _templateFactory.CreateTemplate("Foo<\\ >bar<\\n>");
        var expected3 = $"Foo bar{newline}";
        result = Render(template, ctx);
        Assert.Equal(expected3, result);
    }

    [Fact]
    public void TestSubtemplateExpr() {
        const string template = "<{name\n}>";
        var ctx = MakeRuntimeContext();
        var expected = $"name{newline}";
        var result = Render(template, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestSeparator() {
        var group = _templateFactory.CreateTemplateGroup().Build();
        group.DefineTemplate("test", "<names:{n | case <n>}; separator=\", \">", ["names"]);
        var st = group.FindTemplate("test");
        ctx.Add("names", "Ter");
        ctx.Add("names", "Tom");
        const string expected = "case Ter, case Tom";
        var result = Render(template, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestSeparatorInList() {
        var group = _templateFactory.CreateTemplateGroup().Build();
        group.DefineTemplate("test", "<names:{n | case <n>}; separator=\", \">", ["names"]);
        var st = group.FindTemplate("test");
        ctx.Add("names", new List<string>() { "Ter", "Tom" });
        const string expected = "case Ter, case Tom";
        var result = Render(template, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestSeparatorInList2() {
        var group = _templateFactory.CreateTemplateGroup().Build();
        group.DefineTemplate("test", "<names:{n | case <n>}; separator=\", \">", ["names"]);
        var st = group.FindTemplate("test");
        ctx.Add("names", "Ter");
        ctx.Add("names", new List<string>(["Tom", "Sriram"]));
        const string expected = "case Ter, case Tom, case Sriram";
        var result = Render(template, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestSeparatorInArray() {
        var group = _templateFactory.CreateTemplateGroup().Build();
        group.DefineTemplate("test", "<names:{n | case <n>}; separator=\", \">", ["names"]);
        var st = group.FindTemplate("test");
        ctx.Add("names", new[] { "Ter", "Tom" });
        const string expected = "case Ter, case Tom";
        var result = Render(template, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestSeparatorInArray2() {
        var group = _templateFactory.CreateTemplateGroup().Build();
        group.DefineTemplate("test", "<names:{n | case <n>}; separator=\", \">", ["names"]);
        var st = group.FindTemplate("test");
        ctx.Add("names", "Ter");
        ctx.Add("names", new[] { "Tom", "Sriram" });
        const string expected = "case Ter, case Tom, case Sriram";
        var result = Render(template, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestSeparatorInPrimitiveArray() {
        var group = _templateFactory.CreateTemplateGroup().Build();
        group.DefineTemplate("test", "<names:{n | case <n>}; separator=\", \">", ["names"]);
        var st = group.FindTemplate("test");
        ctx.Add("names", new[] { 0, 1 });
        const string expected = "case 0, case 1";
        var result = Render(template, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestSeparatorInPrimitiveArray2() {
        var group = _templateFactory.CreateTemplateGroup().Build();
        group.DefineTemplate("test", "<names:{n | case <n>}; separator=\", \">", ["names"]);
        var st = group.FindTemplate("test");
        ctx.Add("names", 0);
        ctx.Add("names", new[] { 1, 2 });
        const string expected = "case 0, case 1, case 2";
        var result = Render(template, ctx);
        Assert.Equal(expected, result);
    }

    /** (...) forces early eval to string.
     * We need an STWriter so I must pick one.  toString(...) is used to
     * ensure b is property name in &lt;a.b&gt;.  It's used to eval default args
     * (usually strings). It's used to eval option values (usually strings).
     * So in general no-indent is fine.  Now, if I used indent-writer, it
     * would mostly work too.  What about &lt;(t())&gt; when t() is huge and indented,
     * but you had called render() with a no-indent-writer?  now *part* your
     * input is indented!
     */
    [Fact]
    public void TestEarlyEvalIndent() {
        const string templates =
            "t() ::= <<  abc>>\n" +
            "main() ::= <<\n" +
            "<t()>\n" +
            "<(t())>\n" + // early eval ignores indents; mostly for simply strings
            "  <t()>\n" +
            "  <(t())>\n" +
            ">>\n";

        WriteFile(TmpDir, "t.stg", templates);
        var group = _templateFactory.CreateTemplateGroupFile(Path.Combine(TmpDir, "t.stg")).Build();
        var st = group.FindTemplate("main");
        var result = Render(template, ctx);
        var expected =
           $"  abc{newline}" +
           $"abc{newline}" +
           $"    abc{newline}" +
            "  abc";
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestEarlyEvalNoIndent() {
        const string templates =
            "t() ::= <<  abc>>\n" +
            "main() ::= <<\n" +
            "<t()>\n" +
            "<(t())>\n" + // early eval ignores indents; mostly for simply strings
            "  <t()>\n" +
            "  <(t())>\n" +
            ">>\n";

        WriteFile(TmpDir, "t.stg", templates);
        var group = _templateFactory.CreateTemplateGroupFile(Path.Combine(TmpDir, "t.stg")).Build();
        var st = group.FindTemplate("main");
        var sw = new StringWriter();
        var w = new NoIndentWriter(sw);
        st.Write(w);
        var result = sw.ToString();
        var expected =
            $"abc{newline}" +
            $"abc{newline}" +
            $"abc{newline}" +
            "abc";
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestArrayOfTemplates() {
        const string template = "<foo>!";
        var ctx = MakeRuntimeContext();
        var t = new [] {
            _templateFactory.CreateTemplate("hi"),
            _templateFactory.CreateTemplate("mom")
        };
        ctx.Add("foo", t);
        const string expected = "himom!";
        var result = Render(template, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestArrayOfTemplatesInTemplate() {
        const string template = "<foo>!";
        var ctx = MakeRuntimeContext();
        var t = new[] {
            _templateFactory.CreateTemplate("hi"),
            _templateFactory.CreateTemplate("mom")
        };
        ctx.Add("foo", t);
        var wrapper = _templateFactory.CreateTemplate("<x>");
        wrapper.Add("x", st);
        const string expected = "himom!";
        var result = wrapper.Render();
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestListOfTemplates() {
        const string template = "<foo>!";
        var ctx = MakeRuntimeContext();
        var t = new List<Template> { new("hi"), new ("mom") };
        ctx.Add("foo", t);
        const string expected = "himom!";
        var result = Render(template, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestListOfTemplatesInTemplate() {
        const string template = "<foo>!";
        var ctx = MakeRuntimeContext();
        var t = new List<Template> { new ("hi"), new ("mom") };
        ctx.Add("foo", t);
        var wrapper = _templateFactory.CreateTemplate("<x>");
        wrapper.Add("x", st);
        const string expected = "himom!";
        var result = wrapper.Render();
        Assert.Equal(expected, result);
    }

    [Fact]
    public void Playing() {
        const string template = "<a:t(x,y),u()>";
        var ctx = MakeRuntimeContext();
        TestContext.WriteLine(st.GetNativeRepresentation());
    }

    [Fact]
    public void TestPrototype() {
        var prototype = _templateFactory.CreateTemplate("simple template");

        var st = _templateFactory.CopyTemplate(prototype);
        ctx.Add("arg1", "value");
        Assert.Equal("simple template", Render(template, ctx));

        var st2 = _templateFactory.CopyTemplate(prototype);
        st2.Add("arg1", "value");
        Assert.Equal("simple template", st2.Render());
    }

    [Fact]
    public void TestFormatPositionalArguments() {
        const string n = "n";
        const string p = "p";
        const string expected = "n:p";
        var actual = Template.Format("<%1>:<%2>", n, p);
        Assert.Equal(expected, actual);
    }
#endif

}
