namespace StringTemplate5;

public static class TemplateLookupExtensions {

    // Finds a template by its full name, and throws a TemplateException if the lookup has no such template
    // that code outside the templates can use: a frozen library refuses a template that is not public.
    // Why a template file failed to compile is not said here: it goes to the listener of the library.
    public static ITemplate GetRequiredTemplate(this ITemplateLookup lookup, string name) =>
        lookup.FindTemplate(name) ??
        throw new TemplateException(new LookupMessage(TemplateErrorType.NoSuchTemplate, name));

    private sealed class LookupMessage(TemplateErrorType errorType, string name) :
        TemplateMessage(errorType, null, [name]) {

        public override string Message => string.Format(ErrorType.GetMessageFormat(), _arg0);

    }

}
