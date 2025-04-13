namespace Test_StringTemplate5;

public class TestNullAndEmptyValues : AbstractParserTester {

    public TestNullAndEmptyValues(ITestOutputHelper output) : base(output) {
    }

    private static readonly object Undefined = "<undefined>";
    private static readonly IList<object> ListZero = new List<object>();

    public static readonly TheoryData<string,object,string> listTestData = new() {
        { "<[]>", Undefined, "" },
        { "<[]; null={x}>", Undefined, ""},
        { "<[]:{it | x}>", Undefined, ""},
        { "<[[],[]]:{it| x}>", Undefined, ""},
        { "<[]:t()>", Undefined, "" },
        { "<[,,,]; null={x}>", Undefined, "xxxx" }
    };

    public static readonly TheoryData<string,object?,string> singleValuedTests = new() {
        { "<x>", Undefined, "" },
        { "<x>", null, "" },
        { "<x>", "", "" },
        { "<x>", ListZero, "" },

        { "<x:t()>", Undefined, "" },
        { "<x:t()>", null, "" },
        { "<x:t()>", "", "" },
        { "<x:t()>", ListZero, "" },

        { "<x; null={y}>", Undefined, "y" },
        { "<x; null={y}>", null, "y" },
        { "<x; null={y}>", "", "" },
        { "<x; null={y}>", ListZero, "" },

        { "<x:t(); null={y}>", Undefined, "y" },
        { "<x:t(); null={y}>", null, "y" },
        { "<x:t(); null={y}>", "", "" },
        { "<x:t(); null={y}>", ListZero, "" },

        { "<if(x)>y<endif>", Undefined, "" },
        { "<if(x)>y<endif>", null, "" },
        { "<if(x)>y<endif>", "", "y" },
        { "<if(x)>y<endif>", ListZero, "" },

        { "<if(x)>y<else>z<endif>", Undefined, "z" },
        { "<if(x)>y<else>z<endif>", null, "z" },
        { "<if(x)>y<else>z<endif>", "", "y" },
        { "<if(x)>y<else>z<endif>", ListZero, "z" }
    };

    private static readonly string?[] LISTa = ["a"];
    private static readonly string?[] LISTab = ["a", "b"];
    private static readonly string?[] ListNull = [null];
    private static readonly string?[] ListA_null = ["a", null];
    private static readonly string?[] ListNull_B = [null, "b"];
    private static readonly string?[] ListA_null_B = ["a", null, "b"];

