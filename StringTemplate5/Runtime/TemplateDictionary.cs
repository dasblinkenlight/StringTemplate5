using System.Collections;
using System.Collections.Generic;

namespace StringTemplate5.Runtime;

internal class TemplateDictionary : IEnumerable<KeyValuePair<string,object?>> {

    public const string DictionaryKeys = "keys";

    public const string DictionaryValues = "values";

    public static TemplateDictionary Empty { get; } = new();

    private static readonly object _keyObj = new();

    private readonly Dictionary<string,object?> _dictionary = new();

    public object? DefaultValue { get; set; }

    public IEnumerator<KeyValuePair<string,object?>> GetEnumerator() =>
        _dictionary.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    public void Add(string key, object? value) => _dictionary.Add(key, value);

    public void AddMappingToKey(string key) => _dictionary[key] = _keyObj;

    public void SetDefaultMappingToKey() {
        DefaultValue = _keyObj;
    }

    public object? GetValueOrDefault(object? property, string propertyName) {
        object? value;
        if (property == null) {
            value = DefaultValue;
        } else if (property is string propStr && _dictionary.TryGetValue(propStr, out value)) {
            // value is set by TryGetValue
        } else if (_dictionary.TryGetValue(propertyName, out value)) {
            // value is set by TryGetValue
        } else if (property.Equals(DictionaryKeys)) {
            value = _dictionary.Keys;
        } else if (property.Equals(DictionaryValues)) {
            value = _dictionary.Values;
        } else {
            value = DefaultValue;
        }
        if (ReferenceEquals(value, _keyObj)) {
            value = property;
        }
        return value;
    }

}
