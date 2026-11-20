namespace StringTemplate5.Runtime;

internal static class SourcePath {

    public static string Join(string folder, string name) => folder.Length == 0 ? name : $"{folder}/{name}";

}
