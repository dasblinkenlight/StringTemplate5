using System.Globalization;

namespace StringTemplate5;

public delegate string AttributeRendererDelegate(object obj, string? formatString, CultureInfo culture);
