using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;

namespace StringTemplate5.Compiler;

internal static partial class StringUtility {

    public static string Unquote(this string quoted, int lengthOfQuotes = 1) {
        var resultLength = quoted.Length - 2*lengthOfQuotes;
        // the input string must have quotes of quoteLength on both sides
        Debug.Assert(resultLength >= 0);
        return quoted.Substring(lengthOfQuotes, resultLength);
    }

    public static string TrimOneNewLineOnBothEnds(this string text) {
        var trimStart = text.StartsWith("\r\n") ? 2 : text.StartsWith('\n') ? 1 : 0;
        var trimEnd = text.EndsWith("\r\n") ? 2 : text.EndsWith('\n') ? 1 : 0;
        var remainingLength = text.Length - trimStart - trimEnd;
        // When the string has one newline, some double-counting may occur
        if (remainingLength <= 0) {
            return string.Empty;
        }
        return text.Substring(trimStart, remainingLength);
    }

    // The regular expressions below match only the keys of these maps, so a plain lookup
    // replaces a switch whose default arm could never run
    private static readonly Dictionary<string,string> Escapes = new() {
        ["\n"] = "\\n",
        ["\r"] = "\\r",
        ["\t"] = "\\t"
    };

    private static readonly Dictionary<string,string> Unescapes = new() {
        ["\\n"] = "\n",
        ["\\r"] = "\r",
        ["\\t"] = "\t"
    };

    [GeneratedRegex("[\n\r\t]")]
    private static partial Regex WhitespaceRegex();

    public static string ReplaceEscapes(this string s) =>
        WhitespaceRegex().Replace(s, match => Escapes[match.Value]);

    [GeneratedRegex(@"\\[nrt]")]
    private static partial Regex WhitespaceUnescapeRegex();

    public static string Unescape(this string s) =>
        WhitespaceUnescapeRegex().Replace(s, match => Unescapes[match.Value]);

    [GeneratedRegex(@"[\\]([^nrt\\])")]
    private static partial Regex RemoveSlashesRegex();

    public static string RemoveUnnecessarySlashes(this string s) =>
        RemoveSlashesRegex().Replace(s, "$1");

    /** Replace >\> with >> in s. Replace \>> unless prefix of \>>> with >>.
     *  Do NOT replace if it's &lt;\\&gt;
     */
    public static string ReplaceEscapedRightAngle(this string s) {
        var res = new StringBuilder();
        var i = 0;
        while (i != s.Length) {
            var c = s[i];
            switch (c) {
                case '<' when s[i..].StartsWith(@"<\\>"):
                    res.Append(@"<\\>");
                    i += @"<\\>".Length;
                    continue;
                case '>' when s[i..].StartsWith(">\\>"):
                    res.Append(">>");
                    i += ">\\>".Length;
                    continue;
                case '\\' when s[i..].StartsWith("\\>>") && !s[i..].StartsWith("\\>>>"):
                    res.Append(">>");
                    i += "\\>>".Length;
                    continue;
                default:
                    res.Append(c);
                    i++;
                    break;
            }
        }
        return res.ToString();
    }

}
