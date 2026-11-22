using Antlr4.Runtime;
using StringTemplate5.Compiler.Parser;

namespace Test_StringTemplate5;

public class TestLexer : AbstractLexerTester {

    [Fact]
    public void TestOneComment() {
        const string template = "<!comment!>";
        const string expected =
            "[[@0,0:10='<!comment!>',<COMMENT>,1:0]]";
        CheckTokens(template, expected);
    }

    [Fact]
    public void TestOneExpr() {
        const string template = "<name>";
        const string expected =
            "[[@0,0:0='<',<LDELIM>,1:0], [@1,1:4='name',<ID>,1:1], " +
            "[@2,5:5='>',<RDELIM>,1:5]]";
        CheckTokens(template, expected);
    }

    [Fact]
    public void TestOneExprSurrounded() {
        const string template = "hi <name> mom";
        const string expected =
            "[[@0,0:2='hi ',<TEXT>,1:0], [@1,3:3='<',<LDELIM>,1:3], " +
            "[@2,4:7='name',<ID>,1:4], [@3,8:8='>',<RDELIM>,1:8], " +
            "[@4,9:12=' mom',<TEXT>,1:9]]";
        CheckTokens(template, expected);
    }

    [Fact]
    public void TestEscDelim() {
        const string template = "hi \\<name>";
        const string expected = "[[@0,0:9='hi <name>',<TEXT>,1:0]]";
        CheckTokens(template, expected);
    }

    [Fact]
    public void TestEscEsc() {
        const string template = @"hi \\ foo";
        const string expected = "[[@0,0:8='hi \\ foo',<TEXT>,1:0]]";
        CheckTokens(template, expected);
    }

    [Fact]
    public void TestEscDelimHasCorrectStartChar() {
        const string template = "<a>\\<dog";
        const string expected =
            "[[@0,0:0='<',<LDELIM>,1:0], [@1,1:1='a',<ID>,1:1], [@2,2:2='>',<RDELIM>,1:2], " +
            "[@3,3:7='<dog',<TEXT>,1:3]]";
        CheckTokens(template, expected);
    }

    [Fact]
    public void TestEscChar() {
        const string template = "hi \\x";
        const string expected = "[[@0,0:4='hi \\x',<TEXT>,1:0]]";
        CheckTokens(template, expected);
    }

    [Fact]
    public void TestEscSequence() {
        const string template = @"hi <\n><\t><\ >";
        const string expected =
            @"[[@0,0:2='hi ',<TEXT>,1:0], [@1,4:5='\n',<TEXT>,1:4], " +
            @"[@2,8:9='\t',<TEXT>,1:8], [@3,12:13=' ',<TEXT>,1:12]]";
        CheckTokens(template, expected);
    }

    [Fact]
    public void TestString() {
        const string template = "hi <foo(a=\">\")>";
        const string expected =
            "[[@0,0:2='hi ',<TEXT>,1:0], [@1,3:3='<',<LDELIM>,1:3], " +
            "[@2,4:6='foo',<ID>,1:4], [@3,7:7='(',<LPAREN>,1:7], " +
            "[@4,8:8='a',<ID>,1:8], [@5,9:9='=',<EQUALS>,1:9], " +
            "[@6,10:12='\">\"',<STRING>,1:10], [@7,13:13=')',<RPAREN>,1:13], " +
            "[@8,14:14='>',<RDELIM>,1:14]]";
        CheckTokens(template, expected);
    }

    [Fact]
    public void TestEscInString() {
        const string template = "hi <foo(a=\">\\\"\\r\\n\\t\\ \")>";
        const string expected =
            "[[@0,0:2='hi ',<TEXT>,1:0], [@1,3:3='<',<LDELIM>,1:3], [@2,4:6='foo',<ID>,1:4], " +
            "[@3,7:7='(',<LPAREN>,1:7], [@4,8:8='a',<ID>,1:8], [@5,9:9='=',<EQUALS>,1:9], " +
            "[@6,10:22='\">\"\\r\\n\\t \"',<STRING>,1:10], [@7,23:23=')',<RPAREN>,1:23], " +
            "[@8,24:24='>',<RDELIM>,1:24]]";
        CheckTokens(template, expected);
    }

