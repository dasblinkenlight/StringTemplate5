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
    :   { TokenStream.LT(1).Column == 0 }? INDENT? COMMENT NEWLINE?
    |   elemIndent=INDENT? singleElement
    |   ifstatOptIndent
    |   regionOptIndent
    ;

singleElement
    :   LDELIM expr exprOptions? RDELIM
    |   TEXT
    |   NEWLINE
    |   COMMENT
    ;

regionOptIndent
    :   indentBefore=INDENT? region
        // consume \n for <@end> on line by itself if multi-line embedded region
        ({ _localctx.Start.Line != TokenStream.LT(1).Line }? NEWLINE)?
    ;

region
    :    LDELIM AT ID indentedIfNull=RDELIM
        { if (TokenStream.LT(1).Type != NEWLINE) { _localctx.indentedIfNull = null; } }
        template
        indentAfter=INDENT? LDELIM REGION_END RDELIM
    ;

subtemplate // ignore final INDENT before } as it's not part of the outer indent
    :   LCURLY subtemplateargs? template INDENT? RCURLY
    ;

subtemplateargs
    :   ( ID COMMA )* ID PIPE
    ;

ifstatOptIndent
    :   INDENT? ifstat
        // consume \n for <endif> on line by itself if multi-line IF
        ({ _localctx.Start.Line != TokenStream.LT(1).Line }? NEWLINE)?
    ;

ifstat
    :   INDENT? LDELIM IF LPAREN conditional RPAREN indentedIfNull=RDELIM
            { if (TokenStream.LT(1).Type != NEWLINE) { _localctx.indentedIfNull = null; } }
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
    |   BANG op=conditional
    |   lhs=conditional AND rhs=conditional
    |   lhs=conditional OR rhs=conditional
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
    :   primary ( DOT memberRef )*
    ;

memberRef
    :   ID
    |   LPAREN expr RPAREN
    ;

primary
    :   TRUE
    |   FALSE
    |   STRING
    |   AT SUPER DOT includeSuper=ID LPAREN RPAREN
    |   AT includeRegion=ID LPAREN RPAREN
    |   (SUPER DOT)? invoke
    |   id=ID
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
