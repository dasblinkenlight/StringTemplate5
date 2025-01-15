namespace StringTemplate5.Compiler;

internal class FormalParameter : IFormalParameter {

    public string Name { get; }

    public int Index { get; }

    public bool IsImplicit { get; }

    public object? DefaultValue { get; }

    public CompiledTemplate? TemplateDefault { get; }

    /** If the source specifies default value x=y, store the text here */
    public string? DefaultValueText { get; }

    public FormalParameter(string name, int index, bool isImplicit = false) {
        Name = name;
        Index = index;
        IsImplicit = isImplicit;
    }

    public FormalParameter(string name, int index, string defaultValueText, object? defaultValue)
    : this(name, index) {
        DefaultValueText = defaultValueText;
        DefaultValue = defaultValue;
    }

    public FormalParameter(string name, int index, string defaultValueText, CompiledTemplate template)
    : this(name, index) {
        DefaultValueText = defaultValueText;
        TemplateDefault = template;
    }

    public override string ToString() => DefaultValueText != null ? $"{Name}={DefaultValueText}" : Name;

}