    [Fact]
    public void TestSubtemplate() {
        const string template = "hi <names:{n | <n>}>";
        const string expected =
            "[[@0,0:2='hi ',<TEXT>,1:0], [@1,3:3='<',<LDELIM>,1:3], [@2,4:8='names',<ID>,1:4], " +
            "[@3,9:9=':',<COLON>,1:9], [@4,10:10='{',<LCURLY>,1:10], [@5,11:11='n',<ID>,1:11], " +
            "[@6,13:13='|',<PIPE>,1:13], [@7,15:15='<',<LDELIM>,1:15], [@8,16:16='n',<ID>,1:16], " +
            "[@9,17:17='>',<RDELIM>,1:17], [@10,18:18='}',<RCURLY>,1:18], [@11,19:19='>',<RDELIM>,1:19]]";
        CheckTokens(template, expected);
    }

    [Fact]
    public void TestSubtemplateNoArg() {
        const string template = "hi <names:{n | <n>}>";
        const string expected =
            "[[@0,0:2='hi ',<TEXT>,1:0], [@1,3:3='<',<LDELIM>,1:3], [@2,4:8='names',<ID>,1:4], " +
            "[@3,9:9=':',<COLON>,1:9], [@4,10:10='{',<LCURLY>,1:10], [@5,11:11='n',<ID>,1:11], " +
            "[@6,13:13='|',<PIPE>,1:13], [@7,15:15='<',<LDELIM>,1:15], [@8,16:16='n',<ID>,1:16], " +
            "[@9,17:17='>',<RDELIM>,1:17], [@10,18:18='}',<RCURLY>,1:18], [@11,19:19='>',<RDELIM>,1:19]]";
        CheckTokens(template, expected);
    }

    [Fact]
    public void TestSubtemplateMultiArgs() {
        const string template = "hi <names:{x,y | <x><y>}>"; // semantically bogus
        const string expected =
            "[[@0,0:2='hi ',<TEXT>,1:0], [@1,3:3='<',<LDELIM>,1:3], [@2,4:8='names',<ID>,1:4], " +
            "[@3,9:9=':',<COLON>,1:9], [@4,10:10='{',<LCURLY>,1:10], [@5,11:11='x',<ID>,1:11], " +
            "[@6,12:12=',',<COMMA>,1:12], [@7,13:13='y',<ID>,1:13], [@8,15:15='|',<PIPE>,1:15], " +
            "[@9,17:17='<',<LDELIM>,1:17], [@10,18:18='x',<ID>,1:18], [@11,19:19='>',<RDELIM>,1:19], " +
            "[@12,20:20='<',<LDELIM>,1:20], [@13,21:21='y',<ID>,1:21], [@14,22:22='>',<RDELIM>,1:22], " +
            "[@15,23:23='}',<RCURLY>,1:23], [@16,24:24='>',<RDELIM>,1:24]]";
        CheckTokens(template, expected);
    }

    [Fact]
    public void TestNestedSubtemplate() {
        const string template = "hi <names:{n | <n:{x|<x>}>}>";
        const string expected =
            "[[@0,0:2='hi ',<TEXT>,1:0], [@1,3:3='<',<LDELIM>,1:3], [@2,4:8='names',<ID>,1:4], " +
            "[@3,9:9=':',<COLON>,1:9], [@4,10:10='{',<LCURLY>,1:10], [@5,11:11='n',<ID>,1:11], " +
            "[@6,13:13='|',<PIPE>,1:13], [@7,15:15='<',<LDELIM>,1:15], [@8,16:16='n',<ID>,1:16], " +
            "[@9,17:17=':',<COLON>,1:17], [@10,18:18='{',<LCURLY>,1:18], [@11,19:19='x',<ID>,1:19], " +
            "[@12,20:20='|',<PIPE>,1:20], [@13,21:21='<',<LDELIM>,1:21], [@14,22:22='x',<ID>,1:22], " +
            "[@15,23:23='>',<RDELIM>,1:23], [@16,24:24='}',<RCURLY>,1:24], [@17,25:25='>',<RDELIM>,1:25], " +
            "[@18,26:26='}',<RCURLY>,1:26], [@19,27:27='>',<RDELIM>,1:27]]";
        CheckTokens(template, expected);
    }

