using System.Globalization;

namespace StringTemplate5;

public sealed class TemplateRendererOptions {

    public const int MaxTemplateDepthLimit = 8192;

    public const int DefaultMaxTemplateDepth = 150;

    public CultureInfo? Culture { get; set; }
    public string NewLine { get; set; } = Environment.NewLine;
    public int? LineWidth { get; set; }

    public int MaxTemplateDepth {
        get;
        set => field = value is >= 1 and <= MaxTemplateDepthLimit
            ? value
            : throw new ArgumentOutOfRangeException(nameof(value), value,
                $"The template depth must be between 1 and {MaxTemplateDepthLimit}.");
    } = DefaultMaxTemplateDepth;

}
