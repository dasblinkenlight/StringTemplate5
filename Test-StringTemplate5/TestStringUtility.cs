using StringTemplate5.Compiler;

namespace Test_StringTemplate5;

public class TestStringUtility {

    public static readonly TheoryData<string,string,int> unquoteData = new() {
        { "\"\"",    "",      1 },
        { "\"xyz\"", "xyz",   1 },
        { "<>",      "",      1 },
        { "<xyz>",   "xyz",   1 },
        { "<<>>",    "<>",    1 },
        { "<<xyz>>", "<xyz>", 1 },
        { "<<>>",    "",      2 },
        { "<<xyz>>", "xyz",   2 },
        { "<%%>",    "",      2 },
        { "<%xyz%>", "xyz",   2 }
    };

    public static readonly TheoryData<string,string> replaceEscapesData = new() {
        { "",            ""           },
        { "\n",         @"\n"         },
        { "\nx\ty\rz",  @"\nx\ty\rz"  },
        { "\n\r\n\r\n", @"\n\r\n\r\n" },
        {"xyz\t",       @"xyz\t"      },
        {"xyz",          "xyz"        }
    };

    public static readonly TheoryData<string,string> trimLinesData = new() {
        { "",                  ""          },
        { "\n",                ""          },
        { "\r\n",              ""          },
        { "\r\n\r\n",          ""          },
        { "\r\nx\r\n",         "x"         },
        { "x\r\n",             "x"         },
        { "\r\nx",             "x"         },
        { "\n\n",              ""          },
        { "\nx\n",             "x"         },
        { "x\n",               "x"         },
        { "\nx",               "x"         },
        { "\n\r\n",            ""          },
        { "\r\nx\n",           "x"         },
        { "\r\n\r\n\r\n",      "\r\n"      },
        { "\r\n\r\nx\r\n\r\n", "\r\nx\r\n" },
        { "x\r\n\r\n",         "x\r\n"     },
        { "\r\n\r\nx",         "\r\nx"     },
        { "\n\n\n",            "\n"        },
        { "\n\nx\n\n",         "\nx\n"     },
        { "x\n\n",             "x\n"       },
        { "\n\nx",             "\nx"       },
        { "\n\r\n\r\n",        "\r\n"      }
    };

    public static readonly TheoryData<string,string> unescapeData = new() {
        { "",            ""          },
        { "\\n",         "\n"        },
        {@"\nx\ty\rz",  "\nx\ty\rz"  },
        {@"\n\r\n\r\n", "\n\r\n\r\n" },
        {@"xyz\t",       "xyz\t"     },
        { "xyz",          "xyz"      }
    };

    public static readonly TheoryData<string,string> replaceEscapedRightAngleData = new() {
        { "",        ""        },
        { "<\\>",    "<\\>"    },
        {@"<\\>",   @"<\\>"    },
        { "<<a>\\>", "<<a>>"   },
        { "\\n",     "\\n"     },
        { "<<\\>>>", "<<\\>>>" },
        { "<<\\>>",  "<<>>"    }
    };

    [Theory]
    [MemberData(nameof(unquoteData))]
    public void TestUnquote(string input, string expected, int quoteLength) =>
        Assert.Equal(expected, input.Unquote(quoteLength));

    [Theory]
    [MemberData(nameof(trimLinesData))]
    public void TestTrimNewLines(string input, string expected) =>
        Assert.Equal(expected, input.TrimOneNewLineOnBothEnds());

    [Theory]
    [MemberData(nameof(replaceEscapesData))]
    public void TestReplaceEscapes(string input, string expected) =>
        Assert.Equal(expected, input.ReplaceEscapes());

    [Theory]
    [MemberData(nameof(unescapeData))]
    public void TestUnescape(string input, string expected) =>
        Assert.Equal(expected, input.Unescape());

    [Theory]
    [MemberData(nameof(replaceEscapedRightAngleData))]
    public void TestReplaceEscapedRightAngle(string input, string expected) =>
        Assert.Equal(expected, input.ReplaceEscapedRightAngle());

}
