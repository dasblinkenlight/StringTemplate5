using System.Collections.Generic;

namespace StringTemplate5.Compiler;

public class TemplateCompiler {
    private static readonly Dictionary<string, object?> BuildInFunctions = new() {
        {"first", null},
        {"last", null},
        {"rest", null},
        {"trunc", null},
        {"strip", null},
        {"trim", null},
        {"length", null},
        {"strlen", null},
        {"reverse", null},
    };

    private static readonly Dictionary<string,object?> SupportedOptions = new() {
        {"anchor", null},
        {"format", null},
        {"null", null},
        {"separator", null},
        {"wrap", null},
    };

    public static bool IsBuiltinFunction(string name) => BuildInFunctions.ContainsKey(name);

    public static bool IsSupportedOption(string name) => SupportedOptions.ContainsKey(name);

}
