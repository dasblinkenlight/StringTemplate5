namespace Test_StringTemplate5;

public class TestTokensForDollarDelimiters : AbstractLexerTester {

    [Fact]
    public void TestOneComment() {
        const string template =  "$!comment!$";
        const string expected = "[[@0,0:10='$!comment!$',<COMMENT>,channel=1,1:0]]";
        CheckTokens(template, expected, '$', '$');
    }

    [Fact]
    public void TestCommentInTheMiddle() {
        const string template =  "hello $!comment!$ world";
        const string expected = "[[@0,0:5='hello ',<TEXT>,1:0], " +
            "[@1,6:16='$!comment!$',<COMMENT>,channel=1,1:6], " +
            "[@2,17:22=' world',<TEXT>,1:17]]";
        CheckTokens(template, expected, '$', '$');
    }

    [Fact]
    public void TestSimpleAttr() {
        const string template =  "hi $name$";
        const string expected =
            "[[@0,0:2='hi ',<TEXT>,1:0], [@1,3:3='$',<LDELIM>,1:3], [@2,4:7='name',<ID>,1:4], " +
            "[@3,8:8='$',<RDELIM>,1:8]]";
        CheckTokens(template, expected, '$', '$');
    }

    [Fact]
    public void TestString() {
        const string template =  "hi $foo(a=\"$\")$";
        const string expected =
            "[[@0,0:2='hi ',<TEXT>,1:0], [@1,3:3='$',<LDELIM>,1:3], " +
            "[@2,4:6='foo',<ID>,1:4], [@3,7:7='(',<LPAREN>,1:7], " +
            "[@4,8:8='a',<ID>,1:8], [@5,9:9='=',<EQUALS>,1:9], " +
            "[@6,10:12='\"$\"',<STRING>,1:10], [@7,13:13=')',<RPAREN>,1:13], " +
            "[@8,14:14='$',<RDELIM>,1:14]]";
        CheckTokens(template, expected, '$', '$');
    }

    [Fact]
    public void TestEscInString() {
        const string template =  "hi $foo(a=\"$\\\"\")$"; // "hi $foo(a="$\"")$"
        const string expected =
            "[[@0,0:2='hi ',<TEXT>,1:0], [@1,3:3='$',<LDELIM>,1:3], " +
            "[@2,4:6='foo',<ID>,1:4], [@3,7:7='(',<LPAREN>,1:7], " +
            "[@4,8:8='a',<ID>,1:8], [@5,9:9='=',<EQUALS>,1:9], " +
            "[@6,10:14='\"$\"\"',<STRING>,1:10], " +
            "[@7,15:15=')',<RPAREN>,1:15], [@8,16:16='$',<RDELIM>,1:16]]";
        CheckTokens(template, expected, '$', '$');
    }

    [Fact]
    public void TestSubtemplate() {
        const string template =  "hi $names:{n | $n$}$";
        const string expected =
            "[[@0,0:2='hi ',<TEXT>,1:0], [@1,3:3='$',<LDELIM>,1:3], [@2,4:8='names',<ID>,1:4], " +
            "[@3,9:9=':',<COLON>,1:9], [@4,10:10='{',<LCURLY>,1:10], [@5,11:11='n',<ID>,1:11], " +
            "[@6,13:13='|',<PIPE>,1:13], [@7,15:15='$',<LDELIM>,1:15], [@8,16:16='n',<ID>,1:16], " +
            "[@9,17:17='$',<RDELIM>,1:17], [@10,18:18='}',<RCURLY>,1:18], [@11,19:19='$',<RDELIM>,1:19]]";
        CheckTokens(template, expected, '$', '$');
    }

    [Fact]
    public void TestNestedSubtemplate() {
        const string template =  "hi $names:{n | $n:{$it$}$}$";
        const string expected =
            "[[@0,0:2='hi ',<TEXT>,1:0], [@1,3:3='$',<LDELIM>,1:3], " +
            "[@2,4:8='names',<ID>,1:4], [@3,9:9=':',<COLON>,1:9], " +
            "[@4,10:10='{',<LCURLY>,1:10], [@5,11:11='n',<ID>,1:11], " +
            "[@6,13:13='|',<PIPE>,1:13], [@7,15:15='$',<LDELIM>,1:15], " +
            "[@8,16:16='n',<ID>,1:16], [@9,17:17=':',<COLON>,1:17], " +
            "[@10,18:18='{',<LCURLY>,1:18], [@11,19:19='$',<LDELIM>,1:19], " +
            "[@12,20:21='it',<ID>,1:20], [@13,22:22='$',<RDELIM>,1:22], " +
            "[@14,23:23='}',<RCURLY>,1:23], [@15,24:24='$',<RDELIM>,1:24], " +
            "[@16,25:25='}',<RCURLY>,1:25], [@17,26:26='$',<RDELIM>,1:26]]";
        CheckTokens(template, expected, '$', '$');
    }

}