    [Fact]
    public void TestNestedList() {
        const string template = "*<[names, [\"foo\",\"bar\"]:{x|<x>!},phones]; separator=\", \">*";
        const string expected =
            "[[@0,0:0='*',<TEXT>,1:0], [@1,1:1='<',<LDELIM>,1:1], [@2,2:2='[',<LBRACK>,1:2], " +
            "[@3,3:7='names',<ID>,1:3], [@4,8:8=',',<COMMA>,1:8], [@5,10:10='[',<LBRACK>,1:10], " +
            "[@6,11:15='\"foo\"',<STRING>,1:11], [@7,16:16=',',<COMMA>,1:16], [@8,17:21='\"bar\"',<STRING>,1:17], " +
            "[@9,22:22=']',<RBRACK>,1:22], [@10,23:23=':',<COLON>,1:23], [@11,24:24='{',<LCURLY>,1:24], " +
            "[@12,25:25='x',<ID>,1:25], [@13,26:26='|',<PIPE>,1:26], [@14,27:27='<',<LDELIM>,1:27], " +
            "[@15,28:28='x',<ID>,1:28], [@16,29:29='>',<RDELIM>,1:29], [@17,30:30='!',<TEXT>,1:30], " +
            "[@18,31:31='}',<RCURLY>,1:31], [@19,32:32=',',<COMMA>,1:32], [@20,33:38='phones',<ID>,1:33], " +
            "[@21,39:39=']',<RBRACK>,1:39], [@22,40:40=';',<SEMI>,1:40], [@23,42:50='separator',<ID>,1:42], " +
            "[@24,51:51='=',<EQUALS>,1:51], [@25,52:55='\", \"',<STRING>,1:52], [@26,56:56='>',<RDELIM>,1:56], " +
            "[@27,57:57='*',<TEXT>,1:57]]";
        CheckTokens(template, expected);
    }

    [Fact]
    public void TestEscapedSubtemplate() {
        const string template = @"<{x | \< <x:{y|<y>\}}>}>";
        const string expected = "[[@0,0:0='<',<LDELIM>,1:0], [@1,1:1='{',<LCURLY>,1:1], [@2,2:2='x',<ID>,1:2], " +
            "[@3,4:4='|',<PIPE>,1:4], [@4,6:8='< ',<TEXT>,1:6], [@5,9:9='<',<LDELIM>,1:9], [@6,10:10='x',<ID>,1:10], " +
            "[@7,11:11=':',<COLON>,1:11], [@8,12:12='{',<LCURLY>,1:12], [@9,13:13='y',<ID>,1:13], " +
            "[@10,14:14='|',<PIPE>,1:14], [@11,15:15='<',<LDELIM>,1:15], [@12,16:16='y',<ID>,1:16], " +
            "[@13,17:17='>',<RDELIM>,1:17], [@14,18:19='}',<TEXT>,1:18], [@15,20:20='}',<RCURLY>,1:20], " +
            "[@16,21:21='>',<RDELIM>,1:21], [@17,22:22='}',<RCURLY>,1:22], [@18,23:23='>',<RDELIM>,1:23]]";
        CheckTokens(template, expected);
    }

    [Fact]
    public void TestIF() {
        var template = "<if(!name)>works<endif>";
        var expected =
            "[[@0,0:0='<',<LDELIM>,1:0], [@1,1:2='if',<IF>,1:1], [@2,3:3='(',<LPAREN>,1:3], " +
            "[@3,4:4='!',<BANG>,1:4], [@4,5:8='name',<ID>,1:5], [@5,9:9=')',<RPAREN>,1:9], " +
            "[@6,10:10='>',<RDELIM>,1:10], [@7,11:15='works',<TEXT>,1:11], " +
            "[@8,16:16='<',<LDELIM>,1:16], [@9,17:21='endif',<ENDIF>,1:17], " +
            "[@10,22:22='>',<RDELIM>,1:22]]";
        CheckTokens(template, expected);
    }

