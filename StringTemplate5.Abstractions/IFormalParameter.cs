namespace StringTemplate5;

public interface IFormalParameter {
    string Name { get; }
    int Index { get; }
    bool IsImplicit { get; }
}
