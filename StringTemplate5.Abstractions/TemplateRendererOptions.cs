using System.Globalization;

namespace StringTemplate5;

public sealed class TemplateRendererOptions {
    public CultureInfo? Culture { get; set; }
    public string NewLine { get; set; } = Environment.NewLine;
    public int? LineWidth { get; set; }
}
