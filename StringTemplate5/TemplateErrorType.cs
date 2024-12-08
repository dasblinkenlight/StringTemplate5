using System.Diagnostics;

namespace StringTemplate5;

[DebuggerDisplay("{Message}")]
public sealed class TemplateErrorType {

    // RUNTIME SEMANTIC ERRORS
    public static TemplateErrorType NO_SUCH_TEMPLATE { get; } = new("no such template: {0}");
    public static TemplateErrorType NO_IMPORTED_TEMPLATE { get; } = new("no such template: super.{0}");
    public static TemplateErrorType NO_SUCH_ATTRIBUTE { get; } = new("attribute {0} isn't defined");
    public static TemplateErrorType NO_SUCH_ATTRIBUTE_PASS_THROUGH { get; } = new("could not pass through undefined attribute {0}");
    public static TemplateErrorType REF_TO_IMPLICIT_ATTRIBUTE_OUT_OF_SCOPE { get; } = new("implicitly-defined attribute {0} not visible");
    public static TemplateErrorType MISSING_FORMAL_ARGUMENTS { get; } = new("missing argument definitions");
    public static TemplateErrorType NO_SUCH_PROPERTY { get; } = new("no such property or can't access: {0}");
    public static TemplateErrorType MAP_ARGUMENT_COUNT_MISMATCH { get; } = new("iterating through {0} values in zip map but template has {1} declared arguments");
    public static TemplateErrorType ARGUMENT_COUNT_MISMATCH { get; } = new("passed {0} arg(s) to template {1} with {2} declared arg(s)");
    public static TemplateErrorType EXPECTING_STRING { get; } = new("function {0} expects a string not {1}");
    public static TemplateErrorType CANT_IMPORT { get; } = new("can't find template(s) in import \"{0}\"");

    // COMPILE-TIME SYNTAX/SEMANTIC ERRORS
    public static TemplateErrorType SYNTAX_ERROR { get; } = new("{0}");
    public static TemplateErrorType TEMPLATE_REDEFINITION { get; } = new("redefinition of template {0}");
    public static TemplateErrorType EMBEDDED_REGION_REDEFINITION { get; } = new("region {0} is embedded and thus already implicitly defined");
    public static TemplateErrorType REGION_REDEFINITION { get; } = new("redefinition of region {0}");
    public static TemplateErrorType HIDDEN_EMBEDDED_REGION_DEFINITION { get; } = new("the explicit definition of region {0} hides an embedded definition in the same group");
    public static TemplateErrorType MAP_REDEFINITION { get; } = new("redefinition of dictionary {0}");
    public static TemplateErrorType ALIAS_TARGET_UNDEFINED { get; } = new("cannot alias {0} to undefined template: {1}");
    public static TemplateErrorType TEMPLATE_REDEFINITION_AS_MAP { get; } = new("redefinition of template {0} as a map");
    public static TemplateErrorType LEXER_ERROR { get; } = new("{0}");
    public static TemplateErrorType NO_DEFAULT_VALUE { get; } = new("missing dictionary default value");
    public static TemplateErrorType NO_SUCH_FUNCTION { get; } = new("no such function: {0}");
    public static TemplateErrorType NO_SUCH_REGION { get; } = new("template {0} doesn't have a region called {1}");
    public static TemplateErrorType NO_SUCH_OPTION { get; } = new("no such option: {0}");
    public static TemplateErrorType INVALID_TEMPLATE_NAME { get; } = new("invalid template name or path: {0}");
    public static TemplateErrorType ANON_ARGUMENT_MISMATCH { get; } = new("anonymous template has {0} arg(s) but mapped across {1} value(s)");
    public static TemplateErrorType REQUIRED_PARAMETER_AFTER_OPTIONAL { get; } = new("Optional parameters must appear after all required parameters");
    public static TemplateErrorType INVALID_DELIMITER { get; } = new("Invalid template delimiter: \"{0}\"");

    // INTERNAL ERRORS
    public static TemplateErrorType INTERNAL_ERROR { get; } = new("{0}");
    public static TemplateErrorType WRITE_IO_ERROR { get; } = new("error writing output caused by");
    public static TemplateErrorType CANT_LOAD_GROUP_FILE { get; } = new("can't Load group file {0}");

    public string Message { get; }

    private TemplateErrorType(string message) {
        Message = message;
    }

}
