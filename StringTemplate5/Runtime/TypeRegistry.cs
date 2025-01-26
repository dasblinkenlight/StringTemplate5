using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;

namespace StringTemplate5.Runtime;

internal class TypeRegistry<T> : IDictionary<Type,T?> {

    private readonly Dictionary<Type,T?> _backingStore = new ();
    private readonly Dictionary<Type,Type?> _cache = new ();

    public TypeRegistry() {
    }

    public TypeRegistry(IEnumerable<KeyValuePair<Type,T>> collection) {
        ArgumentNullException.ThrowIfNull(collection);
        foreach (var type in collection) {
            Add(type.Key, type.Value);
        }
    }

    ICollection<Type> IDictionary<Type,T?>.Keys => _backingStore.Keys;
    ICollection<T?> IDictionary<Type,T?>.Values => _backingStore.Values;
    int ICollection<KeyValuePair<Type,T?>>.Count => _backingStore.Count;
    bool ICollection<KeyValuePair<Type,T?>>.IsReadOnly => false;
    public IEnumerator<KeyValuePair<Type,T?>> GetEnumerator() => _backingStore.GetEnumerator();
    public bool ContainsKey(Type key) => _cache.ContainsKey(key) || TryGetValue(key, out _);
    public void Add(KeyValuePair<Type,T?> item) => Add(item.Key, item.Value);
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    public bool Contains(KeyValuePair<Type,T?> item) =>
        _backingStore.TryGetValue(item.Key, out var value) && EqualityComparer<T>.Default.Equals(value, item.Value);

    public T? this[Type key] {
        get => TryGetValue(key, out var value) ? value : throw new KeyNotFoundException();
        set {
            _backingStore[key] = value;
            HandleAlteration(key);
        }
    }

    public void Add(Type key, T? value) {
        _backingStore.Add(key, value);
        HandleAlteration(key);
    }

    public bool Remove(Type key) {
        if (!_backingStore.Remove(key)) {
            return false;
        }
        HandleAlteration(key);
        return true;
    }

    public bool TryGetValue(Type key, out T? value) {
        if (_backingStore.TryGetValue(key, out value)) {
            return true;
        }
        if (_cache.TryGetValue(key, out var redirect)) {
            return redirect != null && _backingStore.TryGetValue(redirect, out value);
        }
        var candidates = _backingStore.Keys.Where(i => i.IsAssignableFrom(key)).Cast<Type?>().ToList();
        switch (candidates.Count) {
            case 0:
                _cache[key] = null;
                value = default;
                return false;
            case 1:
                _cache[key] = candidates.First();
                return _backingStore.TryGetValue(candidates[0]!, out value);
            default: {
                for (var i = 0 ; i != candidates.Count - 1 ; i++) {
                    var candidateI = candidates[i];
                    if (candidateI == null) {
                        continue;
                    }
                    for (var j = i + 1; j < candidates.Count; j++) {
                        var candidateJ = candidates[j];
                        if (candidateJ == null) {
                            continue;
                        }
                        if (candidateI.IsAssignableFrom(candidateJ)) {
                            candidates[i] = null;
                            break;
                        }
                        if (candidateJ.IsAssignableFrom(candidates[i])) {
                            candidates[j] = null;
                        }
                    }
                }
                candidates.RemoveAll(i => i == null);
                if (candidates.Count == 1) {
                    var theCandidate = candidates[0]!;
                    _cache[key] = theCandidate;
                    return _backingStore.TryGetValue(theCandidate, out value);
                }
                var builder = new StringBuilder();
                builder.Append(
                    $"The type '{key.FullName}' does not match a single item in the registry. " +
                    $"The {candidates.Count} ambiguous matches are:");
                foreach (var candidate in candidates) {
                    builder.AppendLine();
                    builder.Append($"    {candidate?.FullName ?? "<null>"}");
                }
                throw new AmbiguousMatchException(builder.ToString());
            }
        }
    }

    public void Clear() {
        _backingStore.Clear();
        _cache.Clear();
    }

    public void CopyTo(KeyValuePair<Type,T?>[] array, int arrayIndex) {
        ((ICollection<KeyValuePair<Type,T?>>)_backingStore).CopyTo(array, arrayIndex);
    }

    public bool Remove(KeyValuePair<Type,T?> item) {
        if (!_backingStore.TryGetValue(item.Key, out var value)) {
            return false;
        }
        return EqualityComparer<T>.Default.Equals(value, item.Value) && _backingStore.Remove(item.Key);
    }

    private void HandleAlteration(Type type) {
        var altered = _cache.Where(i => type.IsAssignableFrom(i.Key)).Select(i => i.Key).ToArray();
        foreach (var t in altered) {
            _cache.Remove(t);
        }
    }

}
