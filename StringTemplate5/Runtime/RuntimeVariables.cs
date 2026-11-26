using System;
using System.Collections.Generic;

namespace StringTemplate5.Runtime;

internal class RuntimeVariables : IRuntimeVariables {

    private readonly Dictionary<string,object?> _ctxVars = new ();

    public bool TryGetValue(string key, out object? value) =>
        _ctxVars.TryGetValue(key, out value);

    public IRuntimeVariables Add(string name, object? value) {
        ArgumentNullException.ThrowIfNull(name);
        return _ctxVars.TryAdd(name, value)
        ?   this
        :   throw new ArgumentException($"A value named '{name}' has been added already.", nameof(name));
    }

    public IRuntimeVariables Remove(string name) {
        _ctxVars.Remove(name);
        return this;
    }

}
