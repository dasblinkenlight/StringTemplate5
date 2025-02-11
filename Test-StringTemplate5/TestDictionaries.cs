namespace Test_StringTemplate5;

public class TestDictionaries : AbstractParserTester {

    public TestDictionaries(ITestOutputHelper output) : base(output) {
    }

    [Fact]
    public void TestDict() {
        const string templates = """
            typeInit ::= ["int":"0", "float":"0.0"]
            var(type,name) ::= "<type> <name> = <typeInit.(type)>;"
            """;
        var group = ParseGroup(templates);
        var ctx = MakeRuntimeContext(
                runtimeVars: MakeRuntimeVariables(("type", "int"), ("name", "x")))
            .WithTemplatesInGroup(group);
        var st = group.FindTemplate("var");
        Assert.NotNull(st);
        const string expected = "int x = 0;";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestEmptyDictionary() {
        const string templates = "d ::= []\n";
        var group = ParseGroup(templates);
        Assert.NotNull(group);
        Assert.Empty(Errors);
    }

    [Fact]
    public void TestDictValuesAreTemplates() {
        const string templates = """
            typeInit ::= ["int":{0<w>}, "float":{0.0<w>}]
            var(type,w,name) ::= "<type> <name> = <typeInit.(type)>;"
        """;
        var group = ParseGroup(templates);
        var st = group.FindTemplate("var");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(
                runtimeVars: MakeRuntimeVariables(("w", "L"), ("type", "int"), ("name", "x")))
            .WithTemplatesInGroup(group);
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
        var group = ParseGroup(templates);
        var st = group.FindTemplate("var");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(
                runtimeVars: MakeRuntimeVariables(("w", "L"), ("type", CompileTemplate("int", "int")), ("name", "x")))
            .WithTemplatesInGroup(group);
        const string expected = "int x = 0L;";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestDictKeyLookupAsNonToStringableObject() {
        // Make sure we try rendering stuff to string if not found as regular object
        const string templates = "foo(m,k) ::= \"<m.(k)>\"";
        var group = ParseGroup(templates);
        var st = group.FindTemplate("foo");
        Assert.NotNull(st);
        IDictionary<HashableUser,string> m = new Dictionary<HashableUser,string>();
        m[new HashableUser(99, "parrt")] = "first";
        m[new HashableUser(172036, "tombu")] = "second";
        m[new HashableUser(391, "sriram")] = "third";
        var ctx = MakeRuntimeContext(
                runtimeVars: MakeRuntimeVariables(("m", m), ("k", new HashableUser(172036, "tombu"))))
            .WithTemplatesInGroup(group);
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
        var group = ParseGroup(templates);
        var st = group.FindTemplate("var");
        Assert.NotNull(st);
        // double is not in typeInit map
        var ctx = MakeRuntimeContext(
                runtimeVars: MakeRuntimeVariables(("w", "L"), ("type", "double"), ("name", "x")))
            .WithTemplatesInGroup(group);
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
        var group = ParseGroup(templates);
        var st = group.FindTemplate("var");
        Assert.NotNull(st);
        // double is not in typeInit map
        var ctx = MakeRuntimeContext(
                runtimeVars: MakeRuntimeVariables(("w", "L"), ("type", null), ("name", "x")))
            .WithTemplatesInGroup(group);
        const string expected = " x = ;";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestDictHiddenByFormalArg() {
        const string templates = """
            typeInit ::= ["int":"0", "float":"0.0"]
            var(typeInit,type,name) ::= "<type> <name> = <typeInit.(type)>;"
            """;
        var group = ParseGroup(templates);
        var st = group.FindTemplate("var");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(
                runtimeVars: MakeRuntimeVariables(("type", "int"), ("name", "x")))
            .WithTemplatesInGroup(group);
        const string expected = "int x = ;";
        var result = Render(st, ctx, expectErrors: true);
        Assert.Equal(expected, result);
        Assert.Equal(["no such property or can't access: null.int"], Errors);
    }

    [Fact]
    public void TestDictEmptyValueAndAngleBracketStrings() {
        const string templates = """
            typeInit ::= ["int":"0", "float":null, "double":<<0.0L>>]
            var(type,name) ::= "<type> <name> = <typeInit.(type)>;"
            """;
        var group = ParseGroup(templates);
        var st = group.FindTemplate("var");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(
                runtimeVars: MakeRuntimeVariables(("type", "float"), ("name", "x")))
            .WithTemplatesInGroup(group);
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
        var group = ParseGroup(templates);
        var st = group.FindTemplate("var");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(
                runtimeVars: MakeRuntimeVariables(("type", "UserRecord"), ("name", "x")))
            .WithTemplatesInGroup(group);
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
        var group = ParseGroup(templates);
        var st = group.FindTemplate("var");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(
                runtimeVars: MakeRuntimeVariables(("name", "x")))
            .WithTemplatesInGroup(group);
        // missing or set to null: ctx.Add("type", null);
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
        var group = ParseGroup(templates);
        var st = group.FindTemplate("var");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(
                runtimeVars: MakeRuntimeVariables(("type", "UserRecord"), ("name", "x")))
            .WithTemplatesInGroup(group);
        const string expected = "UserRecord x = UserRecord;";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestDictNonDefaultValueIsKey() {
        const string templates = """
            typeInit ::= ["int":key]
            var(type,name) ::= "<type> <name> = <typeInit.(type)>;"
            """;
        var group = ParseGroup(templates);
        var st = group.FindTemplate("var");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(
                runtimeVars: MakeRuntimeVariables(("type", "int"), ("name", "x")))
            .WithTemplatesInGroup(group);
        const string expected = "int x = int;";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestEmptyDictionaryIsFalse() {
        const string templates = """
            empty ::= []
            main() ::= "<if(empty)>fail<else>success<endif>"
            """;
        var group = ParseGroup(templates);
        var st = group.FindTemplate("main");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(
                runtimeVars: MakeRuntimeVariables()).WithTemplatesInGroup(group);
        const string expected = "success";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestEmptyDictionaryWithDefaultIsFalse() {
        const string templates = """
            empty ::= [default:"val"]
            main() ::= "<if(empty)>fail<else>success<endif>"
            """;
        var group = ParseGroup(templates);
        var st = group.FindTemplate("main");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(
                runtimeVars: MakeRuntimeVariables()).WithTemplatesInGroup(group);
        const string expected = "success";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestNonEmptyDictionaryIsTrue() {
        const string templates = """
            nonempty ::= ["key":"val"]
            main() ::= "<if(nonempty)>success<else>fail<endif>"
            """;
        var group = ParseGroup(templates);
        var st = group.FindTemplate("main");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(
                runtimeVars: MakeRuntimeVariables()).WithTemplatesInGroup(group);
        const string expected = "success";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestDictWithoutIteration() {
        const string templates = """
            t2(adr,line2={<adr.zip> <adr.city>}) ::= <<
            <adr.firstname> <adr.lastname>
            <line2>
            >>
            """;
        var group = ParseGroup(templates);
        var st = group.FindTemplate("t2");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(
                runtimeVars: MakeRuntimeVariables(
                    ("adr", new Dictionary<string,string> {
                        { "firstname", "Terence" },
                        { "lastname", "Parr" },
                        { "zip", "99999" },
                        { "city", "San Francisco" }
                    })))
            .WithTemplatesInGroup(group);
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
        var group = ParseGroup(templates);
        var st = group.FindTemplate("t2");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(
                runtimeVars: MakeRuntimeVariables(
                    ("adr", new Dictionary<string, string> {
                    { "firstname", "Terence" },
                    { "lastname", "Parr" },
                    { "zip", "99999" },
                    { "city", "San Francisco" },
                }),
                ("line2", CompileTemplate("<adr.city>, <adr.zip>", "<anon>"))))
            .WithTemplatesInGroup(group);
        const string expected = """
            Terence Parr
            San Francisco, 99999
            """;
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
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
        var group = ParseGroup(templates);
        var st = group.FindTemplate("t3");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(
                runtimeVars: MakeRuntimeVariables(
                    ("adr", new Dictionary<string, string> {
                    { "firstname", "Terence" },
                    { "lastname", "Parr" },
                    { "zip", "99999" },
                    { "city", "San Francisco" },
                })))
            .WithTemplatesInGroup(group);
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
        var group = ParseGroup(templates);
        var st = group.FindTemplate("var");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(
                runtimeVars: MakeRuntimeVariables(("type", "default"), ("name", "x")))
            .WithTemplatesInGroup(group);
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
        var group = ParseGroup(templates);
        var st = group.FindTemplate("t");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(
                runtimeVars: MakeRuntimeVariables()).WithTemplatesInGroup(group);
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
        var group = ParseGroup(templates);
        var st = group.FindTemplate("intermediate");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(
                runtimeVars: MakeRuntimeVariables(("type", "int"), ("name", "x")))
            .WithTemplatesInGroup(group);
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
        var group = ParseGroup(templates);
        var intermediate = group.FindTemplate("intermediate");
        Assert.NotNull(intermediate);
        var var = group.FindTemplate("var");
        var ctx = MakeRuntimeContext(
                runtimeVars: MakeRuntimeVariables(("type", "int"), ("name", "x"), ("stuff", var)))
            .WithTemplatesInGroup(group);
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
        var group = ParseGroup(templates);
        var st = group.FindTemplate("a");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(
                runtimeVars: MakeRuntimeVariables()).WithTemplatesInGroup(group);
        const string expected = "[foo]";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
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
        var group = ParseGroup(templates);
        var st = group.FindTemplate("a");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(
                runtimeVars: MakeRuntimeVariables()).WithTemplatesInGroup(group);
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
        var group = ParseGroup(templates);
        var st = group.FindTemplate("top");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(
                runtimeVars: MakeRuntimeVariables()).WithTemplatesInGroup(group);
        const string expected = """
              electric <field>
              <field> force
              in <field> between
            """;
        Assert.Equal(expected, Render(st, ctx));
    }

    [Fact]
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
        var group = ParseGroup(templates);
        var st = group.FindTemplate("top");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(
                runtimeVars: MakeRuntimeVariables()).WithTemplatesInGroup(group);
        const string expected = """
              electric foo
              foo force
              in foo between
            """;
        Assert.Equal(expected, Render(st, ctx));
    }

    [Fact]
    public void TestNonDefaultDelimitersInDictionary() {
        const string templates = """
            delimiters "%", "%"
            auxMap ::= [
               "E": {electric %field%},
               "C": {corn %field%},
               default: {unknown %field%}
            ]
            
            makeTmpl(type, field) ::= "%auxMap.(type)%"
            
            top() ::= <<
              %makeTmpl("E", "foo")%
              %makeTmpl("C", "foo")%
              %makeTmpl("X", "foo")%
            >>
            """;
        var group = ParseGroup(templates);
        var st = group.FindTemplate("top");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(
                runtimeVars: MakeRuntimeVariables()).WithTemplatesInGroup(group);
        const string expected = """
              electric foo
              corn foo
              unknown foo
            """;
        Assert.Equal(expected, Render(st, ctx));
    }

    [Fact]
    public void TestDictionaryBehaviorTrue() {
        const string templates = """
            d ::= [
                "x" : true,
                default : false
            ]

            t() ::= <<
            <d.("x")><if(d.("x"))>+<else>-<endif>
            >>
            """;

        var group = ParseGroup(templates);
        var st = group.FindTemplate("t");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(
                runtimeVars: MakeRuntimeVariables()).WithTemplatesInGroup(group);
        const string expected = "true+";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestDictionaryBehaviorFalse() {
        const string templates = """
            d ::= [
                "x" : false,
                default : false
            ]

            t() ::= <<
            <d.("x")><if(d.("x"))>+<else>-<endif>
            >>
            """;

        var group = ParseGroup(templates);
        var st = group.FindTemplate("t");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(
                runtimeVars: MakeRuntimeVariables()).WithTemplatesInGroup(group);
        const string expected = "false-";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestDictionaryBehaviorEmptyTemplate() {
        const string templates = """
            d ::= [
                "x" : {},
                default : false
            ]

            t() ::= <<
            <d.("x")><if(d.("x"))>+<else>-<endif>
            >>
            """;

        var group = ParseGroup(templates);
        var st = group.FindTemplate("t");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(
                runtimeVars: MakeRuntimeVariables()).WithTemplatesInGroup(group);
        const string expected = "+";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestDictionaryBehaviorEmptyList() {
        const string templates = """
            d ::= [
                "x" : [],
                default : false
            ]

            t() ::= <<
            <d.("x")><if(d.("x"))>+<else>-<endif>
            >>
            """;

        var group = ParseGroup(templates);
        var st = group.FindTemplate("t");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(
                runtimeVars: MakeRuntimeVariables()).WithTemplatesInGroup(group);
        const string expected = "-";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestDictionaryBehaviorDefaultEmptyList() {
        const string templates = """
            d ::= [
                "x" : "hello",
                default : []
            ]

            t() ::= <<
            <d.("y")><if(d.("y"))>+<else>-<endif>
            >>
            """;

        var group = ParseGroup(templates);
        var st = group.FindTemplate("t");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(
                runtimeVars: MakeRuntimeVariables()).WithTemplatesInGroup(group);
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

        var group = ParseGroup(templates);
        var st = group.FindTemplate("t");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(
                runtimeVars: MakeRuntimeVariables()).WithTemplatesInGroup(group);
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

        var group = ParseGroup(templates);
        var st = group.FindTemplate("t");
        Assert.NotNull(st);

        // try with mapped values
        var ctx = MakeRuntimeContext(
                runtimeVars: MakeRuntimeVariables(("id", "keyword"))).WithTemplatesInGroup(group);
        Assert.Equal("@keyword", Render(st, ctx));

        // try with non-mapped values
        ctx = MakeRuntimeContext(
                runtimeVars: MakeRuntimeVariables(("id", "nonkeyword"))).WithTemplatesInGroup(group);
        Assert.Equal("nonkeyword", Render(st, ctx));

        // try with non-mapped values that might break (Substring here guarantees unique instances)
        ctx = MakeRuntimeContext(
                runtimeVars: MakeRuntimeVariables(("id", "_default".Substring(1)))).WithTemplatesInGroup(group);
        Assert.Equal("default", Render(st, ctx));

        ctx = MakeRuntimeContext(
                runtimeVars: MakeRuntimeVariables(("id", "_keys".Substring(1)))).WithTemplatesInGroup(group);
        Assert.Equal("keywordMonkeyDonkey", Render(st, ctx));

        ctx = MakeRuntimeContext(
                runtimeVars: MakeRuntimeVariables(("id", "_values".Substring(1)))).WithTemplatesInGroup(group);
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

        var group = ParseGroup(templates);
        var st = group.FindTemplate("t");
        Assert.NotNull(st);

        // try with mapped values
        var ctx = MakeRuntimeContext(
                runtimeVars: MakeRuntimeVariables(("id", "keyword"))).WithTemplatesInGroup(group);
        Assert.Equal("@keyword",  Render(st, ctx));

        // try with non-mapped values
        ctx = MakeRuntimeContext(
                runtimeVars: MakeRuntimeVariables(("id", "nonkeyword"))).WithTemplatesInGroup(group);
        Assert.Equal("nonkeyword",  Render(st, ctx));

        // try with non-mapped values that might break (Substring here guarantees unique instances)
        ctx = MakeRuntimeContext(
                runtimeVars: MakeRuntimeVariables(("id", "_default".Substring(1)))).WithTemplatesInGroup(group);
        Assert.Equal("default",  Render(st, ctx));

        ctx = MakeRuntimeContext(
                runtimeVars: MakeRuntimeVariables(("id", "_keys".Substring(1)))).WithTemplatesInGroup(group);
        Assert.Equal("keys",  Render(st, ctx));

        ctx = MakeRuntimeContext(
                runtimeVars: MakeRuntimeVariables(("id", "_values".Substring(1)))).WithTemplatesInGroup(group);
        Assert.Equal("values",  Render(st, ctx));
    }

    [Fact]
        public void TestDictionaryErrorNoValue() {
        const string templates = "d ::= [default :]";
        ParseGroup(templates);
        Assert.Equal(["<str> 1:16: missing value for key 'default'"], Errors);
    }

    [Fact]
    public void TestDictionaryDefaultForNullValue() {
        const string templates = """
            t(dict,val) ::= "<dict.(val)>"
            """;
        var group = ParseGroup(templates);
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(
            ("dict", new Dictionary<object,string> {
                ["default"] = "aaa"
            }),
            ("val", null)));
        var st = group.FindTemplate("t");
        Assert.NotNull(st);
        var res = Render(st, ctx);
        const string expected = "aaa";
        Assert.Equal(expected, res);
    }

    [Fact]
    public void TestDictionaryToStringKey() {
        const string templates = """
            t(dict,val) ::= "<dict.(val)>"
            """;
        var group = ParseGroup(templates);
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(
            ("dict", new Dictionary<object,string> {
                ["123"] = "aaa"
            }),
            ("val", 123)));
        var st = group.FindTemplate("t");
        Assert.NotNull(st);
        var res = Render(st, ctx);
        const string expected = "aaa";
        Assert.Equal(expected, res);
    }

    [Fact]
    public void TestDictionaryKeys() {
        const string templates = """
            t(dict) ::= <<
            <dict.("keys") : {hello <it>} ; separator="|">
            >>
            """;
        var group = ParseGroup(templates);
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(
            ("dict", new Dictionary<object,string> {
                ["123"] = "aaa",
                ["456"] = "bbb"
            })));
        var st = group.FindTemplate("t");
        Assert.NotNull(st);
        var res = Render(st, ctx);
        const string expected = "hello 123|hello 456";
        Assert.Equal(expected, res);
    }

    [Fact]
    public void TestDictionaryValues() {
        const string templates = """
            t(dict) ::= <<
            <dict.("values") : {hello <it>} ; separator="|">
            >>
            """;
        var group = ParseGroup(templates);
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(
            ("dict", new Dictionary<object,string> {
                [123] = "aaa",
                [456] = "bbb"
            })));
        var st = group.FindTemplate("t");
        Assert.NotNull(st);
        var res = Render(st, ctx);
        const string expected = "hello aaa|hello bbb";
        Assert.Equal(expected, res);
    }

}
