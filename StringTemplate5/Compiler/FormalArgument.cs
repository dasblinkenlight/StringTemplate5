namespace StringTemplate5.Compiler;

public class FormalArgument {

    public FormalArgument(string name, int index, string? defaultValueText) {
        Name = name;
        Index = index;
        DefaultValueText = defaultValueText;
    }

    public string Name { get; }

    public int Index { get; }

    /** If the source specifies default value x=y, store the text here */
    public string? DefaultValueText { get; }

    public override bool Equals(object? o) =>
        (o is FormalArgument other) && Name == other.Name && Index == other.Index;

    public override int GetHashCode() => Name.GetHashCode() ^ Index.GetHashCode();

    public override string ToString() => DefaultValueText != null ? $"{Name}={DefaultValueText}" : Name;

}
