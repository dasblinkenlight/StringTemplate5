using System;

namespace StringTemplate5.Runtime;

internal sealed class TemplateArguments {

    public static readonly TemplateArguments Empty = new ([]);

    public object?[] Arguments { get; }

    public string[]? ArgNames { get; }

    public bool HasPassThrough { get; }

    public TemplateArguments(object?[] arguments, string[]? argNames = null, bool hasPassThrough = false) {
        Arguments = arguments;
        ArgNames = argNames;
        HasPassThrough = hasPassThrough;
    }

    public TemplateArguments Amend(object?[] extraArguments) {
        var args = new object?[Arguments.Length  + extraArguments.Length];
        Array.Copy(Arguments, 0, args, 0, Arguments.Length);
        Array.Copy(extraArguments, 0, args, Arguments.Length, extraArguments.Length);
        return new TemplateArguments(args, ArgNames, HasPassThrough);
    }

}
