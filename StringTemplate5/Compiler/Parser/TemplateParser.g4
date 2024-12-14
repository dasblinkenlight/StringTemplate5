parser grammar TemplateParser;

options {
tokenVocab=TemplateLexer;
}

@header{
using StringTemplate5.Compiler;
}

fullTemplate : template EOF;

template : element* ;

element
    :   INDENT? COMMENT NEWLINE
    |   TEXT
    |   NEWLINE
    |   COMMENT
    |   LDELIM expr exprOptions? RDELIM
    |   ifstat
    |   INDENT? region
    ;

region
    :   LDELIM AT ID RDELIM
        template
        INDENT? LDELIM REGION_END RDELIM
    ;

subtemplate // ignore final INDENT before } as it's not part of outer indent
    :   LCURLY subtemplateargs? template INDENT? RCURLY
    ;

subtemplateargs
    :   ( ID COMMA )* ID PIPE
    ;

ifstat
    :   INDENT? LDELIM IF LPAREN conditional RPAREN RDELIM
            template
            elseifstat *
            elsestat ?
            INDENT? LDELIM ENDIF
        RDELIM
    ;

elseifstat
    :   INDENT? LDELIM ELSEIF LPAREN conditional RPAREN RDELIM template
    ;

elsestat
    :   INDENT? LDELIM ELSE RDELIM template
    ;

conditional
    :   memberExpr
    |   BANG conditional
    |   conditional AND conditional
    |   conditional OR conditional
    ;

exprOptions
    :   SEMI option ( COMMA option )* ;

option
    :   { TemplateCompiler.IsSupportedOption(TokenStream.LT(1).Text) }? ID (EQUALS exprNoComma )?
    ;

exprNoComma
    :   memberExpr (COLON mapTemplateRef)?
    ;

// more complicated than necessary to avoid backtracking, which ruins
// error handling
expr
    :   memberExpr
        (COMMA zip=memberExpr (COMMA memberExpr)* COLON mapTemplateRef)?
        (COLON map=mapTemplateRef (COMMA mapTemplateRef)* )*
    ;

mapTemplateRef
    :   invoke
    |   subtemplate
    |   LPAREN expr RPAREN LPAREN argExprList? RPAREN // include_ind
    ;

memberExpr
    :   primary ( DOT ( ID | LPAREN expr RPAREN ) )*
    ;

primary
    :   id=ID
    |   str=STRING
    |   TRUE
    |   FALSE
    |   AT SUPER DOT includeSuper=ID LPAREN RPAREN
    |   AT includeRegion=ID LPAREN RPAREN
    |   (superInvoke=SUPER DOT)? invoke
    |   subtemplate
    |   list
    |   LPAREN conditional RPAREN
    |   LPAREN expr RPAREN ( LPAREN argExprList? RPAREN ) ?
    ;

invoke
    : ID LPAREN args RPAREN
    ;

args
    :   argExprList
    |   namedArg (COMMA namedArg)* (COMMA ELLIPSIS)?
    |   ELLIPSIS
    |
    ;

argExprList : arg (COMMA arg)*;

arg : exprNoComma ;

namedArg : ID EQUALS arg;

list
    :   LBRACK ( exprNoComma ( COMMA exprNoComma) * ) ? RBRACK
    ;
