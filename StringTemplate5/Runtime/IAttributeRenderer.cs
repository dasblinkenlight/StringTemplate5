using System.Globalization;

namespace StringTemplate5.Runtime;

public interface IAttributeRenderer {

    string Render(object obj, string? formatString, CultureInfo culture);

}
