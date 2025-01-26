using System.Globalization;

namespace StringTemplate5.Runtime;

internal class NumberRenderer : IAttributeRenderer {

    public string Render(object obj, string? formatString, CultureInfo culture) {
        // o will be instanceof Number
        return formatString == null ? obj.ToString()! : string.Format(culture, formatString, obj);
    }

}
