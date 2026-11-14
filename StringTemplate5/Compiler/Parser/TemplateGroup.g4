grammar TemplateGroup;

@header{
using StringTemplate5.Compiler;
}

// Parser rules

group
    :   delimiters? imports? definition* EOF
    ;

definition
    :   templateDef
    |   templateAlias
    |   dictDef
    |   publicDeclaration
    ;

delimiters
    :   DELIMITERS startDelim=STRING COMMA stopDelim=STRING
    ;

imports
    :   ( IMPORT STRING )+
    ;

templateAlias
    :   publicModifier? to=ID TMPL_ASSIGN from=ID // alias one template to another
    ;

templateDef
    :   ( AT enclosing=ID DOT name=ID LPAREN RPAREN | publicModifier? name=ID LPAREN formalArgs? RPAREN )
        TMPL_ASSIGN
        (   STRING          // "..."
        |   BIGSTRING       // <<...>>
        |   BIGSTRING_NO_NL // <%...%>
        )
    ;

formalArgs
    : formalArg ( COMMA formalArg )*
    ;

formalArg
    : ID
        ( ASSIGN
            (    STRING
            |    ANON_TEMPLATE
            |    TRUE
            |    FALSE
            |    LBRACK RBRACK
            )
        )?
    ;

dictDef
    : publicModifier? ID TMPL_ASSIGN LBRACK dictPairs? RBRACK
    ;

// makes a template public in this group without defining it here, e.g. an imported one
publicDeclaration
    :   publicModifier name=ID
    ;

publicModifier
    :   { TokenStream.LT(1).Text == "public" }? ID
    ;

dictPairs
    :   keyValuePair
        ( COMMA keyValuePair )*
        ( COMMA defaultKvp=defaultValuePair )?
    |   defaultKvp=defaultValuePair
    ;

keyValuePair
    :   STRING COLON keyValue
    ;

defaultValuePair
    :   DEFAULT COLON keyValue
    ;

keyValue
    :   BIGSTRING
    |   BIGSTRING_NO_NL
    |   ANON_TEMPLATE
    |   STRING
    |   TRUE
    |   FALSE
    |   LBRACK RBRACK
    |   { TokenStream.LT(1).Text is "key" or "null" }? ID
    |   // empty value is recognized, but reported as an error
    ;

// Lexer rules

// keywords
TRUE        : 'true' ;
FALSE       : 'false' ;
IMPORT      : 'import' ;
DELIMITERS  : 'delimiters' ;
DEFAULT     : 'default';

// symbols
AT          : '@' ;
COLON       : ':' ;
COMMA       : ',' ;
LBRACK      : '[' ;
RBRACK      : ']' ;
LPAREN      : '(' ;
RPAREN      : ')' ;
LDBLANGLE   : '<<' ;
RDBLANGLE   : '>>' ;
LPCTANGLE   : '<%' ;
RPCTANGLE   : '%>' ;
DOT         : '.' ;
ASSIGN      : '=' ;
TMPL_ASSIGN : '::=' ;

STRING
    :   '"'
        (   '\\' '"'
        |   '\\' ~ '"'
        |   '\\n'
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
        )*?
        RDBLANGLE
    ;

BIGSTRING_NO_NL // same as BIGSTRING but means ignore newlines later
    :   LPCTANGLE .*? RPCTANGLE
    ;

ANON_TEMPLATE
    :   '{'  ( '\\{' | '\\}' | ANON_TEMPLATE | ~[{}] )*  '}'
    ;

ID  :   ('a'..'z'|'A'..'Z'|'_') ('a'..'z'|'A'..'Z'|'0'..'9'|'-'|'_')*
    ;

COMMENT
    :   '/*' .*? '*/' -> channel(HIDDEN) ;

LINE_COMMENT
    :   '//' ~ [\r\n]* -> channel(HIDDEN) ;

WS
    :   (' '|'\r'|'\t'|'\n') -> channel(HIDDEN) ;
