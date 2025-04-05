namespace StringTemplate5;

public interface ITemplateDictionary {
    object? GetValueOrDefault(object? property, string propertyName);
}
