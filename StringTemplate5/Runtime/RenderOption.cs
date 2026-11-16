using System;

namespace StringTemplate5.Runtime;

internal enum RenderOption {
    Anchor,
    Format,
    Null,
    Output,
    Separator,
    Wrap
}

internal static class RenderOptionExtensions {

    public static string? GetRenderOptionDefault(this RenderOption opt) => opt switch {
        RenderOption.Anchor => "true",
        RenderOption.Wrap => Environment.NewLine,
        _ => null
    };

}
