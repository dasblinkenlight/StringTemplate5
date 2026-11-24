using System.Reflection;
using StringTemplate5;

namespace Test_StringTemplate5;

public class TestTypeRegistry {

    [Fact]
    public void TestConstructFromDictionary() {
        const int expectedForInt = 12;
        const int expectedForStr = 13;
        var testTypeRegistry = new TypeRegistry<int>(
            new (typeof(int), expectedForInt),
            new (typeof(string), expectedForStr));
        Assert.Equal(expectedForInt, testTypeRegistry[typeof(int)]);
        Assert.Equal(expectedForStr, testTypeRegistry[typeof(string)]);
        Assert.Throws<KeyNotFoundException>(() => testTypeRegistry[typeof(double)]);
    }

    [Fact]
    public void TestContainsKeyAfterLookupThatFoundNothing() {
        var registry = new TypeRegistry<string?>(new KeyValuePair<Type,string?>(typeof(int), null));
        // the failed lookup is cached, which does not make the type contained
        Assert.False(registry.TryGetValue(typeof(string), out _));
        Assert.False(registry.ContainsKey(typeof(string)));
        // a type registered with a null value is contained
        Assert.True(registry.ContainsKey(typeof(int)));
    }

    [Fact]
    public void TestDictionaryOperations() {
        IDictionary<Type,int?> dict= new TypeRegistry<int?>(
            new (typeof(int), 1),
            new (typeof(long), 2),
            new (typeof(string), 3));
        foreach (var kvp in dict) {
            Assert.InRange(kvp.Value!.Value, 1, 3);
        }
        Assert.Equal([typeof(int), typeof(long), typeof(string)], dict.Keys);
        Assert.Equal([1, 2, 3], dict.Values);
        Assert.Equal(3, dict.Count);
        Assert.False(dict.IsReadOnly);
        Assert.True(dict.ContainsKey(typeof(int)));
        Assert.False(dict.TryGetValue(typeof(double), out var notThere));
        Assert.False(notThere.HasValue);
        Assert.False(dict.ContainsKey(typeof(float)));
        Assert.True(dict.Contains(new KeyValuePair<Type,int?>(typeof(long), 2)));
        Assert.False(dict.Contains(new KeyValuePair<Type,int?>(typeof(long), 3)));
        Assert.False(dict.Contains(new KeyValuePair<Type,int?>(typeof(float), 4)));
        var asArray = dict.ToArray();
        Assert.NotNull(asArray);
        Assert.Equal(3, asArray.Length);
        Assert.False(dict.Remove(typeof(double)));
        Assert.True(dict.Remove(typeof(int)));
        Assert.False(dict.Remove(new KeyValuePair<Type,int?>(typeof(float), 4)));
        Assert.True(dict.Remove(new KeyValuePair<Type,int?>(typeof(long), 2)));
        Assert.Throws<KeyNotFoundException>(() => dict[typeof(long)]);
        dict.Clear();
        Assert.Throws<KeyNotFoundException>(() => dict[typeof(string)]);
        var toAdd = new KeyValuePair<Type,int?>(typeof(int), 7);
        dict.Add(toAdd);
        Assert.True(dict.Contains(toAdd));
        System.Collections.IEnumerable untyped = dict;
        Assert.NotNull(untyped);
        foreach (var kvp in untyped) {
            Assert.IsType<KeyValuePair<Type,int?>>(kvp);
        }
    }

    [Fact]
    public void TestAmbiguousMapping() {
        var testTypeRegistry = new TypeRegistry<int>(
            new (typeof(IKeyA), 1),
            new (typeof(IKeyC), 2),
            new (typeof(IKeyB), 3));
        Assert.Equal(1, testTypeRegistry[typeof(IKeyA)]);
        Assert.Equal(2, testTypeRegistry[typeof(IKeyC)]);
        Assert.Equal(3, testTypeRegistry[typeof(IKeyB)]);
        Assert.Throws<AmbiguousMatchException>(() => testTypeRegistry[typeof(KeyType)]);
    }

    [Fact]
    public void TestLookUpAssignable() {
        const int expectedForStr = 12;
        var testTypeRegistry = new TypeRegistry<int>(new KeyValuePair<Type,int>(typeof(object), expectedForStr));
        Assert.Equal(expectedForStr, testTypeRegistry[typeof(string)]);
    }

    [Fact]
    public void TestCachingFailure() {
        var testTypeRegistry = new TypeRegistry<int>(new KeyValuePair<Type,int>(typeof(KeyType), 1));
        Assert.Throws<KeyNotFoundException>(() => testTypeRegistry[typeof(IKeyA)]);
        Assert.Throws<KeyNotFoundException>(() => testTypeRegistry[typeof(IKeyA)]);
    }

    [Fact]
    public void TestRemoveMissing() {
        var testTypeRegistry = new TypeRegistry<int>(new KeyValuePair<Type,int>(typeof(KeyType), 1));
        Assert.False(testTypeRegistry.Remove(new KeyValuePair<Type,int>(typeof(KeyType), 2)));
        Assert.False(testTypeRegistry.Remove(new KeyValuePair<Type,int>(typeof(IKeyA), 1)));
    }

    [Fact]
    public void TestCleanup() {
        var testTypeRegistry = new TypeRegistry<int>(new KeyValuePair<Type,int>(typeof(IKeyB), 1));
        Assert.Equal(1, testTypeRegistry[typeof(IKeyC)]);
        testTypeRegistry.Remove(typeof(IKeyB));
        Assert.Throws<KeyNotFoundException>(() => testTypeRegistry[typeof(IKeyC)]);
    }

    [Fact]
    public void TestCaching() {
        var testTypeRegistry = new TypeRegistry<int>(new KeyValuePair<Type,int>(typeof(IKeyB), 1));
        Assert.Equal(1, testTypeRegistry[typeof(IKeyC)]);
        Assert.True(testTypeRegistry.ContainsKey(typeof(IKeyC)));
    }

    [Fact]
    public void TestMultipleCandidates() {
        var testTypeRegistry = new TypeRegistry<int>(
            new (typeof(IKeyA),  1),
            new (typeof(IKeyB),  2),
            new (typeof(IKeyA0), 3),
            new (typeof(IKeyB0), 4),
            new (typeof(IKeyC),  5));
        Assert.Throws<AmbiguousMatchException>(() => testTypeRegistry[typeof(KeyType)]);
    }

    private interface IKeyA0;
    private interface IKeyB0;
    private interface IKeyA : IKeyA0;
    private interface IKeyB : IKeyB0;
    private interface IKeyC : IKeyB;
    private record KeyType : IKeyA, IKeyC;

}
