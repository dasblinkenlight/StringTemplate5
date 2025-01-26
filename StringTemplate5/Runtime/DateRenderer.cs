using System;
using System.Collections.Generic;
using System.Globalization;

namespace StringTemplate5.Runtime;

internal class DateRenderer : IAttributeRenderer {

    private static readonly IDictionary<string,string> _formatToInt =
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

    public string Render(object obj, string? formatString, CultureInfo locale) {
        var d = obj switch {
            DateTime time => time,
            DateTimeOffset offset => offset,
            _ => throw new ArgumentException("Date renderer expects DateTime or DateTimeOffset")
        };
        formatString ??= "short";
        return d.ToString(
            _formatToInt.TryGetValue(formatString, out var dateFormat) ? dateFormat : formatString,
            locale);
    }

}
