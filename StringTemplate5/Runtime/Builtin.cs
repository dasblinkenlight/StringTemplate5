using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace StringTemplate5.Runtime;

internal static class Builtin {

    internal static bool CheckTrue(object? a) => a switch {
        null => false,
        bool b => b,
        string => true,
        ICollection collection => collection.Count > 0,
        IEnumerable enumerable => enumerable.Cast<object>().Any(),
        _ => true
    };

    /** Return the first attribute if multiple valued or the attribute
     *  itself if single-valued.  Used in &lt;names:First()&gt;
     */
    internal static object? First(object? obj) {
        if (obj == null) {
            return null;
        }
        var res = obj;
        obj = GetEnumeratorOrSingleton(obj);
        if (obj is not IEnumerator it) {
            return res;
        }
        if (it.MoveNext()) {
            res = it.Current;
        }
        return res;
    }

    /** Return the last attribute if multiple valued or the attribute
     *  itself if single-valued. Unless it's a list or array, this is pretty
     *  slow as it iterates until the last element.
     */
    internal static object? Last(object? obj) {
        switch (obj) {
            case null:
                return null;
            case IList list:
                return list[^1];
        }
        var last = obj;
        obj = GetEnumeratorOrSingleton(obj);
        if (obj is not IEnumerator it) {
            return last;
        }
        while (it.MoveNext()) {
            last = it.Current;
        }
        return last;
    }

    /** Return everything but the first attribute if multiple valued
     *  or null if single-valued.
     */
    internal static object? Rest(object? obj) {
        if (obj == null) {
            return null;
        }
        obj = GetEnumeratorOrSingleton(obj);
        if (obj is not IEnumerator it) {
            return null;
        }
        if (!it.MoveNext()) {
            return null; // return null if empty
        }
        var res = new List<object?>();
        // first value is ignored above
        while (it.MoveNext()) {
            res.Add(it.Current);
        }
        return res; // rest of single-valued attribute is null
    }

    internal static object? Trunc(object? obj) {
        if (obj == null) {
            return null;
        }
        obj = GetEnumeratorOrSingleton(obj);
        if (obj is not IEnumerator it) {
            return null;
        }
        var a = new List<object?>();
        while (it.MoveNext()) {
            a.Add(it.Current);
        }
        // remove the last item
        a.RemoveAt(a.Count - 1);

        // Trunc(x)==null when x single-valued attribute
        return a;
    }

    /** Return a new list null values removed. */
    internal static object? Strip(object? obj) {
        if (obj == null) {
            return null;
        }
        obj = GetEnumeratorOrSingleton(obj);
        if (obj is not IEnumerator it) {
            return obj; // Strip(x)==x when x single-valued attribute
        }
        var res = new List<object?>();
        while (it.MoveNext()) {
            var current = it.Current;
            if (current != null) {
                res.Add(current);
            }
        }
        return res;
    }

    /** Return a list with the same elements as obj but in reverse order. null
     *  values are NOT stripped out. use Reverse(Strip(obj)) to do that.
     */
    internal static object? Reverse(object? obj) {
        if (obj == null) {
            return null;
        }
        obj = GetEnumeratorOrSingleton(obj);
        if (obj is IEnumerator it) {
            var res = new List<object?>();
            while (it.MoveNext()) {
                res.Add(it.Current);
            }
            res.Reverse();
            return res;
        }
        return obj;
    }

    /** Return the length of a mult-valued attribute or 1 if it is a
     *  single attribute. If attribute is null return 0.
     *  Includes special cases for several common collections for speed.
     */
    internal static object? Length(object? obj) {
        switch (obj) {
            case null:
                return 0;
            case string:
                return 1;
            case ICollection collection:
                return collection.Count;
            case IEnumerable enumerable:
                return enumerable.Cast<object>().Count();
            case IEnumerator iterator: {
                var i = 0;
                while (iterator.MoveNext()) {
                    i++;
                }
                return i;
            }
            default: {
                return 1;
            }
        }
    }

    internal static object? Trim(object? obj) => obj is string str ? str.Trim() : obj;

    internal static object? Strlen(object? obj) => obj is string str ? str.Length : obj;

    internal static void AddToList(IList<object?> list, object? arg) {
        var obj = GetEnumeratorFromEnumerable(arg);
        if (obj is IEnumerator it) {
            // copy elements into the list
            while (it.MoveNext()) {
                list.Add(it.Current);
            }
        } else {
            list.Add(obj);
        }
    }

    internal static IEnumerator GetEnumeratorOrSingleton(object obj) {
        if (GetEnumeratorFromEnumerable(obj) is IEnumerator iter) {
            return iter;
        }
        // the object is not enumerable, make a singleton
        return new [] { obj }.GetEnumerator();
    }

    internal static object? GetEnumeratorFromEnumerable(object? obj) => obj switch {
        null => null,
        string str => str,
        IDictionary dictionary => dictionary.Keys.GetEnumerator(),
        ICollection collection => collection.GetEnumerator(),
        IEnumerable enumerable => enumerable.GetEnumerator(),
        _ => obj
    };

}
