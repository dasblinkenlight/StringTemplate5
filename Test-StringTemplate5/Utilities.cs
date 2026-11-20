using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using StringTemplate5;
using StringTemplate5.Runtime;

namespace Test_StringTemplate5;

internal static class Utilities {

    public static IEnumerable<string> GetTemplateNames(this ITemplateGroup group) {
        if (group is not TemplateGroup tg) {
            return ImmutableArray<string>.Empty;
        }
        return tg.TemplateNames;
    }

    public static bool TryGetTemplate(
        this ITemplateGroup group,
        string name,
        [MaybeNullWhen(returnValue: false)] out ITemplate template
    ) {
        template = group.FindTemplate(name);
        return template != null;
    }

    public static bool TryGetDictionary(
        this ITemplateGroup group,
        string name,
        [MaybeNullWhen(returnValue: false)] out ITemplateDictionary dictionary
    ) {
        dictionary = group.FindDictionary(name);
        return dictionary != null;
    }

    public static void ImportTemplates(this ITemplateGroup group, ITemplateGroup importGroup) =>
        ((TemplateGroup)group).ImportTemplatesInGroup((TemplateGroup)importGroup);

}
