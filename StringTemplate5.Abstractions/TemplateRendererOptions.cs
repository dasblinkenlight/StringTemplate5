using System.Globalization;

namespace StringTemplate5;

// How a renderer lays out what it writes
public sealed class TemplateRendererOptions {

    // The culture that renderers of values are given; null for the culture of the thread that renders
    public CultureInfo? Culture { get; set; }

    // What ends each line that a template writes
    public string NewLine { get; set; } = Environment.NewLine;

    // The width at which the wrap option breaks lines; null for no limit
    public int? LineWidth { get; set; }

}