    [Fact]
    public void TestIFNot() {
        const string template = "<if(!name)>works<endif>";
        const string expected =
            "[[@0,0:0='<',<LDELIM>,1:0], [@1,1:2='if',<IF>,1:1], [@2,3:3='(',<LPAREN>,1:3], " +
            "[@3,4:4='!',<BANG>,1:4], [@4,5:8='name',<ID>,1:5], [@5,9:9=')',<RPAREN>,1:9], " +
            "[@6,10:10='>',<RDELIM>,1:10], [@7,11:15='works',<TEXT>,1:11], " +
            "[@8,16:16='<',<LDELIM>,1:16], [@9,17:21='endif',<ENDIF>,1:17], " +
            "[@10,22:22='>',<RDELIM>,1:22]]";
        CheckTokens(template, expected);
    }

    [Fact]
    public void TestIFELSE() {
        const string template = "<if(name)>works<else>fail<endif>";
        const string expected =
            "[[@0,0:0='<',<LDELIM>,1:0], [@1,1:2='if',<IF>,1:1], [@2,3:3='(',<LPAREN>,1:3], " +
            "[@3,4:7='name',<ID>,1:4], [@4,8:8=')',<RPAREN>,1:8], [@5,9:9='>',<RDELIM>,1:9], " +
            "[@6,10:14='works',<TEXT>,1:10], [@7,15:15='<',<LDELIM>,1:15], " +
            "[@8,16:19='else',<ELSE>,1:16], [@9,20:20='>',<RDELIM>,1:20], " +
            "[@10,21:24='fail',<TEXT>,1:21], [@11,25:25='<',<LDELIM>,1:25], " +
            "[@12,26:30='endif',<ENDIF>,1:26], [@13,31:31='>',<RDELIM>,1:31]]";
        CheckTokens(template, expected);
    }

    [Fact]
    public void TestELSEIF() {
        const string template = "<if(name)>fail<elseif(id)>works<else>fail<endif>";
        const string expected =
            "[[@0,0:0='<',<LDELIM>,1:0], [@1,1:2='if',<IF>,1:1], [@2,3:3='(',<LPAREN>,1:3], " +
            "[@3,4:7='name',<ID>,1:4], [@4,8:8=')',<RPAREN>,1:8], [@5,9:9='>',<RDELIM>,1:9], " +
            "[@6,10:13='fail',<TEXT>,1:10], [@7,14:14='<',<LDELIM>,1:14], " +
            "[@8,15:20='elseif',<ELSEIF>,1:15], [@9,21:21='(',<LPAREN>,1:21], " +
            "[@10,22:23='id',<ID>,1:22], [@11,24:24=')',<RPAREN>,1:24], " +
            "[@12,25:25='>',<RDELIM>,1:25], [@13,26:30='works',<TEXT>,1:26], " +
            "[@14,31:31='<',<LDELIM>,1:31], [@15,32:35='else',<ELSE>,1:32], " +
            "[@16,36:36='>',<RDELIM>,1:36], [@17,37:40='fail',<TEXT>,1:37], " +
            "[@18,41:41='<',<LDELIM>,1:41], [@19,42:46='endif',<ENDIF>,1:42], " +
            "[@20,47:47='>',<RDELIM>,1:47]]";
        CheckTokens(template, expected);
    }

    [Fact]
    public void TestEmbeddedRegion() {
        const string template = "<@r>foo<@end>";
        const string expected =
            "[[@0,0:0='<',<LDELIM>,1:0], [@1,1:1='@',<AT>,1:1], [@2,2:2='r',<ID>,1:2], " +
            "[@3,3:3='>',<RDELIM>,1:3], [@4,4:6='foo',<TEXT>,1:4], [@5,7:7='<',<LDELIM>,1:7], " +
            "[@6,8:11='@end',<END>,1:8], [@7,12:12='>',<RDELIM>,1:12]]";
        CheckTokens(template, expected);
    }

    [Fact]
    public void TestRegion() {
        const string template = "<@r()>";
        const string expected =
            "[[@0,0:0='<',<LDELIM>,1:0], [@1,1:1='@',<AT>,1:1], [@2,2:2='r',<ID>,1:2], " +
            "[@3,3:3='(',<LPAREN>,1:3], [@4,4:4=')',<RPAREN>,1:4], [@5,5:5='>',<RDELIM>,1:5]]";
        CheckTokens(template, expected);
    }

