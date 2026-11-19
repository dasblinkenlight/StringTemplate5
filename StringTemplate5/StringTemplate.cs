using StringTemplate5.Runtime;

namespace StringTemplate5;

// Where users start: it creates the builders, and the objects that users pass to them,
// so that users name no other type of this project
public static class StringTemplate {

    public static ITemplateLibraryBuilder CreateLibraryBuilder() => new TemplateLibraryBuilder();

    public static ITemplateRendererBuilder CreateRendererBuilder() => new TemplateRendererBuilder();

    public static IRuntimeVariables RuntimeVariables() => new Runtime.RuntimeVariables();

}
