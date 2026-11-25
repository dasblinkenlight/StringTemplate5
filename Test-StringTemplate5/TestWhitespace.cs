namespace Test_StringTemplate5;

public class TestWhitespace : AbstractParserTester {

    public TestWhitespace(ITestOutputHelper output) : base(output) {
    }

    [Fact]
    public void TestUnescapeInString() {
        const string template = """
            test() ::= "\n\t\r\n"
            """;
        var st = CompileTemplateDef(template);
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext();
        var result = Render(st, ctx);
        Assert.Equal($"\n\t{Environment.NewLine}", result);
    }

    [Fact]
    public void TestInitialNewlineBigString() {
        // Big Strings trim one newline on each end
        const string template = """
           test() ::= <<


           >>
           """;
        var st = CompileTemplateDef(template);
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext();
        var result = Render(st, ctx);
        Assert.Equal(Environment.NewLine, result);
    }

    [Fact]
    public void TestTrimmedSubtemplates() {
        const string template = """
            test(names) ::= "<names:{n | <n>}>!"
            """;
        var st = CompileTemplateDef(template);
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(("names", "Ter"), ("names", "Tom"), ("names", "Sumana")));
        const string expected = "TerTomSumana!";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestTrimmedNewlinesBeforeAfterInTemplate() {
        const string template = """
            a(x) ::= <<
            foo
            >>

            """;
        var st = CompileTemplateDef(template);
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext();
        const string expected = "foo";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestDontTrimJustSpaceBeforeAfterInTemplate() {
        const string template = """
            a(x) ::= << foo >>

            """;
        var st = CompileTemplateDef(template);
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext();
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
        Assert.True(group.TryGetTemplate("test", out var st));
        const string expected = "[ foo ]";
        var ctx = MakeRuntimeContext();
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestTrimmedSubtemplatesArgs() {
        const string template = """
            test(names) ::= "<names:{x|  foo }>"
            """;
        var st = CompileTemplateDef(template);
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(
            ("names", "Ter"), ("names", "Tom"), ("names", "Sumana")));
        const string expected = " foo  foo  foo ";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestTrimJustOneWSInSubtemplates() {
        const string template = """
            test(names) ::= "<names:{n |  <n> }>!"
            """;
        var st = CompileTemplateDef(template);
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(
            runtimeVars: MakeRuntimeVariables(("names", "Ter"), ("names", "Tom"), ("names", "Sumana")));
        const string expected = " Ter  Tom  Sumana !";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestTrimNewlineInSubtemplates() {
        const string template = """
            test(names) ::= <<
            <names:{n |
            <n>}>!>>
            """;
        var st = CompileTemplateDef(template);
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(
                ("names", "Ter"), ("names", "Tom"), ("names", "Sumana")));
        const string expected = "TerTomSumana!";
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestLeaveNewlineOnEndInSubtemplates() {
        const string template = """
            test(names) ::= <<
            <names:{n |
            <n>
            }>!>>
            """;
        var st = CompileTemplateDef(template);
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(runtimeVars: MakeRuntimeVariables(
                ("names", "Ter"), ("names", "Tom"), ("names", "Sumana")));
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
        const string template = """
            test(names) ::= <<
              <names:{n |
                <n>
              }>!
            >>
            """;
        var st = CompileTemplateDef(template);
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext(
                runtimeVars: MakeRuntimeVariables(("names", "Ter"), ("names", "Tom"), ("names", "Sumana")));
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

    [Fact]
    public void TestNewlineInIfCountsTextBeforeIf() {
        // the line has text before the if, so the newline inside the branch is written
        const string template = "Hello <if(x)><y>\n<endif>!";
        var ctx = MakeRuntimeContext(newLine: "\n", runtimeVars: MakeRuntimeVariables(("x", true)));
        const string expecting = "Hello \n!";
        var result = Render(template, ["x", "y"], ctx);
        Assert.Equal(expecting, result);
    }

    [Theory]
    [InlineData("Hello <if(x)>a<else><y>\n<endif>!")]
    [InlineData("Hello <if(x)>a<elseif(z)><y>\n<endif>!")]
    [InlineData("Hello <if(z)><if(z)><y>\n<endif><endif>!")]
    public void TestNewlineInOtherBranchesCountsTextBeforeIf(string template) {
        // else, elseif and nested branches count the current line like the if branch
        var ctx = MakeRuntimeContext(newLine: "\n", runtimeVars: MakeRuntimeVariables(("z", true)));
        const string expecting = "Hello \n!";
        var result = Render(template, ["x", "y", "z"], ctx);
        Assert.Equal(expecting, result);
    }

    [Fact]
    public void TestNewlineInIfEndsLineBeforeEmptyExpression() {
        // the branch ends the line, so the line with only an empty expression after it gives no output
        const string template = "<if(x)>a\n<endif><y>\nend";
        var ctx = MakeRuntimeContext(newLine: "\n", runtimeVars: MakeRuntimeVariables(("x", true)));
        const string expecting = "a\nend";
        var result = Render(template, ["x", "y"], ctx);
        Assert.Equal(expecting, result);
    }

}
