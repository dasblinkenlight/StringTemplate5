using System;
using StringTemplate5.Compiler;

namespace StringTemplate5.Testing;

internal static class TestUtilities {

    public static void ImportTemplates(this ITemplateGroup group, ITemplateGroup toImport) {
        if (group is not TemplateGroup theGroup || toImport is not TemplateGroup theGroupToImport) {
            throw new InvalidCastException();
        }
        theGroup.ImportTemplates(theGroupToImport);
    }

}
