using System;

namespace StringTemplate5.Runtime;

public class AttributeNotFoundException : Exception {

    private readonly string _attributeName;


    public AttributeNotFoundException(string attributeName) {
        _attributeName = attributeName;
    }

    public override string Message => $"no attribute {_attributeName} is visible";

}
