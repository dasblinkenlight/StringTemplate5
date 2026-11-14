namespace StringTemplate5.Runtime;

internal class FormalParameter : IFormalParameter {

    public string Name { get; }

    public int Index { get; }

    public bool IsImplicit { get; }

    public bool IsRequired => DefaultValueText == null;

    public object? DefaultValue { get; }

    public CompiledTemplate? TemplateDefault { get; private set; }

    /** If the source specifies default value x=y, store the text here */
    public string? DefaultValueText { get; private set; }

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

    internal void SetTemplateDefault(CompiledTemplate template, string? defaultValueText) {
        TemplateDefault = template;
        DefaultValueText = defaultValueText;
    }

    public override string ToString() => DefaultValueText != null ? $"{Name}={DefaultValueText}" : Name;

}