    [Fact]
    public void TestUnicode() {
        const string template = "hello <\\u04eC> world";
        const string expected =
            "[[@0,0:5='hello ',<TEXT>,1:0], [@1,7:11='Ӭ',<TEXT>,1:7], [@2,14:19=' world',<TEXT>,1:14]]";
        CheckTokens(template, expected);
    }

    [Fact]
    public void TestNewline() {
        const string template = "hello\nworld";
        const string expected =
            "[[@0,0:4='hello',<TEXT>,1:0], [@1,5:5='\\n',<NEWLINE>,1:5], [@2,6:10='world',<TEXT>,2:0]]";
        CheckTokens(template, expected);
        const string expectedNoNewLine =
            "[[@0,0:4='hello',<TEXT>,1:0], [@1,6:10='world',<TEXT>,2:0]]";
        CheckTokens(template, expectedNoNewLine, ignoreNewLine:true);
    }

    [Fact]
    public void TestNewlineCrLf() {
        const string template = "hello\r\nworld";
        const string expected =
            "[[@0,0:4='hello',<TEXT>,1:0], [@1,5:6='\\r\\n',<NEWLINE>,1:6], [@2,7:11='world',<TEXT>,2:0]]";
        CheckTokens(template, expected);
        const string expectedNoNewLine =
            "[[@0,0:4='hello',<TEXT>,1:0], [@1,7:11='world',<TEXT>,2:0]]";
        CheckTokens(template, expectedNoNewLine, ignoreNewLine:true);
    }

    [Fact]
    public void TestMultilineContentOutside() {
        const string template = """
            quick
                brown
                    fox
                jumped
                    over
                the
            lazy
            dog
            """;
        const string expected =
            "[[@0,0:4='quick',<TEXT>,1:0], [@1,5:5='\\n',<NEWLINE>,1:5], " +
            "[@2,6:9='    ',<INDENT>,2:0], [@3,10:14='brown',<TEXT>,2:4], [@4,15:15='\\n',<NEWLINE>,2:9], " +
            "[@5,16:23='        ',<INDENT>,3:0], [@6,24:26='fox',<TEXT>,3:8], [@7,27:27='\\n',<NEWLINE>,3:11], " +
            "[@8,28:31='    ',<INDENT>,4:0], [@9,32:37='jumped',<TEXT>,4:4], [@10,38:38='\\n',<NEWLINE>,4:10], " +
            "[@11,39:46='        ',<INDENT>,5:0], [@12,47:50='over',<TEXT>,5:8], [@13,51:51='\\n',<NEWLINE>,5:12], " +
            "[@14,52:55='    ',<INDENT>,6:0], [@15,56:58='the',<TEXT>,6:4], [@16,59:59='\\n',<NEWLINE>,6:7], " +
            "[@17,60:63='lazy',<TEXT>,7:0], [@18,64:64='\\n',<NEWLINE>,7:4], [@19,65:67='dog',<TEXT>,8:0]]";
        CheckTokens(template, expected);
        const string expectedNoNewLine =
            "[[@0,0:4='quick',<TEXT>,1:0], [@1,10:14='brown',<TEXT>,2:4], " +
            "[@2,24:26='fox',<TEXT>,3:8], [@3,32:37='jumped',<TEXT>,4:4], " +
            "[@4,47:50='over',<TEXT>,5:8], [@5,56:58='the',<TEXT>,6:4], " +
            "[@6,60:63='lazy',<TEXT>,7:0], [@7,65:67='dog',<TEXT>,8:0]]";
        CheckTokens(template, expectedNoNewLine, ignoreNewLine:true);
    }

