using Antlr4.Runtime;

namespace StringTemplate5.Runtime;

internal enum TemplateReferenceKind {
    // a template called or mapped by name: <foo()>, <xs:foo()>
    Template,
    // a template called through super: <super.foo()>
    SuperTemplate,
    // a template whose name is computed at run time, so there is no name to check: <(name)()>
    IndirectTemplate,
    // a name that is not a parameter of the template: a dictionary, or an attribute supplied by a caller
    DictionaryOrAttribute,
    // a use of the output option, which needs an output resolver; it has no name: <x; output=...>
    Output
}

// A name that a template refers to, with the token to report it at
internal record TemplateReference(TemplateReferenceKind Kind, string? Name, IToken Token);
