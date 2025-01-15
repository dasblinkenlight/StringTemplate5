using System;

namespace StringTemplate5.Runtime;

public class TemplateNoSuchPropertyException : Exception {

    public string PropertyName { get; }

    public TemplateNoSuchPropertyException(object? obj, string propertyName) {
        PropertyName = propertyName;
    }

    public TemplateNoSuchPropertyException(object? obj, string propertyName, Exception innerException)
    : base(null, innerException) {
        PropertyName = propertyName;
    }

}
