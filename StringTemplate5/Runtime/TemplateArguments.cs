namespace StringTemplate5.Runtime;

public sealed class TemplateArguments {

    public static TemplateArguments Empty = new ([], null, false);

    public object?[] Arguments { get; }

    public string[]? ArgNames { get; }

    public bool HasPassThrough { get; }

    public TemplateArguments(object?[] arguments, string[]? argNames = null, bool hasPassThrough = false) {
        Arguments = arguments;
        ArgNames = argNames;
        HasPassThrough = hasPassThrough;
    }

}
