namespace StringTemplate5;

public sealed class TemplateNoSuchPropertyException : Exception {

    public string PropertyName { get; }

    public TemplateNoSuchPropertyException(object? obj, string propertyName) {
        PropertyName = propertyName;
    }

}
