namespace Test_StringTemplate5;

public class TestWhitespace : AbstractParserTester {

    public TestWhitespace(ITestOutputHelper output) : base(output) {
    }

    [Fact]
    public void TestUnescapeInString() {
        const string templates = """
            test() ::= "\n\t\r\n"
            """;
        var group = ParseGroup(templates);
        var st = group.FindTemplate("test");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext();
        var result = Render(st, ctx);
        Assert.Equal($"\n\t{Environment.NewLine}", result);
    }

    [Fact]
    public void TestInitialNewlineBigString() {
        // Big Strings trim one newline on each end
        const string templates = """
           test() ::= <<


           >>
           """;
        var group = ParseGroup(templates);
        var st = group.FindTemplate("test");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext();
        var result = Render(st, ctx);
        Assert.Equal(Environment.NewLine, result);
    }

    [Fact]
    public void TestTrimmedSubtemplates() {
        const string templates = """
            test(names) ::= "<names:{n | <n>}>!"
            """;
        var group = ParseGroup(templates);
        var st = group.FindTemplate("test");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("names", "Ter"), ("names", "Tom"), ("names", "Sumana")))
            .WithTemplatesInGroup(group);
        const string expected = "TerTomSumana!";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestTrimmedNewlinesBeforeAfterInTemplate() {
        const string templates = """
            a(x) ::= <<
            foo
            >>

            """;
        var group = ParseGroup(templates);
        var st = group.FindTemplate("a");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext().WithTemplatesInGroup(group);
        const string expected = "foo";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestDontTrimJustSpaceBeforeAfterInTemplate() {
        const string templates = """
            a(x) ::= << foo >>

            """;
        var group = ParseGroup(templates);
        var st = group.FindTemplate("a");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext().WithTemplatesInGroup(group);
        const string expected = " foo ";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestTrimmedSubtemplatesNoArgs() {
        const string templates = """
            test() ::= "[<foo({ foo })>]"
            foo(x) ::= "<x>"
            """;
        var group = ParseGroup(templates);
        var st = group.FindTemplate("test");
        Assert.NotNull(st);
        const string expected = "[ foo ]";
        var ctx = MakeRuntimeContext().WithTemplatesInGroup(group);
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestTrimmedSubtemplatesArgs() {
        const string templates = """
            test(names) ::= "<names:{x|  foo }>"
            """;
        var group = ParseGroup(templates);
        var st = group.FindTemplate("test");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(
            ("names", "Ter"), ("names", "Tom"), ("names", "Sumana")))
            .WithTemplatesInGroup(group);
        const string expected = " foo  foo  foo ";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestTrimJustOneWSInSubtemplates() {
        const string templates = """
            test(names) ::= "<names:{n |  <n> }>!"
            """;
        var group = ParseGroup(templates);
        var st = group.FindTemplate("test");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(
            runtimeVars: MakeRuntimeVariables(("names", "Ter"), ("names", "Tom"), ("names", "Sumana")))
            .WithTemplatesInGroup(group);
        const string expected = " Ter  Tom  Sumana !";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestTrimNewlineInSubtemplates() {
        const string templates = """
            test(names) ::= <<
            <names:{n |
            <n>}>!>>
            """;
        var group = ParseGroup(templates);
        var st = group.FindTemplate("test");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(
                ("names", "Ter"), ("names", "Tom"), ("names", "Sumana")))
            .WithTemplatesInGroup(group);
        const string expected = "TerTomSumana!";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestLeaveNewlineOnEndInSubtemplates() {
        const string templates = """
            test(names) ::= <<
            <names:{n |
            <n>
            }>!>>
            """;
        var group = ParseGroup(templates);
        var st = group.FindTemplate("test");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(
                ("names", "Ter"), ("names", "Tom"), ("names", "Sumana")))
            .WithTemplatesInGroup(group);
        const string expected = """
            Ter
            Tom
            Sumana
            !
            """;
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestTabBeforeEndInSubtemplates() {
        const string templates = """
            test(names) ::= <<
              <names:{n |
                <n>
              }>!
            >>
            """;
        var group = ParseGroup(templates);
        var st = group.FindTemplate("test");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(
                runtimeVars: MakeRuntimeVariables(("names", "Ter"), ("names", "Tom"), ("names", "Sumana")))
            .WithTemplatesInGroup(group);
        // TODO: we should revisit the behavior of indented expressions spanning multiple lines for a future release
        const string expected = """
                  Ter
                  Tom
                  Sumana
            !
            """;
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestEmptyExprAsFirstLineGetsNoOutput() {
        const string template = """
            <users>
            end

            """;
        const string expecting = """
            end

            """;
        var ctx = MakeRuntimeContext();
        var result = Render(template, ["users"], ctx);
        Assert.Equal(expecting, result);
    }

    [Fact]
    public void TestEmptyLineWithIndent() {
        // note: spaces inside the const literal below are important
        const string template = """
            begin
                
            end

            """;
        const string expecting = """
            begin

            end

            """;
        var ctx = MakeRuntimeContext();
        var result = Render(template, [], ctx);
        Assert.Equal(expecting, result);
    }

    [Fact]
    public void TestEmptyLine() {
        // same as above, but no spaces inside the template
        const string template = """
            begin

            end

            """;
        var ctx = MakeRuntimeContext();
        var result = Render(template, [], ctx);
        Assert.Equal(template, result);
    }

    [Fact]
    public void TestSizeZeroOnLineByItselfGetsNoOutput() {
        const string template = """
            begin
            <name>
            <users>
            <users>
            end

            """;
        const string expecting = """
            begin
            end

            """;
        var ctx = MakeRuntimeContext();
        var result = Render(template, ["name", "users"], ctx);
        Assert.Equal(expecting, result);
    }

    [Fact]
    public void TestSizeZeroOnLineWithIndentGetsNoOutput() {
        const string template = """
            begin
              <name>
            	<users>
            	<users>
            end

            """;
        const string expecting = """
            begin
            end

            """;
        var ctx = MakeRuntimeContext();
        var result = Render(template, ["name", "users"], ctx);
        Assert.Equal(expecting, result);
    }

    [Fact]
    public void TestSizeZeroOnLineWithMultipleExpr() {
        const string template = """
            begin
              <name>
            	<users><users>
            end

            """;
        const string expecting = """
            begin
            end

            """;
        var ctx = MakeRuntimeContext();
        var result = Render(template, ["name", "users"], ctx);
        Assert.Equal(expecting, result);
    }

    [Fact]
    public void TestIFExpr() {
        const string template = """
            begin
            <if(x)><endif>
            end

            """;
        const string expecting = """
             begin
             end

             """;
        var ctx = MakeRuntimeContext();
        var result = Render(template, ["x"], ctx);
        Assert.Equal(expecting, result);
    }

    [Fact]
    public void TestIndentedIFExpr() {
        const string template = """
            begin
                <if(x)><endif>
            end

            """;
        const string expecting = """
            begin
            end

            """;
        var ctx = MakeRuntimeContext();
        var result = Render(template, ["x"], ctx);
        Assert.Equal(expecting, result);
    }

    [Fact]
    public void TestIFElseExprOnSingleLine() {
        const string template = """
            begin
            <if(users)><else><endif>
            end

            """;
        const string expecting = """
            begin
            end

            """;
        var ctx = MakeRuntimeContext();
        var result = Render(template, ["users"], ctx);
        Assert.Equal(expecting, result);
    }

    [Fact]
    public void TestIFOnMultipleLines() {
        const string template = """
            begin
            <if(users)>
            foo
            <else>
            bar
            <endif>
            end
            """;
        const string expecting = """
            begin
            bar
            end
            """;
        var ctx = MakeRuntimeContext();
        var result = Render(template, ["users"], ctx);
        Assert.Equal(expecting, result);
    }

    [Fact]
    public void TestElseifOnMultipleLines() {
        const string template = """
            begin
            <if(a)>
            foo
            <elseif(b)>
            bar
            <endif>
            end
            """;
        const string expecting = """
            begin
            end
            """;
        var ctx = MakeRuntimeContext();
        var result = Render(template, ["a", "b"], ctx);
        Assert.Equal(expecting, result);
    }

    [Fact]
    public void TestElseifOnMultipleLines2() {
        const string template = """
            begin
            <if(a)>
            foo
            <elseif(b)>
            bar
            <endif>
            end
            """;
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("b", true)));
        const string expecting = """
            begin
            bar
            end
            """;
        var result = Render(template, ["a", "b"], ctx);
        Assert.Equal(expecting, result);
    }

    [Fact]
    public void TestElseifOnMultipleLines3() {
        const string template = """
            begin
              <if(a)>
              foo
              <elseif(b)>
              bar
              <endif>
            end
            """;
        const string expecting = """
            begin
              foo
            end
            """;
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("a", true)));
        var result = Render(template, ["a", "b"], ctx);
        Assert.Equal(expecting, result);
    }

    [Fact]
    public void TestEndifNotOnLineAlone() {
        const string template = """
            begin
              <if(users)>
              foo
              <else>
              bar
              <endif>end

            """;
        const string expecting = """
            begin
              bar
            end

            """;
        var ctx = MakeRuntimeContext();
        var result = Render(template, ["users"], ctx);
        Assert.Equal(expecting, result);
    }

    [Fact]
    public void TestNestedIFOnMultipleLines() {
        const string template = """
            begin
            <if(x)>
            <if(y)>
            foo
            <else>
            bar
            <endif>
            <endif>
            end

            """;
        const string expecting = """
            begin
            bar
            end

            """;
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("x", "x")));
        var result = Render(template, ["x", "y"], ctx);
        Assert.Equal(expecting, result);
    }

    [Fact]
    public void TestIfElseifOnMultipleLines() {
        const string template = """
            begin
            <if(x&&y)>
            foo
            <elseif(x)>
            bar
            <endif>
            end

            """;
        const string expecting = """
            begin
            bar
            end

            """;
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("x", "x")));
        var result = Render(template, ["x", "y"], ctx);
        Assert.Equal(expecting, result);
    }

    [Fact]
    public void TestLineBreak() {
        const string template = """
            Foo <\\>
              	  bar

            """;
        var ctx = MakeRuntimeContext(newLine:"\n"); // force \n as newline
        const string expecting = "Foo bar\n";       // expect \n in the output
        var result = Render(template, [], ctx);
        Assert.Equal(expecting, result);
    }

    [Fact]
    public void TestLineBreak2() {
        const string template = """
            Foo <\\>       
              	  bar

            """;
        var ctx = MakeRuntimeContext(newLine:"\n"); // force \n as newline
        const string expecting = "Foo bar\n";
        var result = Render(template, [], ctx);
        Assert.Equal(expecting, result);
    }

    [Fact]
    public void TestLineBreakNoWhiteSpace() {
        const string template = """
            Foo <\\>
            bar

            """;
        const string expecting = "Foo bar\n";
        var ctx = MakeRuntimeContext(newLine:"\n");
        var result = Render(template, [], ctx);
        Assert.Equal(expecting, result);
    }

    [Fact]
    public void TestNewlineNormalizationInTemplateString() {
        const string template =
            "Foo\r\n" +
            "Bar\n";
        var ctx = MakeRuntimeContext(newLine:"\n"); // force \n as newline
        const string expecting = "Foo\nBar\n";     // expect \n in output
        var result = Render(template, [], ctx);
        Assert.Equal(expecting, result);
    }

    [Fact]
    public void TestNewlineNormalizationInTemplateStringPC() {
        const string template =
            "Foo\r\n" +
            "Bar\n";
        var ctx = MakeRuntimeContext(newLine:"\r\n"); // force \r\n as newline
        const string expecting = "Foo\r\nBar\r\n";     // expect \r\n in output
        var result = Render(template, [], ctx);
        Assert.Equal(expecting, result);
    }

    [Fact]
    public void TestNewlineNormalizationInAttribute() {
        const string template =
            "Foo\r\n" +
            "<name>\n";
        var ctx = MakeRuntimeContext(newLine:"\n",
            runtimeVars: MakeRuntimeVariables(("name", "a\nb\r\nc"))); // force \n as newline
        const string expecting = "Foo\na\nb\nc\n";     // expect \n in output
        var result = Render(template, ["name"], ctx);
        Assert.Equal(expecting, result);
    }

    [Fact]
    public void TestNullIterationLineGivesNoOutput() {
        const string template = """
            begin
            <items:{x|<x>}>
            end

            """;
        const string expecting = """
            begin
            end

            """;
        var ctx = MakeRuntimeContext();
        var result = Render(template, ["items"], ctx);
        Assert.Equal(expecting, result);
    }

    [Fact]
    public void TestEmptyIterationLineGivesNoOutput() {
        const string template = """
            begin
              <items:{x|<x>}>
            end

            """;
        const string expecting = """
            begin
            end

            """;
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("items", new List<object>())));
        var result = Render(template, ["items"], ctx);
        Assert.Equal(expecting, result);
    }

    [Fact]
    public void TestCommentOnlyLineGivesNoOutput() {
        const string template = """
            begin
            <! ignore !>
            end

            """;
        const string expecting = """
            begin
            end

            """;
        var ctx = MakeRuntimeContext();
        var result = Render(template, [], ctx);
        Assert.Equal(expecting, result);
    }

    [Fact]
    public void TestCommentOnlyLineGivesNoOutput2() {
        const string template = """
            begin
                <! ignore !>
            end

            """;
        const string expecting = """
            begin
            end

            """;
        var ctx = MakeRuntimeContext();
        var result = Render(template, [], ctx);
        Assert.Equal(expecting, result);
    }

}
