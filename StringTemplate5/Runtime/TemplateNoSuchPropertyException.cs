using System;

namespace StringTemplate5.Runtime;

internal class TemplateNoSuchPropertyException : Exception {

    public string PropertyName { get; }

    public TemplateNoSuchPropertyException(object? obj, string propertyName) {
        PropertyName = propertyName;
    }

}
