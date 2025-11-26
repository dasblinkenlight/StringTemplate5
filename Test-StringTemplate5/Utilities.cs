using System.Collections.Immutable;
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

    public static void ImportTemplates(this ITemplateGroup group, ITemplateGroup importGroup) =>
        ((TemplateGroup)group).ImportTemplatesInGroup((TemplateGroup)importGroup);

}
