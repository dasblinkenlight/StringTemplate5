grammar TemplateGroup;

@header{
using StringTemplate5.Compiler;
}

group
    :   delimiters?
        ( IMPORT STRING )*
        def *
        EOF
    ;

groupName
    :   ID (DOT ID )*
    ;

delimiters
    :   ID open=STRING COMMA close=STRING
    ;

/** Match template and dictionary defs outside of (...)+ loop in group.
 *  The key is catching while still in the loop; must keep prediction of
 *  elements separate from "stay in loop" prediction.
 */
def
    :   templateDef
    |   dictDef
    ;

templateDef
    :   (   '@' enclosing=ID DOT name=ID LPAREN RPAREN
        |   name=ID LPAREN formalArgs? RPAREN
        )
        DEFINEAS
        (   STRING
        |   BIGSTRING
        |   BIGSTRING_NO_NL
        )
    |   alias=ID DEFINEAS target=ID
    ;

formalArgs
    :   formalArg (COMMA formalArg)*
    ;

formalArg
    :   ID
        (   EQUALS (STRING|ANONYMOUS_TEMPLATE|TRUE|FALSE)
        |   EQUALS LBRACK RBRACK
        )?
    ;

dictDef
    :   ID DEFINEAS LBRACK dictPairs? RBRACK
    ;

dictPairs
    :   keyValuePair
        ( COMMA keyValuePair )*
        ( COMMA defaultValuePair )?
    |   defaultValuePair
    ;

defaultValuePair
    :   'default' ':' keyValue
    ;

keyValuePair
    :   STRING ':' keyValue
    ;

keyValue
    :   BIGSTRING
    |   BIGSTRING_NO_NL
    |   ANONYMOUS_TEMPLATE
    |   STRING
    |   TRUE
    |   FALSE
    |   LBRACK RBRACK
    |   ID
    ;

ID  :   ('a'..'z'|'A'..'Z'|'_') ('a'..'z'|'A'..'Z'|'0'..'9'|'-'|'_')*
    ;

STRING
    :   '"'
        (   '\\' '"'
        |   '\\' ~ '"'
        |   '\n'
        |   ~('\\' | '"' | '\n')
        )*?
        '"'
    ;

/** Match <<...>> but also allow <<..<x>>> so we can have tag on end.
 *  Escapes: >\> means >> inside of <<...>>.
 *  Escapes: \>> means >> inside of <<...>> unless at end like <<...\>>>>.
 *  In that case, use <%..>>%> instead.
 */
BIGSTRING
    :   LDBLANGLE
        (   '\\'  '>' // \> escape
        |   '\\' ~'>' // allow this but don't collapse in action
        |  ~'\\'
        )*
        RDBLANGLE
    ;

BIGSTRING_NO_NL // same as BIGSTRING but means ignore newlines later
    :   LPCTANGLE .*? RPCTANGLE
    ;

ANONYMOUS_TEMPLATE
    :   '{'  ( ANONYMOUS_TEMPLATE | ~[{}] )*  '}'
    ;

// keywords
TRUE      : 'true' ;
FALSE     : 'false' ;
IMPORT    : 'import' ;

// symbols
COMMA     : ',' ;
LBRACK    : '[' ;
RBRACK    : ']' ;
LPAREN    : '(' ;
RPAREN    : ')' ;
LDBLANGLE : '<<' ;
RDBLANGLE : '>>' ;
LPCTANGLE : '<%' ;
RPCTANGLE : '%>' ;
DOT       : '.' ;
EQUALS    : '=' ;
DEFINEAS  : '::=' ;

COMMENT
    :   '/*' .*? '*/' -> channel(HIDDEN) ;

LINE_COMMENT
    :   '//' ~('\n'|'\r')* '\r'? '\n' -> channel(HIDDEN) ;

WS
    :   (' '|'\r'|'\t'|'\n') -> channel(HIDDEN) ;
