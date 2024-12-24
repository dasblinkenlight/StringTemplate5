namespace StringTemplate5.Compiler;

public class FormalArgument {

    public string Name { get; }

    public int Index { get; }

    /** If the source specifies default value x=y, store the text here */
    public string? DefaultValueText { get; }

    public FormalArgument(string name, int index, string? defaultValueText) {
        Name = name;
        Index = index;
        DefaultValueText = defaultValueText;
    }

    public override string ToString() => DefaultValueText != null ? $"{Name}={DefaultValueText}" : Name;

}