    public static readonly TheoryData<string,object?,string> multiValuedTests = new() {
        { "<x>", ListZero,      "" },
        { "<x>", LISTa,        "a" },
        { "<x>", LISTab,       "ab" },
        { "<x>", ListNull,     "" },
        { "<x>", ListNull_B,   "b" },
        { "<x>", ListA_null,   "a" },
        { "<x>", ListA_null_B, "ab" },

        { "<x; null={y}>", ListZero,     "" },
        { "<x; null={y}>", LISTa,        "a" },
        { "<x; null={y}>", LISTab,       "ab" },
        { "<x; null={y}>", ListNull,     "y" },
        { "<x; null={y}>", ListNull_B,   "yb" },
        { "<x; null={y}>", ListA_null,   "ay" },
        { "<x; null={y}>", ListA_null_B, "ayb" },

        { "<x; separator={,}>", ListZero,     "" },
        { "<x; separator={,}>", LISTa,        "a" },
        { "<x; separator={,}>", LISTab,       "a,b" },
        { "<x; separator={,}>", ListNull,     "" },
        { "<x; separator={,}>", ListNull_B,   "b" },
        { "<x; separator={,}>", ListA_null,   "a" },
        { "<x; separator={,}>", ListA_null_B, "a,b" },

        { "<x; null={y}, separator={,}>", ListZero,     "" },
        { "<x; null={y}, separator={,}>", LISTa,        "a" },
        { "<x; null={y}, separator={,}>", LISTab,       "a,b" },
        { "<x; null={y}, separator={,}>", ListNull,     "y" },
        { "<x; null={y}, separator={,}>", ListNull_B,   "y,b" },
        { "<x; null={y}, separator={,}>", ListA_null,   "a,y" },
        { "<x; null={y}, separator={,}>", ListA_null_B, "a,y,b" },

        { "<if(x)>y<endif>", ListZero,     "" },
        { "<if(x)>y<endif>", LISTa,        "y" },
        { "<if(x)>y<endif>", LISTab,       "y" },
        { "<if(x)>y<endif>", ListNull,     "y" },
        { "<if(x)>y<endif>", ListNull_B,   "y" },
        { "<if(x)>y<endif>", ListA_null,   "y" },
        { "<if(x)>y<endif>", ListA_null_B, "y" },

        { "<x:{it | <it>}>", ListZero,        "" },
        { "<x:{it | <it>}>", LISTa,        "a" },
        { "<x:{it | <it>}>", LISTab,       "ab" },
        { "<x:{it | <it>}>", ListNull,     "" },
        { "<x:{it | <it>}>", ListNull_B,   "b" },
        { "<x:{it | <it>}>", ListA_null,   "a" },
        { "<x:{it | <it>}>", ListA_null_B, "ab" },

        { "<x:{it | <it>}; null={y}>", ListZero,     "" },
        { "<x:{it | <it>}; null={y}>", LISTa,        "a" },
        { "<x:{it | <it>}; null={y}>", LISTab,       "ab" },
        { "<x:{it | <it>}; null={y}>", ListNull,     "y" },
        { "<x:{it | <it>}; null={y}>", ListNull_B,   "yb" },
        { "<x:{it | <it>}; null={y}>", ListA_null,   "ay" },
        { "<x:{it | <it>}; null={y}>", ListA_null_B, "ayb" },

        { "<x:{it | <i>.<it>}>", ListZero,     "" },
        { "<x:{it | <i>.<it>}>", LISTa,        "1.a" },
        { "<x:{it | <i>.<it>}>", LISTab,       "1.a2.b" },
        { "<x:{it | <i>.<it>}>", ListNull,     "" },
        { "<x:{it | <i>.<it>}>", ListNull_B,   "1.b" },
        { "<x:{it | <i>.<it>}>", ListA_null,   "1.a" },
        { "<x:{it | <i>.<it>}>", ListA_null_B, "1.a2.b" },

        { "<x:{it | <i>.<it>}; null={y}>", ListZero,     "" },
        { "<x:{it | <i>.<it>}; null={y}>", LISTa,        "1.a" },
        { "<x:{it | <i>.<it>}; null={y}>", LISTab,       "1.a2.b" },
        { "<x:{it | <i>.<it>}; null={y}>", ListNull,     "y" },
        { "<x:{it | <i>.<it>}; null={y}>", ListNull_B,   "y1.b" },
        { "<x:{it | <i>.<it>}; null={y}>", ListA_null,   "1.ay" },
        { "<x:{it | <i>.<it>}; null={y}>", ListA_null_B, "1.ay2.b" },

        { "<x:{it | x<if(!it)>y<endif>}; null={z}>", ListZero,     "" },
        { "<x:{it | x<if(!it)>y<endif>}; null={z}>", LISTa,        "x" },
        { "<x:{it | x<if(!it)>y<endif>}; null={z}>", LISTab,       "xx" },
        { "<x:{it | x<if(!it)>y<endif>}; null={z}>", ListNull,     "z" },
        { "<x:{it | x<if(!it)>y<endif>}; null={z}>", ListNull_B,   "zx" },
        { "<x:{it | x<if(!it)>y<endif>}; null={z}>", ListA_null,   "xz" },
        { "<x:{it | x<if(!it)>y<endif>}; null={z}>", ListA_null_B, "xzx" },

        { "<x:t():u(); null={y}>", ListZero,     "" },
        { "<x:t():u(); null={y}>", LISTa,        "a" },
        { "<x:t():u(); null={y}>", LISTab,       "ab" },
        { "<x:t():u(); null={y}>", ListNull,     "y" },
        { "<x:t():u(); null={y}>", ListNull_B,   "yb" },
        { "<x:t():u(); null={y}>", ListA_null,   "ay" },
        { "<x:t():u(); null={y}>", ListA_null_B, "ayb" }
    };

    [Theory]
    [MemberData(nameof(listTestData))]
    public void TestLists(string template, object obj, string expected) => TestTheory(template, obj, expected);

    [Theory]
    [MemberData(nameof(singleValuedTests))]
    public void TestSingleValued(string template, object? obj, string expected) => TestTheory(template, obj, expected);

    [Theory]
    [MemberData(nameof(multiValuedTests))]
    public void TestMultipleValued(string template, object? obj, string expected) => TestTheory(template, obj, expected);

