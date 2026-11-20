using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reflection;
using System.Text;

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
    public bool ContainsKey(Type key) => _cache.ContainsKey(key) || TryGetValue(key, out _);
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
        if (_cache.TryGetValue(key, out var redirect)) {
            if (redirect != null && _backingStore.TryGetValue(redirect, out value!)) {
                return true;
            }
            value = default;
            return false;
        }
        var candidates = _backingStore.Where(i => i.Key.IsAssignableFrom(key)).Cast<KeyValuePair<Type,T>?>().ToList();
        switch (candidates.Count) {
            case 0:
                _cache[key] = null;
                value = default;
                return false;
            case 1:
                var first = candidates.First()!.Value;
                _cache[key] = first.Key;
                value = first.Value;
                return true;
            default: {
                for (var i = 0 ; i != candidates.Count - 1 ; i++) {
                    if (!candidates[i].HasValue) {
                        continue;
                    }
                    var candidateI = candidates[i]!.Value;
                    for (var j = i + 1; j < candidates.Count; j++) {
                        if (!candidates[j].HasValue) {
                            continue;
                        }
                        var candidateJ = candidates[j]!.Value;
                        if (candidateI.Key.IsAssignableFrom(candidateJ.Key)) {
                            candidates[i] = null;
                            break;
                        }
                        if (candidateJ.Key.IsAssignableFrom(candidateI.Key)) {
                            candidates[j] = null;
                        }
                    }
                }
                candidates.RemoveAll(i => !i.HasValue);
                if (candidates.Count == 1) {
                    var theCandidate = candidates[0]!.Value;
                    _cache[key] = theCandidate.Key;
                    value = theCandidate.Value;
                    return true;
                }
                var builder = new StringBuilder();
                builder.Append(
                    $"The type '{key.FullName}' does not match a single item in the registry. " +
                    $"The {candidates.Count} ambiguous matches are:");
                foreach (var candidate in candidates) {
                    builder.AppendLine();
                    builder.Append($"    {candidate!.Value.Key.FullName}");
                }
                throw new AmbiguousMatchException(builder.ToString());
            }
        }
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
