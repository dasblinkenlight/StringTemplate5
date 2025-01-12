using System.Globalization;

namespace StringTemplate5;

public interface IAttributeRenderer {

    string Render(object obj, string? formatString, CultureInfo culture);

}
