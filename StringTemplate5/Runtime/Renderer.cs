using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security;
using System.Text;
using System.Web;

namespace StringTemplate5.Runtime;

internal static class Renderer {

    private static readonly IDictionary<string,string> _dateFormatLookup =
        new Dictionary<string,string> {
            {"short", "g"},
            {"long", "f"},
            {"full", "F"},

            {"date:short", "d"},
            {"date:long", "D"},
            {"date:full", "D"},

            {"time:short", "t"},
            {"time:long", "T"},
            {"time:full", "T"},
        };

    public static string ForDate(object obj, string? formatString, CultureInfo locale) {
        var d = obj switch {
            DateTime time => time,
            DateTimeOffset offset => offset,
            _ => throw new ArgumentException("Date renderer expects DateTime or DateTimeOffset")
        };
        formatString ??= "short";
        return d.ToString(
            _dateFormatLookup.TryGetValue(formatString, out var dateFormat) ? dateFormat : formatString,
            locale);
    }

    public static string ForNumber(object obj, string? formatString, CultureInfo culture) {
        // o will be instanceof Number
        return formatString == null ? obj.ToString()! : string.Format(culture, formatString, obj);
    }

    // trim(s) and strlen(s) built-in funcs; these are Format options
    public static string ForString(object obj, string? formatString, CultureInfo culture) {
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
