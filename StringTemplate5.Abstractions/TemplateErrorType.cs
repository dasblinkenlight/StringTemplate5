using System.Collections.Generic;

namespace StringTemplate5;

public enum TemplateErrorType {
    // Run-time semantic errors
    ErrorRunningTemplate,
    NoSuchTemplate,
    NoImportedTemplate,
    NoSuchAttribute,
    NoSuchAttributePassThrough,
    InconsistentFormalParameters,
    NoSuchProperty,
    ArgumentCountMismatch,
    ArgumentNameUnknown,
    ExpectingString,
    CantImport,
    InvalidTemplateNameSpecifier,
    // Compile-time syntax/semantic errors
    SyntaxError,
    InvalidCharacter,
    InvalidEscapeSequence,
    InvalidUnicodeCharacter,
    UnexpectedCharacter,
    NonTerminatedComment,
    MissingNewlineAfterEscape,
    MissingValueForKey,
    TemplateRedefinition,
    EmbeddedRegionRedefinition,
    RegionRedefinition,
    HiddenEmbeddedRegionDefinition,
    MapRedefinition,
    AliasTargetUndefined,
    TemplateRedefinitionAsMap,
    MapRedefinitionAsTemplate,
    LexerError,
    NoDefaultOptionValue,
    NoSuchRegion,
    NoSuchOption,
    MismatchedTemplateName,
    MapArgumentCountMismatch,
    AnonMapArgumentCountMismatch,
    RequiredParameterAfterOptional,
    InvalidDelimiter,
    DuplicateParameterName,
    ZipGroupRequiresTemplate,
    FunctionArgumentCountMismatch,
    PublicTemplateUndefined,
    NoSuchDictionary,
    TemplateNotPublic,
    DictionaryNotPublic,
    UnreachableTemplate,
    NoOutputResolver,
    OutputOptionWithoutResolver,
    // Run-time errors
    WriteIoError
}

public static class TemplateErrorTypeExtensions {

    // A lookup rather than a switch: every error type has a message, so a switch's default arm
    // could only run for a value outside the enum, which the lookup's default covers instead
    private static readonly Dictionary<TemplateErrorType,string> MessageFormats = new() {
        [TemplateErrorType.ErrorRunningTemplate] = "Error detected while running template {0}: {1}",
        [TemplateErrorType.NoSuchTemplate] = "no such template: {0}",
        [TemplateErrorType.NoImportedTemplate] = "no such template: super.{0}",
        [TemplateErrorType.NoSuchAttribute] = "attribute {0} isn't defined",
        [TemplateErrorType.NoSuchAttributePassThrough] = "could not pass through undefined attribute {0}",
        [TemplateErrorType.InconsistentFormalParameters] = "all templates in rotation group must have the same number of formal parameters; got [{0}]",
        [TemplateErrorType.NoSuchProperty] = "no such property or can't access: {0}",
        [TemplateErrorType.ArgumentNameUnknown] = "argument name does not match argument names in template: {0}",
        [TemplateErrorType.ArgumentCountMismatch] = "passed {0} arg(s) to template {1} with {2} declared arg(s)",
        [TemplateErrorType.ExpectingString] = "function {0} expects a string not {1}",
        [TemplateErrorType.CantImport] = "can't find template(s) in import \"{0}\"",
        [TemplateErrorType.InvalidTemplateNameSpecifier] = "invalid template name specifier in indirect template invocation",
        [TemplateErrorType.SyntaxError] = "{0}",
        [TemplateErrorType.InvalidCharacter] = "invalid character '{0}'",
        [TemplateErrorType.InvalidEscapeSequence] = "invalid escape sequence '\\{0}'",
        [TemplateErrorType.InvalidUnicodeCharacter] = "invalid unicode character '{0}'",
        [TemplateErrorType.UnexpectedCharacter] = "unexpected character '{0}' (was expecting '{1}')",
        [TemplateErrorType.NonTerminatedComment] = "non-terminated comment starting at {0}:{1}: '!{2}' is missing",
        [TemplateErrorType.MissingNewlineAfterEscape] = @"missing newline after newline escape <\\>",
        [TemplateErrorType.MissingValueForKey] = "missing value for key '{0}'",
        [TemplateErrorType.TemplateRedefinition] = "redefinition of template {0}",
        [TemplateErrorType.EmbeddedRegionRedefinition] = "region {0} is embedded and thus already implicitly defined",
        [TemplateErrorType.RegionRedefinition] = "redefinition of region {0}",
        [TemplateErrorType.HiddenEmbeddedRegionDefinition] = "the explicit definition of region {0} hides an embedded definition in the same group",
        [TemplateErrorType.MapRedefinition] = "redefinition of dictionary {0}",
        [TemplateErrorType.AliasTargetUndefined] = "cannot alias {0} to undefined template: {1}",
        [TemplateErrorType.TemplateRedefinitionAsMap] = "redefinition of template {0} as a map",
        [TemplateErrorType.MapRedefinitionAsTemplate] = "redefinition of map {0} as a template",
        [TemplateErrorType.LexerError] = "{0}",
        [TemplateErrorType.NoDefaultOptionValue] = "option {0} does not have a default; needs a value",
        [TemplateErrorType.NoSuchRegion] = "template {0} doesn't have a region called {1}",
        [TemplateErrorType.NoSuchOption] = "no such option: {0}",
        [TemplateErrorType.MismatchedTemplateName] = "file {0} must contain template with matching name; got: {1}",
        [TemplateErrorType.AnonMapArgumentCountMismatch] = "anonymous template has {0} declared parameter(s) but mapped across {1} value(s)",
        [TemplateErrorType.MapArgumentCountMismatch] = "template has {0} declared parameter(s) but mapped across {1} value(s)",
        [TemplateErrorType.RequiredParameterAfterOptional] = "Optional parameters must appear after all required parameters",
        [TemplateErrorType.InvalidDelimiter] = "Invalid template delimiter {0}, must be single-character string",
        [TemplateErrorType.DuplicateParameterName] = "Template already has a parameter called {0}",
        [TemplateErrorType.ZipGroupRequiresTemplate] = "Zip group of {0} elements needs to be mapped to a template group with {0} parameters",
        [TemplateErrorType.FunctionArgumentCountMismatch] = "function {0} expects a single argument",
        [TemplateErrorType.PublicTemplateUndefined] = "public template {0} is not defined",
        [TemplateErrorType.NoSuchDictionary] = "no such dictionary: {0}",
        [TemplateErrorType.TemplateNotPublic] = "template {0} is not public",
        [TemplateErrorType.DictionaryNotPublic] = "dictionary {0} is not public",
        [TemplateErrorType.UnreachableTemplate] = "template {0} is not public and is never used",
        [TemplateErrorType.NoOutputResolver] = "no output resolver is configured to write {0}",
        [TemplateErrorType.OutputOptionWithoutResolver] = "the output option is used, but no output resolver is configured",
        [TemplateErrorType.WriteIoError] = "error writing output caused by"
    };

    public static string GetMessageFormat(this TemplateErrorType errorType) =>
        MessageFormats.GetValueOrDefault(errorType, "{0}");


}