    private void TestTheory(string template, object? obj, string expected) {
        var vars = MakeRuntimeVariables();
        if (obj != Undefined) {
            vars.Add("x", obj);
        }
        var ctx = MakeRuntimeContext(runtimeVars: vars);
        UseAdditionalTemplates("""
            t(x) ::= "<x>"
            u(x) ::= "<x>"
            """);
        var result = Render(template, ["x"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestSeparatorWithNullFirstValue() {
        const string template = "hi <name; separator=\", \">!";
        // null is added to list, but ignored in iteration
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(
            ("name", null), ("name", "Tom"), ("name", "Sumana")));
        const string expected = "hi Tom, Sumana!";
        var result = Render(template, ["name"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestTemplateAppliedToNullIsEmpty() {
        const string template = "<name:t()>";
        // null is added to list, but ignored in iteration
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("name", null)));
        UseAdditionalTemplates("""
            t(x) ::= "<x>"
            """);
        var result = Render(template, ["name", "t"], ctx);
        Assert.Equal(string.Empty, result);
    }

    [Fact]
    public void TestTemplateAppliedToMissingValueIsEmpty() {
        const string template = "<name:t()>";
        var ctx = MakeRuntimeContext();
        UseAdditionalTemplates("""
            t(x) ::= "<x>"
            """);
        var result = Render(template, ["name"], ctx);
        Assert.Equal(string.Empty, result);
    }

    [Fact]
    public void TestSeparatorWithNull2ndValue() {
        const string template = "hi <name; separator=\", \">!";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(
            ("name", "Ter"), ("name", null), ("name", "Sumana")));
        const string expected = "hi Ter, Sumana!";
        var result = Render(template, ["name"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestSeparatorWithNullLastValue() {
        const string template = "hi <name; separator=\", \">!";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(
            ("name", "Ter"), ("name", "Tom"), ("name", null)));
        const string expected = "hi Ter, Tom!";
        var result = Render(template, ["name"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestSeparatorWithTwoNullValuesInRow() {
        const string template = "hi <name; separator=\", \">!";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(
            ("name", "Ter"),
            ("name", "Tom"),
            ("name", null),
            ("name", null),
            ("name", "Sri")));
        const string expected = "hi Ter, Tom, Sri!";
        var result = Render(template, ["name"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestTwoNullValues() {
        const string template = "hi <name; null=\"x\">!";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("name", null), ("name", null)));
        const string expected = "hi xx!";
        var result = Render(template, ["name"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestNullListItemNotCountedForIteratorIndex() {
        const string template = "<name:{n | <i>:<n>}>";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(
            ("name", "Ter"), ("name", null), ("name", null), ("name", "Jesse")));
        const string expected = "1:Ter2:Jesse";
        var result = Render(template, ["name"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestSizeZeroButNonNullListGetsNoOutput() {
        const string template = """
            begin
            <users>
            end
            """;
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("users", null)));
        var expecting = "begin" + Environment.NewLine + "end";
        var result = Render(template, ["users"], ctx);
        Assert.Equal(expecting, result);
    }

    [Fact]
    public void TestNullListGetsNoOutput() {
        const string template = """
            begin
            <users:{u | name: <u>}; separator=", ">
            end
            """;
        var ctx = MakeRuntimeContext();
        var expecting = $"begin{Environment.NewLine}end";
        var result = Render(template, [], ctx, expectErrors: true);
        Assert.Equal(expecting, result);
        Assert.Equal(["attribute users isn't defined"], Errors);
    }

    [Fact]
    public void TestEmptyListGetsNoOutput() {
        const string template = """
            begin
            <users:{u | name: <u>}; separator=", ">
            end
            """;
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("users", new List<string>())));
        var expecting = "begin" + Environment.NewLine + "end";
        var result = Render(template, ["users"], ctx);
        Assert.Equal(expecting, result);
    }

    [Fact]
    public void TestMissingDictionaryValue() {
        const string template = "<m.foo>";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("m", new Dictionary<string,string>())));
        var result = Render(template, ["m"], ctx);
        Assert.Equal(string.Empty, result);
    }

    [Fact]
    public void TestMissingDictionaryValue2() {
        const string template = "<if(m.foo)>[<m.foo>]<endif>";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("m", new Dictionary<string,string>())));
        var result = Render(template, ["m"], ctx);
        Assert.Equal(string.Empty, result);
    }

    [Fact]
    public void TestMissingDictionaryValue3() {
        const string template = "<if(m.foo)>[<m.foo>]<endif>";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(
            ("m", new Dictionary<string,string?> { { "foo", null } })));
        var result = Render(template, ["m"], ctx);
        Assert.Equal(string.Empty, result);
    }

    [Fact]
    public void TestSeparatorEmittedForEmptyIteratorValue() {
        const string template = "<values:{v|<if(v)>x<endif>}; separator=\" \">";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("values", new[] { true, false, true })));
        const string expecting = "x  x";
        var result = Render(template, ["values"], ctx);
        Assert.Equal(expecting, result);
    }

    [Fact]
    public void TestSeparatorEmittedForEmptyIteratorValueList() {
        const string templates = """
            filter ::= ["b":null, default: key]
            t() ::= <%<["a", "b", "c", "b"]:{it | <filter.(it)>}; separator=",">%>
            """;
        var group = ParseGroup(templates);
        var st = group.FindTemplate("t");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext();
        const string expecting = "a,,c,";
        var result = Render(st, ctx);
        Assert.Equal(expecting, result);
    }

    [Fact]
    public void TestSeparatorEmittedForEmptyIteratorValue2() {
        const string template = "<values; separator=\" \">";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("values", new[] { "x", string.Empty, "y" })));
        const string expecting = "x  y";
        var result = Render(template, ["values"], ctx);
        Assert.Equal(expecting, result);
    }

}
