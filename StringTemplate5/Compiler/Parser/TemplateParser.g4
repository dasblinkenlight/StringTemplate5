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
    :   LCURLY (( ID COMMA )* ID PIPE)? template INDENT? RCURLY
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
    :   { TemplateCompiler.IsSupportedOption(TokenStream.LT(1).Text) }? ID (EQUALS mapExpr )?
    ;

mapExpr
    :   memberExpr (COLON mapTemplateRef)?
    ;

// more complicated than necessary to avoid backtracking, which ruins
// error handling
expr
    :   memberExpr
        (COMMA memberExpr (COMMA memberExpr)* COLON mapTemplateRefList)? (COLON mapTemplateRefList)*
    ;

mapTemplateRefList
    :   mapTemplateRef (COMMA mapTemplateRef)*
    ;

mapTemplateRef
    :   invoke // direct named
    |   subtemplate // anonymous
    |   LPAREN expr RPAREN LPAREN argExprList? RPAREN // indirect named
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
    |   (invokeSuper=SUPER DOT)? invoke
    |   id=ID
    |   subtemplate
    |   list
    |   LPAREN expr RPAREN ( LPAREN argExprList? RPAREN ) ?
    |   LPAREN conditional RPAREN
    ;

invoke
    : ID LPAREN args RPAREN
    ;

args
    :   argExprList
    |   namedArgList (COMMA ELLIPSIS)?
    |   ELLIPSIS
    |
    ;

argExprList
    :   mapExpr (COMMA mapExpr)*
    ;

namedArgList
    :   namedArg (COMMA namedArg)*
    ;

namedArg
    : ID EQUALS mapExpr
    ;

list
    :   LBRACK ( mapExpr ( COMMA mapExpr) * ) ? RBRACK
    ;