    [Fact]
    public void TestMultilineContentInside() {
        const string template = """
            <if(quick && brown)>
                fox
                <elseif(jumped)>
                    over
                the
            lazy<endif>
            dog
            """;
        const string expected =
            "[[@0,0:0='<',<LDELIM>,1:0], [@1,1:2='if',<IF>,1:1], [@2,3:3='(',<LPAREN>,1:3], " +
            "[@3,4:8='quick',<ID>,1:4], [@4,10:11='&&',<AND>,1:10], [@5,13:17='brown',<ID>,1:13], " +
            "[@6,18:18=')',<RPAREN>,1:18], [@7,19:19='>',<RDELIM>,1:19], [@8,20:20='\\n',<NEWLINE>,1:20], " +
            "[@9,21:24='    ',<INDENT>,2:0], [@10,25:27='fox',<TEXT>,2:4], [@11,28:28='\\n',<NEWLINE>,2:7], " +
            "[@12,29:32='    ',<INDENT>,3:0], [@13,33:33='<',<LDELIM>,3:4], [@14,34:39='elseif',<ELSEIF>,3:5], " +
            "[@15,40:40='(',<LPAREN>,3:11], [@16,41:46='jumped',<ID>,3:12], [@17,47:47=')',<RPAREN>,3:18], " +
            "[@18,48:48='>',<RDELIM>,3:19], [@19,49:49='\\n',<NEWLINE>,3:20], " +
            "[@20,50:57='        ',<INDENT>,4:0], [@21,58:61='over',<TEXT>,4:8], [@22,62:62='\\n',<NEWLINE>,4:12], " +
            "[@23,63:66='    ',<INDENT>,5:0], [@24,67:69='the',<TEXT>,5:4], [@25,70:70='\\n',<NEWLINE>,5:7], " +
            "[@26,71:74='lazy',<TEXT>,6:0], [@27,75:75='<',<LDELIM>,6:4], [@28,76:80='endif',<ENDIF>,6:5], " +
            "[@29,81:81='>',<RDELIM>,6:10], [@30,82:82='\\n',<NEWLINE>,6:11], [@31,83:85='dog',<TEXT>,7:0]]";
        CheckTokens(template, expected);
        const string expectedNoNewLine =
            "[[@0,0:0='<',<LDELIM>,1:0], [@1,1:2='if',<IF>,1:1], [@2,3:3='(',<LPAREN>,1:3], " +
            "[@3,4:8='quick',<ID>,1:4], [@4,10:11='&&',<AND>,1:10], [@5,13:17='brown',<ID>,1:13], " +
            "[@6,18:18=')',<RPAREN>,1:18], [@7,19:19='>',<RDELIM>,1:19], [@8,25:27='fox',<TEXT>,2:4], " +
            "[@9,33:33='<',<LDELIM>,3:4], [@10,34:39='elseif',<ELSEIF>,3:5], [@11,40:40='(',<LPAREN>,3:11], " +
            "[@12,41:46='jumped',<ID>,3:12], [@13,47:47=')',<RPAREN>,3:18], [@14,48:48='>',<RDELIM>,3:19], " +
            "[@15,58:61='over',<TEXT>,4:8], [@16,67:69='the',<TEXT>,5:4], [@17,71:74='lazy',<TEXT>,6:0], " +
            "[@18,75:75='<',<LDELIM>,6:4], [@19,76:80='endif',<ENDIF>,6:5], " +
            "[@20,81:81='>',<RDELIM>,6:10], [@21,83:85='dog',<TEXT>,7:0]]";
        CheckTokens(template, expectedNoNewLine, ignoreNewLine:true, copyTokenText:true);
    }

    [Fact]
    public void TestTokenizeInsideNoNewLineBigString1() {
        const string template = """

            	<if(x)>
            		foo
            	<endif>
            	<x>
            """;
        const string expectedNoNewLine =
            "[[@0,2:2='<',<LDELIM>,1:1], [@1,3:4='if',<IF>,1:2], [@2,5:5='(',<LPAREN>,1:4], [@3,6:6='x',<ID>,1:5], " +
            "[@4,7:7=')',<RPAREN>,1:6], [@5,8:8='>',<RDELIM>,1:7], [@6,12:14='foo',<TEXT>,2:2], " +
            "[@7,17:17='<',<LDELIM>,3:1], [@8,18:22='endif',<ENDIF>,3:2], [@9,23:23='>',<RDELIM>,3:7], " +
            "[@10,26:26='<',<LDELIM>,4:1], [@11,27:27='x',<ID>,4:2], [@12,28:28='>',<RDELIM>,4:3]]";
        CheckTokens(template, expectedNoNewLine, ignoreNewLine:true, copyTokenText:true);
    }

    [Fact]
    public void TestTokenizeInsideNoNewLineBigString2() {
        const string template = """

            foo
            
            
            
                bar
            """;
        // skip all the newlines and indents
        const string expectedNoNewLine = "[[@0,1:3='foo',<TEXT>,1:0], [@1,12:14='bar',<TEXT>,5:4]]";
        CheckTokens(template, expectedNoNewLine, ignoreNewLine:true, copyTokenText:true);
    }

