namespace StringTemplate5;

public static class TemplateLookupExtensions {

    // Finds a template by its full name, and throws TemplateException if the lookup returns no visible template.
    public static ITemplate GetRequiredTemplate(this ITemplateLookup lookup, string name) =>
        lookup.FindTemplate(name) ??
        throw new TemplateException(new LookupMessage(TemplateErrorType.NoSuchTemplate, name));

    private sealed class LookupMessage(TemplateErrorType errorType, string name) :
        TemplateMessage(errorType, null, [name]) {

        public override string Message => string.Format(ErrorType.GetMessageFormat(), _arg0);

    }

}
