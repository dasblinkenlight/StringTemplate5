using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reflection;

namespace StringTemplate5;

internal sealed class TypeRegistry<T> : IDictionary<Type,T> {

    private readonly Dictionary<Type,T> _backingStore = new ();
    // Lookups fill the cache, so a registry that nothing adds to can be looked up from several threads at once
    private readonly ConcurrentDictionary<Type,Type?> _cache = new ();

    public TypeRegistry(params KeyValuePair<Type,T>[] keyValuePairs) {
        foreach (var kvp in keyValuePairs) {
            Add(kvp.Key, kvp.Value);
        }
    }

    ICollection<Type> IDictionary<Type,T>.Keys => _backingStore.Keys;
    ICollection<T> IDictionary<Type,T>.Values => _backingStore.Values;
    int ICollection<KeyValuePair<Type,T>>.Count => _backingStore.Count;
    bool ICollection<KeyValuePair<Type,T>>.IsReadOnly => false;
    public IEnumerator<KeyValuePair<Type,T>> GetEnumerator() => _backingStore.GetEnumerator();
    public bool ContainsKey(Type key) => TryGetValue(key, out _);
    public void Add(KeyValuePair<Type,T> item) => Add(item.Key, item.Value);
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    public bool Contains(KeyValuePair<Type,T> item) =>
        _backingStore.TryGetValue(item.Key, out var value) && EqualityComparer<T>.Default.Equals(value, item.Value);

    public T this[Type key] {
        get => TryGetValue(key, out var value) ? value : throw new KeyNotFoundException();
        set {
            _backingStore[key] = value;
            HandleAlteration(key);
        }
    }

    public void Add(Type key, T value) {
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

    public bool TryGetValue(Type key, [MaybeNullWhen(returnValue: false)] out T value) {
        if (_backingStore.TryGetValue(key, out value!)) {
            return true;
        }
        if (!_cache.TryGetValue(key, out var match)) {
            match = FindBestMatch(key);
            _cache[key] = match;
        }
        if (match == null) {
            value = default;
            return false;
        }
        value = _backingStore[match];
        return true;
    }

    // The most specific registered type that the type can be assigned to, or null when there is none
    private Type? FindBestMatch(Type type) {
        var candidates = _backingStore.Keys.Where(t => t.IsAssignableFrom(type)).ToList();
        // a candidate that another candidate can be assigned to is less specific than that one
        var best = candidates.Where(c => !candidates.Any(other => other != c && c.IsAssignableFrom(other))).ToList();
        if (best.Count > 1) {
            throw new AmbiguousMatchException(
                $"The type '{type.FullName}' does not match a single item in the registry. " +
                $"The {best.Count} ambiguous matches are:" +
                string.Concat(best.Select(t => $"{Environment.NewLine}    {t.FullName}")));
        }
        return best.FirstOrDefault();
    }

    public void Clear() {
        _backingStore.Clear();
        _cache.Clear();
    }

    public void CopyTo(KeyValuePair<Type,T>[] array, int arrayIndex) {
        ((ICollection<KeyValuePair<Type,T>>)_backingStore).CopyTo(array, arrayIndex);
    }

    public bool Remove(KeyValuePair<Type,T> item) {
        if (!_backingStore.TryGetValue(item.Key, out var value)) {
            return false;
        }
        return EqualityComparer<T>.Default.Equals(value, item.Value) && _backingStore.Remove(item.Key);
    }

    private void HandleAlteration(Type type) {
        var altered = _cache.Where(i => type.IsAssignableFrom(i.Key)).Select(i => i.Key).ToArray();
        foreach (var t in altered) {
            _cache.TryRemove(t, out _);
        }
    }

}