    [Fact]
    public void TestBoolConstants() {
        const string template = "<if(true)>hello<elseif(false)>world<endif>";
        const string expected =
            "[[@0,0:0='<',<LDELIM>,1:0], [@1,1:2='if',<IF>,1:1], [@2,3:3='(',<LPAREN>,1:3], " +
            "[@3,4:7='true',<TRUE>,1:4], [@4,8:8=')',<RPAREN>,1:8], [@5,9:9='>',<RDELIM>,1:9], " +
            "[@6,10:14='hello',<TEXT>,1:10], [@7,15:15='<',<LDELIM>,1:15], [@8,16:21='elseif',<ELSEIF>,1:16], " +
            "[@9,22:22='(',<LPAREN>,1:22], [@10,23:27='false',<FALSE>,1:23], [@11,28:28=')',<RPAREN>,1:28], " +
            "[@12,29:29='>',<RDELIM>,1:29], [@13,30:34='world',<TEXT>,1:30], [@14,35:35='<',<LDELIM>,1:35], " +
            "[@15,36:40='endif',<ENDIF>,1:36], [@16,41:41='>',<RDELIM>,1:41]]";
        CheckTokens(template, expected);
    }

    [Fact]
    public void TestTrailingIndent() {
        const string template = "   hello\n   world\n   ";
        const string expected =
            "[[@0,0:2='   ',<INDENT>,1:0], [@1,3:7='hello',<TEXT>,1:3], [@2,8:8='\\n',<NEWLINE>,1:8], " +
            "[@3,9:11='   ',<INDENT>,2:0], [@4,12:16='world',<TEXT>,2:3], [@5,17:17='\\n',<NEWLINE>,2:8], " +
            "[@6,18:20='   ',<TEXT>,3:0]]";
        CheckTokens(template, expected);
    }

    [Fact]
    public void TestIgnoreSpaceAfterEscape() {
        const string template = "hello<\\\\> \t \r\n   world";
        const string expected =
            "[[@0,0:4='hello',<TEXT>,1:0], [@1,17:21='world',<TEXT>,2:3]]";
        CheckTokens(template, expected);
    }

    [Fact]
    public void TestTokenToString() {
        var lexer = new TemplateLexer(_errorListener, new AntlrInputStream(""));
        var factory = lexer.TokenFactory;
        var simpleToken = factory.Create(1, "hello");
        Assert.NotNull(simpleToken);
        var eofToken = factory.Create(TemplateLexer.EOF, null);
        Assert.NotNull(eofToken);
        Assert.Equal("[@-1,0:0='<no text>',<EOF>,1:-1]", eofToken.ToString());
    }

    [Theory]
    // same length as a keyword, differing in the first or in the last character
    [InlineData("xf")] [InlineData("ix")]
    [InlineData("xlse")] [InlineData("elsx")]
    [InlineData("xrue")] [InlineData("trux")]
    [InlineData("xndif")] [InlineData("endix")]
    [InlineData("xuper")] [InlineData("supex")]
    [InlineData("xalse")] [InlineData("falsx")]
    [InlineData("xlseif")] [InlineData("elseix")]
    // starting with a keyword
    [InlineData("iffy")] [InlineData("elsewhere")] [InlineData("trueish")] [InlineData("endifs")]
    [InlineData("superb")] [InlineData("falsehood")] [InlineData("elseiffy")]
    public void TestIdentifiersResemblingKeywords(string word) {
        var tokens = Tokenize($"<{word}>");
        Assert.Equal(3, tokens.Count);
        Assert.Equal(TemplateParser.ID, tokens[1].Type);
        Assert.Equal(word, tokens[1].Text);
        Assert.Empty(Errors);
    }

    [Fact]
    public void TestFullyQualifiedTemplateReference() {
        // an identifier may start with a slash, as in a reference to a template by its full path
        var tokens = Tokenize("</sub/x()>");
        Assert.Equal(5, tokens.Count);
        Assert.Equal(TemplateParser.ID, tokens[1].Type);
        Assert.Equal("/sub/x", tokens[1].Text);
        Assert.Empty(Errors);
    }

}

