namespace Test_StringTemplate5;

public class TestFunctions : AbstractParserTester {

    public TestFunctions(ITestOutputHelper output) : base(output) {
    }

    public static readonly TheoryDataRow<string?[]?,string,string>[] firstAndLastData = [
        new (null, "", ""),
        new ([], "", ""),
        new (["Ter", "Tom", "Sriram"], "Ter", "Sriram"),
        new (["Tom"], "Tom", "Tom")
    ];

    [Theory]
    [MemberData(nameof(firstAndLastData))]
    public void TestFirstLast(string?[]? input, string expectedFirst, string expectedLast) {
        const string templateFirst = "<first(names)>";
        const string templateLast = "<last(names)>";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("names", input)));
        var resultFirst = Render(templateFirst, ["names"], ctx);
        Assert.Equal(expectedFirst, resultFirst);
        var resultLast = Render(templateLast, ["names"], ctx);
        Assert.Equal(expectedLast, resultLast);
    }

    [Theory]
    [MemberData(nameof(firstAndLastData))]
    public void TestFirstLastEnum(string?[]? input, string expectedFirst, string expectedLast) {
        const string templateFirst = "<first(names)>";
        const string templateLast = "<last(names)>";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("names", AsEnumerable(input))));
        var resultFirst = Render(templateFirst, ["names"], ctx);
        Assert.Equal(expectedFirst, resultFirst);
        var resultLast = Render(templateLast, ["names"], ctx);
        Assert.Equal(expectedLast, resultLast);
    }

    public static readonly TheoryDataRow<string?[]?,int,int>[] lengthData = [
        new (null, 0, 0),
        new ([], 0, 0),
        new (["Ter", "Tom", "Sriram"],3, 3),
        new (["Tom"], 1, 1),
        new (["Tom", null], 2, 1),
        new ([null, "Tom", null], 3, 1),
        new ([null, null, null], 3, 0),
    ];

    [Theory]
    [MemberData(nameof(lengthData))]
    public void TestLength(string?[]? input, int expectedAll, int expectedStripped) {
        const string templateAll = "<length(names)>";
        const string templateStrip = "<length(strip(names))>";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("names", input)));
        var resultAll = Render(templateAll, ["names"], ctx);
        Assert.Equal($"{expectedAll}", resultAll);
        var resultStrip = Render(templateStrip, ["names"], ctx);
        Assert.Equal($"{expectedStripped}", resultStrip);
    }

    [Theory]
    [MemberData(nameof(lengthData))]
    public void TestLengthEnum(string?[]? input, int expectedAll, int expectedStripped) {
        const string templateAll = "<length(names)>";
        const string templateStrip = "<length(strip(names))>";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("names", AsEnumerable(input))));
        var resultAll = Render(templateAll, ["names"], ctx);
        Assert.Equal($"{expectedAll}", resultAll);
        var resultStrip = Render(templateStrip, ["names"], ctx);
        Assert.Equal($"{expectedStripped}", resultStrip);
    }

    [Fact]
    public void TestLengthNotEnumerable() {
        const string template = "<length(names)>";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("names", 5)));
        var result = Render(template, ["names"], ctx);
        Assert.Equal("1", result);
        ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("names", "Ter")));
        result = Render(template, ["names"], ctx);
        Assert.Equal("1", result);
    }

    [Fact]
    public void TestLengthEnumerator() {
        const string template = "<length(names)>";
        string[] names = ["Ter", "Tom"];
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("names", names.GetEnumerator())));
        var resultAll = Render(template, ["names"], ctx);
        Assert.Equal("2", resultAll);
    }

    public static readonly TheoryDataRow<string?[]?,string,string>[] truncAndRestData = [
        new (null, "", ""),
        new ([], "", ""),
        new (["Ter", "Tom", "Sriram"], "Ter, Tom", "Tom, Sriram"),
        new (["Tom"], "", "")
    ];

    [Theory]
    [MemberData(nameof(truncAndRestData))]
    public void TestTruncRest(string?[]? input, string expectedFirst, string expectedLast) {
        const string templateTrunc = "<trunc(names); separator=\", \">";
        const string templateRest = "<rest(names); separator=\", \">";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("names", input)));
        var resultTrunc = Render(templateTrunc, ["names"], ctx);
        Assert.Equal(expectedFirst, resultTrunc);
        var resultRest = Render(templateRest, ["names"], ctx);
        Assert.Equal(expectedLast, resultRest);
    }

    [Theory]
    [MemberData(nameof(truncAndRestData))]
    public void TestTruncRestEnum(string?[]? input, string expectedFirst, string expectedLast) {
        const string templateTrunc = "<trunc(names); separator=\", \">";
        const string templateRest = "<rest(names); separator=\", \">";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("names", AsEnumerable(input))));
        var resultTrunc = Render(templateTrunc, ["names"], ctx);
        Assert.Equal(expectedFirst, resultTrunc);
        var resultRest = Render(templateRest, ["names"], ctx);
        Assert.Equal(expectedLast, resultRest);
    }

    public static readonly TheoryDataRow<string?[]?,string>[] stripData = [
        new (null, ""),
        new ([], ""),
        new ([null], ""),
        new ([null, null, null], ""),
        new ([null, "Tom", null, null, "Sriram", null], "Tom, Sriram"),
        new ([null, "Tom", null, null, "Sriram"], "Tom, Sriram"),
        new (["Tom", null, null, "Sriram", null], "Tom, Sriram"),
        new (["Tom"], "Tom")
    ];

    [Theory]
    [MemberData(nameof(stripData))]
    public void TestStrip(string?[]? input, string expected) {
        const string template = "<strip(names); separator=\", \">";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("names", input)));
        var resultTrunc = Render(template, ["names"], ctx);
        Assert.Equal(expected, resultTrunc);
    }

    [Theory]
    [MemberData(nameof(stripData))]
    public void TestStripEnum(string?[]? input, string expected) {
        const string template = "<strip(names); separator=\", \">";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("names", AsEnumerable(input))));
        var resultTrunc = Render(template, ["names"], ctx);
        Assert.Equal(expected, resultTrunc);
    }

    [Fact]
    public void TestStripOp() {
        const string template = "<strip(names); null=\"n/a\">";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(
            ("names", null),
            ("names", "Tom"),
            ("names", null),
            ("names", null),
            ("names", "Sriram"),
            ("names", null)));
        const string expected = "TomSriram";
        var result = Render(template, ["names"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestCombinedOp() {
        // replace first of yours with first of mine
        const string template = "<[first(mine),rest(yours)]; separator=\", \">";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(
            ("mine", "1"),
            ("mine", "2"),
            ("mine", "3"),
            ("yours", "a"),
            ("yours", "b")));
        const string expected = "1, b";
        var result = Render(template, ["mine", "yours"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestCombinedOpList() {
        // replace first of yours with first of mine
        const string template = "<[first(mine),rest(yours)]; separator=\", \">";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(
            ("mine", new List<string>(["1", "2", "3"])),
            ("yours", "a"),
            ("yours", "b")));
        const string expected = "1, b";
        var result = Render(template, ["mine", "yours"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestCombinedOpArray() {
        // replace first of yours with first of mine
        const string template = "<[first(mine),rest(yours)]; separator=\", \">";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(
            ("mine", new[] { "1", "2", "3" }),
            ("yours", "a"),
            ("yours", "b")));
        const string expected = "1, b";
        var result = Render(template, ["mine", "yours"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestCombinedOpPrimitiveArray() {
        // replace first of yours with first of mine
        const string template = "<[first(mine),rest(yours)]; separator=\", \">";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(
            ("mine", new[] { 1, 2, 3 }),
            ("yours", "a"),
            ("yours", "b")));
        const string expected = "1, b";
        var result = Render(template, ["mine", "yours"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestCatListAndSingleAttribute() {
        // replace first of yours with first of mine
        const string template = "<[mine,yours]; separator=\", \">";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(
            ("mine", "1"),
            ("mine", "2"),
            ("mine", "3"),
            ("yours", "a")));
        const string expected = "1, 2, 3, a";
        var result = Render(template, ["mine", "yours"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestCatListAndSingleAttribute2() {
        // replace first of yours with first of mine
        const string template = "<[mine,yours]; separator=\", \">";
        var ctx = MakeRuntimeContext(
            runtimeVars: MakeRuntimeVariables(("mine", new List<string>(["1", "2", "3"])), ("yours", "a")));
        const string expected = "1, 2, 3, a";
        var result = Render(template, ["mine", "yours"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestCatArrayAndSingleAttribute() {
        // replace first of yours with first of mine
        const string template = "<[mine,yours]; separator=\", \">";
        var ctx = MakeRuntimeContext(
            runtimeVars: MakeRuntimeVariables(("mine", new[] { "1", "2", "3" }), ("yours", "a")));
        const string expected = "1, 2, 3, a";
        var result = Render(template, ["mine", "yours"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestCatPrimitiveArrayAndSingleAttribute() {
        // replace first of yours with first of mine
        const string template = "<[mine,yours]; separator=\", \">";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("mine", new[] { 1, 2, 3 }), ("yours", "a")));
        const string expected = "1, 2, 3, a";
        var result = Render(template, ["mine", "yours"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestCatListAndEmptyAttributes() {
        // + is overloaded to be cat strings and cat lists so the
        // two operands (from left to right) determine which way it
        // goes.  In this case, x+mine is a list so everything from their
        // to the right becomes list cat.
        const string template = "<[x,mine,y,yours,z]; separator=\", \">";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(
            ("mine", "1"),
            ("mine", "2"),
            ("mine", "3"),
            ("yours", "a")));
        const string expected = "1, 2, 3, a";
        var result = Render(template, ["mine", "yours"], ctx, expectErrors: true);
        Assert.Equal(expected, result);
        string[] expectedErrors = [
            "attribute x isn't defined",
            "attribute y isn't defined",
            "attribute z isn't defined"
        ];
        Assert.Equal(expectedErrors, Errors);
    }

    [Fact]
    public void TestCatListAndEmptyAttributes2() {
        // + is overloaded to be cat strings and cat lists so the
        // two operands (from left to right) determine which way it
        // goes.  In this case, x+mine is a list so everything from their
        // to the right becomes list cat.
        const string template = "<[x,mine,y,yours,z]; separator=\", \">";
        var ctx = MakeRuntimeContext(
            runtimeVars: MakeRuntimeVariables(("mine", new List<string>(["1", "2", "3"])), ("yours", "a")));
        const string expected = "1, 2, 3, a";
        var result = Render(template, ["mine", "yours"], ctx, expectErrors: true);
        Assert.Equal(expected, result);
        string[] expectErrors = [
            "attribute x isn't defined",
            "attribute y isn't defined",
            "attribute z isn't defined"
        ];
        Assert.Equal(expectErrors, Errors);
    }

    [Fact]
    public void TestCatArrayAndEmptyAttributes2() {
        // + is overloaded to be cat strings and cat lists so the
        // two operands (from left to right) determine which way it
        // goes.  In this case, x+mine is a list so everything from their
        // to the right becomes list cat.
        const string template = "<[x,mine,y,yours,z]; separator=\", \">";
        var ctx = MakeRuntimeContext(
            runtimeVars: MakeRuntimeVariables(("mine", new[] { "1", "2", "3" }), ("yours", "a")));
        const string expected = "1, 2, 3, a";
        var result = Render(template, ["mine", "yours"], ctx, expectErrors: true);
        Assert.Equal(expected, result);
        string[] expectErrors = [
            "attribute x isn't defined",
            "attribute y isn't defined",
            "attribute z isn't defined"
        ];
        Assert.Equal(expectErrors, Errors);
    }

    [Fact]
    public void TestCatPrimitiveArrayAndEmptyAttributes() {
        // + is overloaded to be cat strings and cat lists so the
        // two operands (from left to right) determine which way it
        // goes.  In this case, x+mine is a list so everything from their
        // to the right becomes list cat.
        const string template = "<[x,mine,y,yours,z]; separator=\", \">";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("mine", new[] { 1, 2, 3 }), ("yours", "a")));
        const string expected = "1, 2, 3, a";
        var result = Render(template, ["mine", "yours"], ctx, expectErrors: true);
        Assert.Equal(expected, result);
        string[] expectErrors = [
            "attribute x isn't defined",
            "attribute y isn't defined",
            "attribute z isn't defined"
        ];
        Assert.Equal(expectErrors, Errors);
    }

    [Fact]
    public void TestNestedOp() {
        const string template = "<first(rest(names))>"; // gets 2nd element;
        var ctx = MakeRuntimeContext(
            runtimeVars: MakeRuntimeVariables(("names", "Ter"), ("names", "Tom"), ("names", "Sriram")));
        const string expected = "Tom";
        var result = Render(template, ["names"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestNestedOpList() {
        const string template = "<first(rest(names))>"; // gets 2nd element;
        var ctx = MakeRuntimeContext(
            runtimeVars: MakeRuntimeVariables(("names", new List<string>(["Ter", "Tom", "Sriram"]))));
        const string expected = "Tom";
        var result = Render(template, ["names"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestNestedOpArray() {
        const string template = "<first(rest(names))>"; // gets 2nd element;
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("names", new[] { "Ter", "Tom", "Sriram" })));
        const string expected = "Tom";
        var result = Render(template, ["names"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestNestedOpPrimitiveArray() {
        const string template = "<first(rest(names))>"; // gets 2nd element;
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("names", new[] { 0, 1, 2 })));
        const string expected = "1";
        var result = Render(template, ["names"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestRepeatedRestOp() {
        const string template = "<rest(names)>, <rest(names)>"; // gets 2nd element;
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("names", "Ter"), ("names", "Tom")));
        const string expected = "Tom, Tom";
        var result = Render(template, ["names"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestRepeatedRestOpList() {
        const string template = "<rest(names)>, <rest(names)>"; // gets 2nd element;
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("names", new List<string>(["Ter", "Tom"]))));
        const string expected = "Tom, Tom";
        var result = Render(template, ["names"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestRepeatedRestOpArray() {
        const string template = "<rest(names)>, <rest(names)>"; // gets 2nd element;
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("names", new[] { "Ter", "Tom" })));
        const string expected = "Tom, Tom";
        var result = Render(template, ["names"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestRepeatedRestOpPrimitiveArray() {
        const string template = "<rest(names)>, <rest(names)>"; // gets 2nd element;
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("names", new[] { 0, 1 })));
        const string expected = "1, 1";
        var result = Render(template, ["names"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestIncomingLists() {
        const string template = "<rest(names)>, <rest(names)>"; // gets 2nd element;
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("names", "Ter"), ("names", "Tom")));
        const string expected = "Tom, Tom";
        var result = Render(template, ["names"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestFirstWithCatAttribute() {
        const string template = "<first([names,phones])>";
        var ctx = MakeRuntimeContext(
            runtimeVars: MakeRuntimeVariables(("names", "Ter"), ("names", "Tom"), ("phones", "1"), ("phones", "2")));
        const string expected = "Ter";
        var result = Render(template, ["names", "phones"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestFirstWithListOfMaps() {
        const string template = "<first(maps).Ter>";
        IDictionary<string,string> m1 = new Dictionary<string,string>();
        IDictionary<string,string> m2 = new Dictionary<string,string>();
        m1["Ter"] = "x5707";
        m2["Tom"] = "x5332";
        var vars = MakeRuntimeVariables(("maps", m1), ("maps", m2));
        var ctx = MakeRuntimeContext(runtimeVars: vars);
        const string expected1 = "x5707";
        var result = Render(template, ["maps"], ctx);
        Assert.Equal(expected1, result);
        List<IDictionary<string,string>> list = [m1, m2];
        vars.Remove("maps").Add("maps", list);
        const string expected2 = "x5707";
        result = Render(template, ["maps"], ctx);
        Assert.Equal(expected2, result);
    }

    [Fact]
    public void TestFirstWithListOfMaps2() {
        const string template = "<first(maps):{ m | <m>!}>";
        IDictionary<string,string> m1 = new Dictionary<string,string>();
        IDictionary<string,string> m2 = new Dictionary<string,string>();
        m1["Ter"] = "x5707";
        m2["Tom"] = "x5332";
        var vars = MakeRuntimeVariables(("maps", m1), ("maps", m2));
        var ctx = MakeRuntimeContext(runtimeVars: vars);
        const string expected = "Ter!";
        var result = Render(template, ["maps"], ctx);
        Assert.Equal(expected, result);
        List<IDictionary<string,string>> list = [m1, m2];
        vars.Remove("maps").Add("maps", list);
        result = Render(template, ["maps"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestTrim() {
        const string template = "<trim(name)>";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("name", " Ter  \n")));
        const string expected = "Ter";
        var result = Render(template, ["name"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestTrimNull() {
        const string template = "<trim(name)>";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("name", null)));
        var result = Render(template, ["name"], ctx);
        Assert.Equal(string.Empty, result);
    }

    [Fact]
    public void TestTrimNonStringError() {
        const string template = "<trim(name)>";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("name", 12345)));
        var result = Render(template, ["name"], ctx, expectErrors: true);
        Assert.Equal(string.Empty, result);
        Assert.Equal(["function trim expects a string not System.Int32"], Errors);
    }

    [Fact]
    public void TestStrlen() {
        const string template = "<strlen(name)>";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("name", "012345")));
        const string expected = "6";
        var result = Render(template, ["name"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestStrlenNonStringError() {
        const string template = "<strlen(name)>";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("name", 12345)));
        const string expected = "0";
        var result = Render(template, ["name"], ctx, expectErrors: true);
        Assert.Equal(expected, result);
        Assert.Equal(["function strlen expects a string not System.Int32"], Errors);
    }

    [Fact]
    public void TestReversNull() {
        const string template = "<reverse(names); separator=\", \">";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("names", null)));
        var result = Render(template, ["names"], ctx);
        Assert.Equal(String.Empty, result);
    }

    [Fact]
    public void TestReverse() {
        const string template = "<reverse(names); separator=\", \">";
        var ctx = MakeRuntimeContext(
            runtimeVars: MakeRuntimeVariables(("names", "Ter"), ("names", "Tom"), ("names", "Sriram")));
        const string expected = "Sriram, Tom, Ter";
        var result = Render(template, ["names"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestReverseList() {
        const string template = "<reverse(names); separator=\", \">";
        var ctx = MakeRuntimeContext(
            runtimeVars: MakeRuntimeVariables(("names", new List<string>(["Ter", "Tom", "Sriram"]))));
        const string expected = "Sriram, Tom, Ter";
        var result = Render(template, ["names"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestReverseArray() {
        const string template = "<reverse(names); separator=\", \">";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("names", new[] { "Ter", "Tom", "Sriram" })));
        const string expected = "Sriram, Tom, Ter";
        var result = Render(template, ["names"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestReversePrimitiveArray() {
        const string template = "<reverse(names); separator=\", \">";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("names", new[] { 0, 1, 2 })));
        const string expected = "2, 1, 0";
        var result = Render(template, ["names"], ctx);
        Assert.Equal(expected, result);
    }

    public static TheoryData<string,string> builtinErrorData =
        new MatrixTheoryData<string,string>(
            ["first", "last", "rest", "trunc", "strip", "trim", "length", "strlen", "reverse"],
            ["", "x, y", "a=x", "..."]
        );

    [Theory]
    [MemberData(nameof(builtinErrorData))]
    public void TestInvalidArgListError(string function, string arguments) {
        var template = $"<{function}({arguments})>";
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("x", "x"), ("y", "y")));
        var result = Render(template, ["x", "y"], ctx, expectErrors: true);
        Assert.Equal(string.Empty, result);
        Assert.Equal([$"<anonymous> 0:1: function {function} expects a single argument"], Errors);
    }

    private static IEnumerable<string?> AsEnumerable(string?[]? array) {
        foreach (var s in array ?? []) {
            yield return s;
        }
    }

}
