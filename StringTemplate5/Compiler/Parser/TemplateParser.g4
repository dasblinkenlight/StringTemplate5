parser grammar TemplateParser;

options {
    tokenVocab=TemplateLexer;
    language=CSharp;
}

templateAndEOF : template EOF;

template : element* ;

element
    :    INDENT
    ;
