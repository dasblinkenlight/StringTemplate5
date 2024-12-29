using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace StringTemplate5.Runtime;

public class TemplateDictionary {

    private readonly Dictionary<string,object> _dictionary = new();

    private readonly HashSet<string> _mappedToSelf = new();

    private object? _defaultValue;

    private bool _defaultIsSet;

    public ICollection<string> Keys => _dictionary.Keys;

    public ICollection<object> Values => _dictionary.Values;

    public object? DefaultValue {
        get => _defaultValue;
        set {
            _defaultValue = value;
            _defaultIsSet = true;
        }
    }

    public IEnumerator<KeyValuePair<string,object>> GetEnumerator() => _dictionary.GetEnumerator();

    public void Add(string key, object value) => _dictionary.Add(key, value);

    public void AddMappingToKey(string key) => _mappedToSelf.Add(key);

    public bool ContainsKey(string key) => _dictionary.ContainsKey(key);

    public bool TryGetValue(string key, [MaybeNullWhen(false)] out object value) {
        if (_dictionary.TryGetValue(key, out value)) {
            return true;
        }
        if (_mappedToSelf.Contains(key)) {
            value = key;
            return true;
        }
        value = _defaultValue;
        return _defaultIsSet;
    }

}
