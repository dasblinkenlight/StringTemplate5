namespace StringTemplate5.Compiler;

internal class FormalArgument {

    public string Name { get; }

    public int Index { get; }

    public object? DefaultValue { get; }

    public CompiledTemplate? TemplateDefault { get; }

    /** If the source specifies default value x=y, store the text here */
    public string? DefaultValueText { get; }

    public FormalArgument(string name, int index) {
        Name = name;
        Index = index;
    }

    public FormalArgument(string name, int index, string defaultValueText, object? defaultValue)
    : this(name, index) {
        DefaultValueText = defaultValueText;
        DefaultValue = defaultValue;
    }

    public FormalArgument(string name, int index, string defaultValueText, CompiledTemplate template)
    : this(name, index) {
        DefaultValueText = defaultValueText;
        TemplateDefault = template;
    }

    public override string ToString() => DefaultValueText != null ? $"{Name}={DefaultValueText}" : Name;

}
