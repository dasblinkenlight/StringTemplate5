namespace Test_StringTemplate5;

public class TestFunctions : AbstractParserTester {

    public TestFunctions(ITestOutputHelper output) : base(output) {
    }

    [Fact]
    public void TestFirst() {
        const string template = "<first(names)>";
        List<string> names = ["Ter", "Tom"];
        var ctx = MakeRuntimeContext().WithAttributes(("names", names));
        const string expected = "Ter";
        var result = Render(template, ["names"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestLength() {
        const string template = "<length(names)>";
        List<string> names = ["Ter", "Tom"];
        var ctx = MakeRuntimeContext().WithAttributes(("names", names));
        const string expected = "2";
        var result = Render(template, ["names"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestLengthWithNullValues() {
        const string template = "<length(names)>";
        List<string?> names = ["Ter", null, "Tom", null];
        var ctx = MakeRuntimeContext().WithAttributes(("names", names));
        const string expected = "4";
        var result = Render(template, ["names"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestFirstOp() {
        const string template = "<first(names)>";
        var ctx = MakeRuntimeContext().WithAttributes(("names", "Ter"),("names", "Tom"),("names", "Sriram"));
        const string expected = "Ter";
        var result = Render(template, ["names"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestFirstOpList() {
        const string template = "<first(names)>";
        var ctx = MakeRuntimeContext().WithAttributes(("names", new List<string>(["Ter", "Tom", "Sriram"])));
        const string expected = "Ter";
        var result = Render(template, ["names"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestFirstOpArray() {
        const string template = "<first(names)>";
        var ctx = MakeRuntimeContext().WithAttributes(("names", new[] { "Ter", "Tom", "Sriram" }));
        const string expected = "Ter";
        var result = Render(template, ["names"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestFirstOpPrimitiveArray() {
        const string template = "<first(names)>";
        var ctx = MakeRuntimeContext().WithAttributes(("names", new[] { 0, 1, 2 }));
        const string expected = "0";
        var result = Render(template, ["names"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestTruncOp() {
        const string template = "<trunc(names); separator=\", \">";
        var ctx = MakeRuntimeContext().WithAttributes(("names", "Ter"), ("names", "Tom"), ("names", "Sriram"));
        const string expected = "Ter, Tom";
        var result = Render(template, ["names"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestTruncOpList() {
        const string template = "<trunc(names); separator=\", \">";
        var ctx = MakeRuntimeContext().WithAttributes(("names", new List<string>(["Ter", "Tom", "Sriram"])));
        const string expected = "Ter, Tom";
        var result = Render(template, ["names"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestTruncOpArray() {
        const string template = "<trunc(names); separator=\", \">";
        var ctx = MakeRuntimeContext().WithAttributes(("names", new[] { "Ter", "Tom", "Sriram" }));
        const string expected = "Ter, Tom";
        var result = Render(template, ["names"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestTruncOpPrimitiveArray() {
        const string template = "<trunc(names); separator=\", \">";
        var ctx = MakeRuntimeContext().WithAttributes(("names", new[] { 0, 1, 2 }));
        const string expected = "0, 1";
        var result = Render(template, ["names"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestRestOp() {
        const string template = "<rest(names); separator=\", \">";
        var ctx = MakeRuntimeContext().WithAttributes(("names", "Ter"), ("names", "Tom"), ("names", "Sriram"));
        const string expected = "Tom, Sriram";
        var result = Render(template, ["names"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestRestOpList() {
        const string template = "<rest(names); separator=\", \">";
        var ctx = MakeRuntimeContext().WithAttributes(("names", new List<string>(["Ter", "Tom", "Sriram"])));
        const string expected = "Tom, Sriram";
        var result = Render(template, ["names"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestRestOpArray() {
        const string template = "<rest(names); separator=\", \">";
        var ctx = MakeRuntimeContext().WithAttributes(("names", new[] { "Ter", "Tom", "Sriram" }));
        const string expected = "Tom, Sriram";
        var result = Render(template, ["names"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestRestOpPrimitiveArray() {
        const string template = "<rest(names); separator=\", \">";
        var ctx = MakeRuntimeContext().WithAttributes(("names", new[] { 0, 1, 2 }));
        const string expected = "1, 2";
        var result = Render(template, ["names"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestRestOpEmptyList() {
        const string template = "<rest(names); separator=\", \">";
        var ctx = MakeRuntimeContext().WithAttributes(("names", new List<string>()));
        var result = Render(template, ["names"], ctx);
        Assert.Equal(string.Empty, result);
    }

    [Fact]
    public void TestRestOpEmptyArray() {
        const string template = "<rest(names); separator=\", \">";
        var ctx = MakeRuntimeContext().WithAttributes(("names", Array.Empty<string>()));
        var result = Render(template, ["names"], ctx);
        Assert.Equal(string.Empty, result);
    }

    [Fact]
    public void TestRestOpEmptyPrimitiveArray() {
        const string template = "<rest(names); separator=\", \">";
        var ctx = MakeRuntimeContext().WithAttributes(("names", Array.Empty<int>()));
        var result = Render(template, ["names"], ctx);
        Assert.Equal(string.Empty, result);
    }

    [Fact]
    public void TestLastOp() {
        const string template = "<last(names)>";
        var ctx = MakeRuntimeContext().WithAttributes(("names", "Ter"), ("names", "Tom"), ("names", "Sriram"));
        const string expected = "Sriram";
        var result = Render(template, ["names"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestLastOpList() {
        const string template = "<last(names)>";
        var ctx = MakeRuntimeContext().WithAttributes(("names", new List<string>(["Ter", "Tom", "Sriram"])));
        const string expected = "Sriram";
        var result = Render(template, ["names"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestLastOpArray() {
        const string template = "<last(names)>";
        var ctx = MakeRuntimeContext().WithAttributes(("names", new[] { "Ter", "Tom", "Sriram" }));
        const string expected = "Sriram";
        var result = Render(template, ["names"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestLastOpPrimitiveArray() {
        const string template = "<last(names)>";
        var ctx = MakeRuntimeContext().WithAttributes(("names", new[] { 0, 1, 2 }));
        const string expected = "2";
        var result = Render(template, ["names"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestStripOp() {
        const string template = "<strip(names); null=\"n/a\">";
        var ctx = MakeRuntimeContext().WithAttributes(
            ("names", null),
            ("names", "Tom"),
            ("names", null),
            ("names", null),
            ("names", "Sriram"),
            ("names", null));
        const string expected = "TomSriram";
        var result = Render(template, ["names"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestStripOpList() {
        const string template = "<strip(names); null=\"n/a\">";
        var ctx = MakeRuntimeContext()
            .WithAttributes(("names", new List<string?>([null, "Tom", null, null, "Sriram", null])));
        const string expected = "TomSriram";
        var result = Render(template, ["names"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestStripOpArray() {
        const string template = "<strip(names); null=\"n/a\">";
        var ctx = MakeRuntimeContext().WithAttributes(("names", new[] { null, "Tom", null, null, "Sriram", null }));
        const string expected = "TomSriram";
        var result = Render(template, ["names"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestLengthStrip() {
        const string template = "<length(strip(names))>";
        var ctx = MakeRuntimeContext().WithAttributes(
            ("names", null),
            ("names", "Tom"),
            ("names", null),
            ("names", null),
            ("names", "Sriram"),
            ("names", null));
        const string expected = "2";
        var result = Render(template, ["names"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestLengthStripList() {
        const string template = "<length(strip(names))>";
        var ctx = MakeRuntimeContext()
            .WithAttributes(("names", new List<string?>([null, "Tom", null, null, "Sriram", null])));
        const string expected = "2";
        var result = Render(template, ["names"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestLengthStripArray() {
        const string template = "<length(strip(names))>";
        var ctx = MakeRuntimeContext().WithAttributes(("names", new[] { null, "Tom", null, null, "Sriram", null }));
        const string expected = "2";
        var result = Render(template, ["names"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestCombinedOp() {
        // replace first of yours with first of mine
        const string template = "<[first(mine),rest(yours)]; separator=\", \">";
        var ctx = MakeRuntimeContext().WithAttributes(
            ("mine", "1"),
            ("mine", "2"),
            ("mine", "3"),
            ("yours", "a"),
            ("yours", "b"));
        const string expected = "1, b";
        var result = Render(template, ["mine", "yours"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestCombinedOpList() {
        // replace first of yours with first of mine
        const string template = "<[first(mine),rest(yours)]; separator=\", \">";
        var ctx = MakeRuntimeContext().WithAttributes(
            ("mine", new List<string>(["1", "2", "3"])),
            ("yours", "a"),
            ("yours", "b"));
        const string expected = "1, b";
        var result = Render(template, ["mine", "yours"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestCombinedOpArray() {
        // replace first of yours with first of mine
        const string template = "<[first(mine),rest(yours)]; separator=\", \">";
        var ctx = MakeRuntimeContext().WithAttributes(
            ("mine", new[] { "1", "2", "3" }),
            ("yours", "a"),
            ("yours", "b")
        );
        const string expected = "1, b";
        var result = Render(template, ["mine", "yours"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestCombinedOpPrimitiveArray() {
        // replace first of yours with first of mine
        const string template = "<[first(mine),rest(yours)]; separator=\", \">";
        var ctx = MakeRuntimeContext().WithAttributes(
            ("mine", new[] { 1, 2, 3 }),
            ("yours", "a"),
            ("yours", "b")
        );
        const string expected = "1, b";
        var result = Render(template, ["mine", "yours"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestCatListAndSingleAttribute() {
        // replace first of yours with first of mine
        const string template = "<[mine,yours]; separator=\", \">";
        var ctx = MakeRuntimeContext().WithAttributes(
            ("mine", "1"),
            ("mine", "2"),
            ("mine", "3"),
            ("yours", "a"));
        const string expected = "1, 2, 3, a";
        var result = Render(template, ["mine", "yours"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestCatListAndSingleAttribute2() {
        // replace first of yours with first of mine
        const string template = "<[mine,yours]; separator=\", \">";
        var ctx = MakeRuntimeContext().WithAttributes(("mine", new List<string>(["1", "2", "3"])), ("yours", "a"));
        const string expected = "1, 2, 3, a";
        var result = Render(template, ["mine", "yours"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestCatArrayAndSingleAttribute() {
        // replace first of yours with first of mine
        const string template = "<[mine,yours]; separator=\", \">";
        var ctx = MakeRuntimeContext().WithAttributes(("mine", new[] { "1", "2", "3" }), ("yours", "a"));
        const string expected = "1, 2, 3, a";
        var result = Render(template, ["mine", "yours"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestCatPrimitiveArrayAndSingleAttribute() {
        // replace first of yours with first of mine
        const string template = "<[mine,yours]; separator=\", \">";
        var ctx = MakeRuntimeContext().WithAttributes(("mine", new[] { 1, 2, 3 }), ("yours", "a"));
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
        var ctx = MakeRuntimeContext().WithAttributes(
            ("mine", "1"),
            ("mine", "2"),
            ("mine", "3"),
            ("yours", "a")
        );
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
        var ctx = MakeRuntimeContext().WithAttributes(("mine", new List<string>(["1", "2", "3"])), ("yours", "a"));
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
        var ctx = MakeRuntimeContext().WithAttributes(("mine", new[] { "1", "2", "3" }), ("yours", "a"));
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
        var ctx = MakeRuntimeContext().WithAttributes(("mine", new[] { 1, 2, 3 }), ("yours", "a"));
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
        var ctx = MakeRuntimeContext().WithAttributes(("names", "Ter"), ("names", "Tom"), ("names", "Sriram"));
        const string expected = "Tom";
        var result = Render(template, ["names"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestNestedOpList() {
        const string template = "<first(rest(names))>"; // gets 2nd element;
        var ctx = MakeRuntimeContext().WithAttributes(("names", new List<string>(["Ter", "Tom", "Sriram"])));
        const string expected = "Tom";
        var result = Render(template, ["names"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestNestedOpArray() {
        const string template = "<first(rest(names))>"; // gets 2nd element;
        var ctx = MakeRuntimeContext().WithAttributes(("names", new[] { "Ter", "Tom", "Sriram" }));
        const string expected = "Tom";
        var result = Render(template, ["names"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestNestedOpPrimitiveArray() {
        const string template = "<first(rest(names))>"; // gets 2nd element;
        var ctx = MakeRuntimeContext().WithAttributes(("names", new[] { 0, 1, 2 }));
        const string expected = "1";
        var result = Render(template, ["names"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestFirstWithOneAttributeOp() {
        const string template = "<first(names)>";
        var ctx = MakeRuntimeContext().WithAttributes(("names", "Ter"));
        const string expected = "Ter";
        var result = Render(template, ["names"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestLastWithOneAttributeOp() {
        const string template = "<last(names)>";
        var ctx = MakeRuntimeContext().WithAttributes(("names", "Ter"));
        const string expected = "Ter";
        var result = Render(template, ["names"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestLastWithLengthOneListAttributeOp() {
        const string template = "<last(names)>";
        var ctx = MakeRuntimeContext().WithAttributes(("names", new List<string>{ "Ter" }));
        const string expected = "Ter";
        var result = Render(template, ["names"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestLastWithLengthOneArrayAttributeOp() {
        const string template = "<last(names)>";
        var ctx = MakeRuntimeContext().WithAttributes(("names", new[] { "Ter" }));
        const string expected = "Ter";
        var result = Render(template, ["names"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestLastWithLengthOnePrimitiveArrayAttributeOp() {
        const string template = "<last(names)>";
        var ctx = MakeRuntimeContext().WithAttributes(("names", new[] { 0 }));
        const string expected = "0";
        var result = Render(template, ["names"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestRestWithOneAttributeOp() {
        const string template = "<rest(names)>";
        var ctx = MakeRuntimeContext().WithAttributes(("names", "Ter"));
        var result = Render(template, ["names"], ctx);
        Assert.Equal(string.Empty, result);
    }

    [Fact]
    public void TestRestWithLengthOneListAttributeOp() {
        const string template = "<rest(names)>";
        var ctx = MakeRuntimeContext().WithAttributes(("names", new List<string>{ "Ter" }));
        var result = Render(template, ["names"], ctx);
        Assert.Equal(string.Empty, result);
    }

    [Fact]
    public void TestRestWithLengthOneArrayAttributeOp() {
        const string template = "<rest(names)>";
        var ctx = MakeRuntimeContext().WithAttributes(("names", new[] { "Ter" }));
        var result = Render(template, ["names"], ctx);
        Assert.Equal(string.Empty, result);
    }

    [Fact]
    public void TestRestWithLengthOnePrimitiveArrayAttributeOp() {
        const string template = "<rest(names)>";
        var ctx = MakeRuntimeContext().WithAttributes(("names", new[] { 0 }));
        var result = Render(template, ["names"], ctx);
        Assert.Equal(string.Empty, result);
    }

    [Fact]
    public void TestRepeatedRestOp() {
        const string template = "<rest(names)>, <rest(names)>"; // gets 2nd element;
        var ctx = MakeRuntimeContext().WithAttributes(("names", "Ter"), ("names", "Tom"));
        const string expected = "Tom, Tom";
        var result = Render(template, ["names"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestRepeatedRestOpList() {
        const string template = "<rest(names)>, <rest(names)>"; // gets 2nd element;
        var ctx = MakeRuntimeContext().WithAttributes(("names", new List<string>(["Ter", "Tom"])));
        const string expected = "Tom, Tom";
        var result = Render(template, ["names"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestRepeatedRestOpArray() {
        const string template = "<rest(names)>, <rest(names)>"; // gets 2nd element;
        var ctx = MakeRuntimeContext().WithAttributes(("names", new[] { "Ter", "Tom" }));
        const string expected = "Tom, Tom";
        var result = Render(template, ["names"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestRepeatedRestOpPrimitiveArray() {
        const string template = "<rest(names)>, <rest(names)>"; // gets 2nd element;
        var ctx = MakeRuntimeContext().WithAttributes(("names", new[] { 0, 1 }));
        const string expected = "1, 1";
        var result = Render(template, ["names"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestIncomingLists() {
        const string template = "<rest(names)>, <rest(names)>"; // gets 2nd element;
        var ctx = MakeRuntimeContext().WithAttributes(("names", "Ter"), ("names", "Tom"));
        const string expected = "Tom, Tom";
        var result = Render(template, ["names"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestFirstWithCatAttribute() {
        const string template = "<first([names,phones])>";
        var ctx = MakeRuntimeContext()
            .WithAttributes(("names", "Ter"), ("names", "Tom"), ("phones", "1"), ("phones", "2"));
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
        var ctx = MakeRuntimeContext().WithAttributes(("maps", m1), ("maps", m2));
        const string expected1 = "x5707";
        var result = Render(template, ["maps"], ctx);
        Assert.Equal(expected1, result);
        List<IDictionary<string,string>> list = [m1, m2];
        ctx.Add("maps", list);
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
        var ctx = MakeRuntimeContext().WithAttributes(("maps", m1), ("maps", m2));
        const string expected = "Ter!";
        var result = Render(template, ["maps"], ctx);
        Assert.Equal(expected, result);
        List<IDictionary<string,string>> list = [m1, m2];
        ctx.Add("maps", list);
        result = Render(template, ["maps"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestTrim() {
        const string template = "<trim(name)>";
        var ctx = MakeRuntimeContext().WithAttributes(("name", " Ter  \n"));
        const string expected = "Ter";
        var result = Render(template, ["name"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestTrimInvalid() {
        const string template = "<trim(name)>";
        var ctx = MakeRuntimeContext().WithAttributes(("name", 12345));
        var result = Render(template, ["name"], ctx, expectErrors: true);
        Assert.Equal(string.Empty, result);
        Assert.Equal(["function trim expects a string not System.Int32"], Errors);
    }

    [Fact]
    public void TestStrlen() {
        const string template = "<strlen(name)>";
        var ctx = MakeRuntimeContext().WithAttributes(("name", "012345"));
        const string expected = "6";
        var result = Render(template, ["name"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestStrlenNonString() {
        const string template = "<strlen(name)>";
        var ctx = MakeRuntimeContext().WithAttributes(("name", 12345));
        const string expected = "0";
        var result = Render(template, ["name"], ctx, expectErrors: true);
        Assert.Equal(expected, result);
        Assert.Equal(["function strlen expects a string not System.Int32"], Errors);
    }

    [Fact]
    public void TestReverse() {
        const string template = "<reverse(names); separator=\", \">";
        var ctx = MakeRuntimeContext().WithAttributes(("names", "Ter"), ("names", "Tom"), ("names", "Sriram"));
        const string expected = "Sriram, Tom, Ter";
        var result = Render(template, ["names"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestReverseList() {
        const string template = "<reverse(names); separator=\", \">";
        var ctx = MakeRuntimeContext().WithAttributes(("names", new List<string>(["Ter", "Tom", "Sriram"])));
        const string expected = "Sriram, Tom, Ter";
        var result = Render(template, ["names"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestReverseArray() {
        const string template = "<reverse(names); separator=\", \">";
        var ctx = MakeRuntimeContext().WithAttributes(("names", new[] { "Ter", "Tom", "Sriram" }));
        const string expected = "Sriram, Tom, Ter";
        var result = Render(template, ["names"], ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestReversePrimitiveArray() {
        const string template = "<reverse(names); separator=\", \">";
        var ctx = MakeRuntimeContext().WithAttributes(("names", new[] { 0, 1, 2 }));
        const string expected = "2, 1, 0";
        var result = Render(template, ["names"], ctx);
        Assert.Equal(expected, result);
    }

}
