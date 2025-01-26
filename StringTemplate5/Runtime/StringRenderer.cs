using System.Globalization;
using System.Security;
using System.Text;
using System.Web;

namespace StringTemplate5.Runtime;

internal class StringRenderer : IAttributeRenderer {

    // trim(s) and strlen(s) built-in funcs; these are Format options
    public string Render(object obj, string? formatString, CultureInfo culture) {
        var s = (string)obj;
        return formatString switch {
            null => s,
            "upper" => culture.TextInfo.ToUpper(s),
            "lower" => culture.TextInfo.ToLower(s),
            "cap" => s.Length > 0 ? culture.TextInfo.ToUpper(s[0]) + s[1..] : s,
            "url-encode" => HttpUtility.UrlEncode(s, Encoding.UTF8),
            "xml-encode" => SecurityElement.Escape(s),
            _ => string.Format(culture, formatString, s)
        };
    }

}
