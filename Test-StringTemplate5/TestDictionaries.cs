using StringTemplate5.Compiler;
using Xunit.Abstractions;

namespace Test_StringTemplate5;

public class TestDictionaries : AbstractGroupTester {

    public TestDictionaries(ITestOutputHelper output) : base(output) {
    }

    [Fact]
    public void TestDict() {
        const string templates = """
            typeInit ::= ["int":"0", "float":"0.0"]
            var(type,name) ::= "<type> <name> = <typeInit.(type)>;"
            """;
        WriteFile(TmpDir, "test.stg", templates);
        var group = ParseGroup(Path.Combine(TmpDir, "test.stg"));
        var ctx = MakeRuntimeContext(group:group);
        var st = group.FindTemplate("var");
        Assert.NotNull(st);
        ctx.Add("type", "int");
        ctx.Add("name", "x");
        const string expected = "int x = 0;";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestEmptyDictionary() {
        const string templates = "d ::= []\n";
        WriteFile(TmpDir, "test.stg", templates);
        var group = ParseGroup(Path.Combine(TmpDir, "test.stg"));
        Assert.NotNull(group);
        Assert.Empty(ErrorListener.Errors);
    }

    [Fact]
    public void TestDictValuesAreTemplates() {
        const string templates = """
            typeInit ::= ["int":{0<w>}, "float":{0.0<w>}]
            var(type,w,name) ::= "<type> <name> = <typeInit.(type)>;"
        """;
        WriteFile(TmpDir, "test.stg", templates);
        var group = ParseGroup(Path.Combine(TmpDir, "test.stg"));
        var st = group.FindTemplate("var");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(group:group);
        ctx.Add("w", "L");
        ctx.Add("type", "int");
        ctx.Add("name", "x");
        const string expected = "int x = 0L;";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestDictKeyLookupViaTemplate() {
        // Make sure we try rendering stuff to string if not found as regular object
        const string templates = """
            typeInit ::= ["int":{0<w>}, "float":{0.0<w>}] 
            var(type,w,name) ::= "<type> <name> = <typeInit.(type)>;"
        """;
        WriteFile(TmpDir, "test.stg", templates);
        var group = ParseGroup(Path.Combine(TmpDir, "test.stg"));
        var st = group.FindTemplate("var");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(group:group);
        ctx.Add("w", "L");
        ctx.Add("type", TemplateCompiler.Compile("int", "int", ErrorListener));
        ctx.Add("name", "x");
        const string expected = "int x = 0L;";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestDictKeyLookupAsNonToStringableObject() {
        // Make sure we try rendering stuff to string if not found as regular object
        const string templates = "foo(m,k) ::= \"<m.(k)>\"";
        WriteFile(TmpDir, "test.stg", templates);
        var group = ParseGroup(Path.Combine(TmpDir, "test.stg"));
        var st = group.FindTemplate("foo");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(group:group);
        IDictionary<HashableUser,string> m = new Dictionary<HashableUser,string>();
        m[new HashableUser(99, "parrt")] = "first";
        m[new HashableUser(172036, "tombu")] = "second";
        m[new HashableUser(391, "sriram")] = "third";
        ctx.Add("m", m);
        ctx.Add("k", new HashableUser(172036, "tombu"));
        const string expected = "second";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestDictMissingDefaultValueIsEmpty() {
        const string templates = """
            typeInit ::= ["int":"0", "float":"0.0"]
            var(type,w,name) ::= "<type> <name> = <typeInit.(type)>;"
            """;
        WriteFile(TmpDir, "test.stg", templates);
        var group = ParseGroup(Path.Combine(TmpDir, "test.stg"));
        var st = group.FindTemplate("var");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(group:group);
        ctx.Add("w", "L");
        ctx.Add("type", "double"); // double not in typeInit map
        ctx.Add("name", "x");
        const string expected = "double x = ;";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestDictMissingDefaultValueIsEmptyForNullKey() {
        const string templates = """
            typeInit ::= ["int":"0", "float":"0.0"]
            var(type,w,name) ::= "<type> <name> = <typeInit.(type)>;"
            """;
        WriteFile(TmpDir, "test.stg", templates);
        var group = ParseGroup(Path.Combine(TmpDir, "test.stg"));
        var st = group.FindTemplate("var");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(group:group);
        ctx.Add("w", "L");
        ctx.Add("type", null); // double not in typeInit map
        ctx.Add("name", "x");
        const string expected = " x = ;";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact (Skip = "Not implemented yet")]
    public void TestDictHiddenByFormalArg() {
        const string templates = """
            typeInit ::= ["int":"0", "float":"0.0"]
            var(typeInit,type,name) ::= "<type> <name> = <typeInit.(type)>;"
            """;
        WriteFile(TmpDir, "test.stg", templates);
        var group = ParseGroup(Path.Combine(TmpDir, "test.stg"));
        var st = group.FindTemplate("var");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(group:group);
        ctx.Add("type", "int");
        ctx.Add("name", "x");
        const string expected = "int x = ;";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestDictEmptyValueAndAngleBracketStrings() {
        const string templates = """
            typeInit ::= ["int":"0", "float":, "double":<<0.0L>>]
            var(type,name) ::= "<type> <name> = <typeInit.(type)>;"
            """;
        WriteFile(TmpDir, "test.stg", templates);
        var group = ParseGroup(Path.Combine(TmpDir, "test.stg"));
        var st = group.FindTemplate("var");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(group:group);
        ctx.Add("type", "float");
        ctx.Add("name", "x");
        const string expected = "float x = ;";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestDictDefaultValue() {
        const string templates = """
            typeInit ::= ["int":"0", default:"null"]
            var(type,name) ::= "<type> <name> = <typeInit.(type)>;"
            """;
        WriteFile(TmpDir, "test.stg", templates);
        var group = ParseGroup(Path.Combine(TmpDir, "test.stg"));
        var st = group.FindTemplate("var");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(group:group);
        ctx.Add("type", "UserRecord");
        ctx.Add("name", "x");
        const string expected = "UserRecord x = null;";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestDictNullKeyGetsDefaultValue() {
        const string templates = """
            typeInit ::= ["int":"0", default:"null"]
            var(type,name) ::= "<type> <name> = <typeInit.(type)>;"
            """;
        WriteFile(TmpDir, "test.stg", templates);
        var group = ParseGroup(Path.Combine(TmpDir, "test.stg"));
        var st = group.FindTemplate("var");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(group:group);
        // missing or set to null: ctx.Add("type", null);
        ctx.Add("name", "x");
        const string expected = " x = null;";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestDictDefaultValueIsKey() {
        const string templates = """
            typeInit ::= ["int":"0", default:key]
            var(type,name) ::= "<type> <name> = <typeInit.(type)>;"
            """;
        WriteFile(TmpDir, "test.stg", templates);
        var group = ParseGroup(Path.Combine(TmpDir, "test.stg"));
        var st = group.FindTemplate("var");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(group:group);
        ctx.Add("type", "UserRecord");
        ctx.Add("name", "x");
        const string expected = "UserRecord x = UserRecord;";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact (Skip = "Default values are not implemented yet")]
    public void TestDictWithoutIteration() {
        const string templates = """
            t2(adr,line2={<adr.zip> <adr.city>}) ::= <<
            <adr.firstname> <adr.lastname>
            <line2>
            >>
            """;
        WriteFile(TmpDir, "test.stg", templates);
        var group = ParseGroup(Path.Combine(TmpDir, "test.stg"));
        var st = group.FindTemplate("t2");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(group:group);
        ctx.Add("adr", new Dictionary<string,string> {
            {"firstname", "Terence"},
            {"lastname", "Parr"},
            {"zip", "99999"},
            {"city", "San Francisco"}
        });
        const string expected = """
            Terence Parr
            99999 San Francisco
            """;
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestDictWithoutIteration2() {
        const string templates = """
            t2(adr,line2={<adr.zip> <adr.city>}) ::= <<
            <adr.firstname> <adr.lastname>
            <line2>
            >>
            """;
        WriteFile(TmpDir, "test.stg", templates);
        var group = ParseGroup(Path.Combine(TmpDir, "test.stg"));
        var st = group.FindTemplate("t2");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(group:group);
        ctx.Add("adr", new Dictionary<string, string> {
            {"firstname","Terence"},
            {"lastname","Parr"},
            {"zip","99999"},
            {"city","San Francisco"},
        });
        ctx.Add("line2", TemplateCompiler.CompileAnonymous("<adr.city>, <adr.zip>", ErrorListener));
        const string expected = """
            Terence Parr
            San Francisco, 99999
            """;
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact (Skip = "Default values are not implemented yet")]
    public void TestDictWithoutIteration3() {
        const string templates = """
            t2(adr,line2={<adr.zip> <adr.city>}) ::= <<
            <adr.firstname> <adr.lastname>
            <line2>
            >>
            t3(adr) ::= <<
            <t2(adr=adr,line2={<adr.city>, <adr.zip>})>
            >>
            """;
        WriteFile(TmpDir, "test.stg", templates);
        var group = ParseGroup(Path.Combine(TmpDir, "test.stg"));
        var st = group.FindTemplate("t3");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(group:group);
        ctx.Add("adr", new Dictionary<string, string> {
            {"firstname","Terence"},
            {"lastname","Parr"},
            {"zip","99999"},
            {"city","San Francisco"},
        });
        const string expected = """
            Terence Parr
            San Francisco, 99999
            """;
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    /**
     * Test that a map can have only the default entry.
     */
    [Fact]
    public void TestDictDefaultStringAsKey() {
        const string templates = """
            typeInit ::= ["default":"foo"]  
            var(type,name) ::= "<type> <name> = <typeInit.(type)>;"
            """;
        WriteFile(TmpDir, "test.stg", templates);
        var group = ParseGroup(Path.Combine(TmpDir, "test.stg"));
        var st = group.FindTemplate("var");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(group:group);
        ctx.Add("type", "default");
        ctx.Add("name", "x");
        const string expected = "default x = foo;";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    /**
     * Test that a map can return a <b>string</b> with the word: default.
     */
    [Fact]
    public void TestDictDefaultIsDefaultString() {
        const string templates = """
            map ::= [default: "default"]
            t() ::= << <map.("1")> >>
            """;
        WriteFile(TmpDir, "test.stg", templates);
        var group = ParseGroup(Path.Combine(TmpDir, "test.stg"));
        var st = group.FindTemplate("t");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(group:group);
        const string expected = " default ";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestDictViaEnclosingTemplates() {
        const string templates = """
            typeInit ::= ["int":"0", "float":"0.0"] 
            intermediate(type,name) ::= "<var(type,name)>" 
            var(type,name) ::= "<type> <name> = <typeInit.(type)>;"
            """;
        WriteFile(TmpDir, "test.stg", templates);
        var group = ParseGroup(Path.Combine(TmpDir, "test.stg"));
        var st = group.FindTemplate("intermediate");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(group:group);
        ctx.Add("type", "int");
        ctx.Add("name", "x");
        const string expected = "int x = 0;";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestDictViaEnclosingTemplates2() {
        const string templates = """
            typeInit ::= ["int":"0", "float":"0.0"]
            intermediate(stuff) ::= "<stuff>" 
            var(type,name) ::= "<type> <name> = <typeInit.(type)>;"
            """;
        WriteFile(TmpDir, "test.stg", templates);
        var group = ParseGroup(Path.Combine(TmpDir, "test.stg"));
        var intermediate = group.FindTemplate("intermediate");
        Assert.NotNull(intermediate);
        var ctx = MakeRuntimeContext(group:group);
        var var = group.FindTemplate("var");
        ctx.Add("type", "int");
        ctx.Add("name", "x");
        ctx.Add("stuff", var);
        const string expected = "int x = 0;";
        var result = Render(intermediate, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestAccessDictionaryFromAnonymousTemplate() {
        const string templates = """
            a() ::= <<[<["foo","a"]:{x|<if(values.(x))><x><endif>}>]>>
            values ::= [
                "a":false,
                default:true
            ]
            """;
        WriteFile(TmpDir, "test.stg", templates);
        var group = ParseGroup(Path.Combine(TmpDir, "test.stg"));
        var st = group.FindTemplate("a");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(group:group);
        const string expected = "[foo]";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact (Skip = "Regions are not implemented yet")]
    public void TestAccessDictionaryFromAnonymousTemplateInRegion() {
        const string templates = """
            a() ::= <<[<@r()>]>>
            @a.r() ::= <<
            <["foo","a"]:{x|<if(values.(x))><x><endif>}>
            >>
            values ::= [
                "a":false,
                default:true
            ]
            """;
        WriteFile(TmpDir, "test.stg", templates);
        var group = ParseGroup(Path.Combine(TmpDir, "test.stg"));
        var st = group.FindTemplate("a");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(group:group);
        const string expected = "[foo]";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestStringsInDictionary() {
        const string templates = """
            auxMap ::= [
               "E": "electric <field>",
               "I": "in <field> between",
               "F": "<field> force",
               default: "<field>"
            ]

            makeTmpl(type, field) ::= <<
            <auxMap.(type)>
            >>

            top() ::= <<
              <makeTmpl("E", "foo")>
              <makeTmpl("F", "foo")>
              <makeTmpl("I", "foo")>
            >>
            """;
        WriteFile(TmpDir, "test.stg", templates);
        var group = ParseGroup(Path.Combine(TmpDir, "test.stg"));
        var st = group.FindTemplate("top");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(group:group);
        const string expected = """
              electric <field>
              <field> force
              in <field> between
            """;
        Assert.Equal(expected, Render(st, ctx));
    }

    [Fact (Skip = "Templates in dictionaries are not implemented yet")]
    public void TestTemplatesInDictionary() {
        const string templates = """
            auxMap ::= [
               "E": {electric <field>},
               "I": {in <field> between},
               "F": {<field> force},
               default: {<field>}
            ]
            
            makeTmpl(type, field) ::= <<
            <auxMap.(type)>
            >>
            
            top() ::= <<
              <makeTmpl("E", "foo")>
              <makeTmpl("F", "foo")>
              <makeTmpl("I", "foo")>
            >>
            """;
        WriteFile(TmpDir, "test.stg", templates);
        var group = ParseGroup(Path.Combine(TmpDir, "test.stg"));
        var st = group.FindTemplate("top");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(group:group);
        const string expected = """
              electric foo
              foo force
              in foo between
            """;
        Assert.Equal(expected, Render(st, ctx));
    }

    [Fact]
    public void TestDictionaryBehaviorTrue() {
        const string templates = """
            d ::= [
                "x" : true,
                default : false,
            ]

            t() ::= <<
            <d.("x")><if(d.("x"))>+<else>-<endif>
            >>
            """;

        WriteFile(TmpDir, "test.stg", templates);
        var group = ParseGroup(Path.Combine(TmpDir, "test.stg"));
        var st = group.FindTemplate("t");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(group:group);
        const string expected = "true+";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestDictionaryBehaviorFalse() {
        const string templates = """
            d ::= [
                "x" : false,
                default : false,
            ]

            t() ::= <<
            <d.("x")><if(d.("x"))>+<else>-<endif>
            >>
            """;

        WriteFile(TmpDir, "test.stg", templates);
        var group = ParseGroup(Path.Combine(TmpDir, "test.stg"));
        var st = group.FindTemplate("t");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(group:group);
        const string expected = "false-";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestDictionaryBehaviorEmptyTemplate() {
        const string templates = """
            d ::= [
                "x" : {},
                default : false,
            ]

            t() ::= <<
            <d.("x")><if(d.("x"))>+<else>-<endif>
            >>
            """;

        WriteFile(TmpDir, "test.stg", templates);
        var group = ParseGroup(Path.Combine(TmpDir, "test.stg"));
        var st = group.FindTemplate("t");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(group:group);
        const string expected = "+";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestDictionaryBehaviorEmptyList() {
        const string templates = """
            d ::= [
                "x" : [],
                default : false,
            ]

            t() ::= <<
            <d.("x")><if(d.("x"))>+<else>-<endif>
            >>
            """;

        WriteFile(TmpDir, "test.stg", templates);
        var group = ParseGroup(Path.Combine(TmpDir, "test.stg"));
        var st = group.FindTemplate("t");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(group:group);
        const string expected = "-";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    /// <summary>
    /// This is a regression test for antlr/stringtemplate4#114. Before the fix the following test would return
    /// %hi%.
    /// </summary>
    /// <seealso href="https://github.com/antlr/stringtemplate4/issues/114">dictionary value using &lt;% %&gt; is broken</seealso>
    [Fact]
    public void TestDictionaryBehaviorNoNewlineTemplate() {
        const string templates = """
            d ::= [
                "x" : <%hi%>
            ]

            t() ::= <<
            <d.x>
            >>
            """;

        WriteFile(TmpDir, "test.stg", templates);
        var group = ParseGroup(Path.Combine(TmpDir, "test.stg"));
        var st = group.FindTemplate("t");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(group:group);
        const string expected = "hi";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestDictionarySpecialValues() {
        const string templates = """

             t(id) ::= <<
             <identifier.(id)>
             >>

             identifier ::= [
                 "keyword" : "@keyword",
                 "Monkey" : "Tiger",
                 "Donkey" : "Zebra",
                 default : key
             ]

             """;

        WriteFile(TmpDir, "test.stg", templates);
        var group = ParseGroup(Path.Combine(TmpDir, "test.stg"));
        var st = group.FindTemplate("t");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(group:group);

        // try with mapped values
        ctx.Add("id", "keyword");
        Assert.Equal("@keyword", Render(st, ctx));

        // try with non-mapped values
        ctx = MakeRuntimeContext(group:group);
        ctx.Add("id", "nonkeyword");
        Assert.Equal("nonkeyword", Render(st, ctx));

        // try with non-mapped values that might break (Substring here guarantees unique instances)
        ctx = MakeRuntimeContext(group:group);
        ctx.Add("id", "_default".Substring(1));
        Assert.Equal("default", Render(st, ctx));

        ctx = MakeRuntimeContext(group:group);
        ctx.Add("id", "_keys".Substring(1));
        Assert.Equal("keywordMonkeyDonkey", Render(st, ctx));

        ctx = MakeRuntimeContext(group:group);
        ctx.Add("id", "_values".Substring(1));
        Assert.Equal("@keywordTigerZebra", Render(st, ctx));
    }

    [Fact]
    public void TestDictionarySpecialValuesOverride() {
        const string templates = """

             t(id) ::= <<
             <identifier.(id)>
             >>

             identifier ::= [
                 "keyword" : "@keyword",
                 "keys" : "keys",
                 "values" : "values",
                 default : key
             ]

             """;

        WriteFile(TmpDir, "test.stg", templates);
        var group = ParseGroup(Path.Combine(TmpDir, "test.stg"));
        var st = group.FindTemplate("t");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(group:group);

        // try with mapped values
        ctx.Add("id", "keyword");
        Assert.Equal("@keyword",  Render(st, ctx));

        // try with non-mapped values
        ctx = MakeRuntimeContext(group:group);
        ctx.Add("id", "nonkeyword");
        Assert.Equal("nonkeyword",  Render(st, ctx));

        // try with non-mapped values that might break (Substring here guarantees unique instances)
        ctx = MakeRuntimeContext(group:group);
        ctx.Add("id", "_default".Substring(1));
        Assert.Equal("default",  Render(st, ctx));

        ctx = MakeRuntimeContext(group:group);
        ctx.Add("id", "_keys".Substring(1));
        Assert.Equal("keys",  Render(st, ctx));

        ctx = MakeRuntimeContext(group:group);
        ctx.Add("id", "_values".Substring(1));
        Assert.Equal("values",  Render(st, ctx));
    }

}
