namespace StringTemplate5;

public sealed class TemplateNoSuchPropertyException : Exception {

    public string PropertyName { get; }

    public TemplateNoSuchPropertyException(string propertyName) : base($"no such property: {propertyName}") {
        PropertyName = propertyName;
    }

}
