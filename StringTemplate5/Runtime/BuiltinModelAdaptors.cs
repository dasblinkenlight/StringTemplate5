using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;

namespace StringTemplate5.Runtime;

internal static class BuiltinModelAdaptors {

    private const string DictionaryDefault = "default";

    public const string DictionaryKeys = "keys";

    public const string DictionaryValues = "values";

    private static readonly Dictionary<(Type, string),Func<object,object>?> _memberAccessors = new();

    public static TypeRegistry<ModelAdaptorDelegate> DefaultAdaptors => new() {
        { typeof(object), ObjectModelAdaptorDelegate },
        { typeof(IDictionary), DictionaryModelAdaptorDelegate },
        { typeof(ITemplateDictionary), TemplateDictionaryModelAdaptorDelegate }
    };

    private static object ObjectModelAdaptorDelegate(object obj, object? property, string propertyName) {
        ArgumentNullException.ThrowIfNull(obj);
        var c = obj.GetType();
        if (property == null) {
            throw new TemplateNoSuchPropertyException($"{c.FullName}.{propertyName}");
        }
        var accessor = FindMember(c, propertyName);
        if (accessor == null) {
            throw new TemplateNoSuchPropertyException($"{c.FullName}.{propertyName}");
        }
        return accessor.Invoke(obj);
    }

    private static Func<object,object>? FindMember(Type type, string name) {
        ArgumentNullException.ThrowIfNull(type);
        ArgumentNullException.ThrowIfNull(name);
        lock (_memberAccessors) {
            if (_memberAccessors.TryGetValue((type, name), out var cached)) {
                return cached;
            }
            // must look up using reflection
            var canonicalName = char.ToUpperInvariant(name[0]) + name[1..];
            // a method name may come twice when the name is already capitalized, which finds the same method
            var method = (type.GetProperty(canonicalName) ?? type.GetProperty(name))?.GetGetMethod()
                ?? new[] { $"Get{canonicalName}", $"Get{name}", $"get_{canonicalName}", $"get_{name}", name }
                    .Select(n => type.GetMethod(n, Type.EmptyTypes))
                    .FirstOrDefault(m => m != null);
            Func<object,object>? accessor = null;
            if (method != null) {
                accessor = BuildAccessor(method);
            }
            if (accessor == null) {
                // try getting an indexer
                method = type.GetMethod("get_Item", [typeof(string)])
                    ?? type.GetProperties().FirstOrDefault(IsIndexer)?.GetGetMethod();
                if (method != null) {
                    accessor = BuildAccessor(method, name);
                }
                if (accessor == null) {
                    // try for a visible field, also by the .NET naming convention for fields
                    var field = type.GetField(name) ?? type.GetField("_" + name);
                    if (field != null) {
                        accessor = BuildAccessor(field);
                    }
                }
            }
            _memberAccessors[(type, name)] = accessor;
            return accessor;
        }
    }

    private static bool IsIndexer(PropertyInfo propertyInfo) {
        ArgumentNullException.ThrowIfNull(propertyInfo);
        var indexParameters = propertyInfo.GetIndexParameters();
        return indexParameters.Length > 0 && indexParameters[0].ParameterType == typeof(string);
    }

    private static Func<object,object>? BuildAccessor(MethodInfo method, string? argument = null) {
        var obj = Expression.Parameter(typeof(object), "obj");
        var instance = !method.IsStatic ? Expression.Convert(obj, method.DeclaringType!) : null;
        var args = new List<Expression>();
        if (argument != null) {
            args.Add(Expression.Constant(argument));
        }
        var parameters = method.GetParameters();
        for (var i = 1 ; i < parameters.Length ; i++) {
            if (!parameters[i].HasDefaultValue) {
                return null;
            }
            args.Add(Expression.Constant(parameters[i].DefaultValue!));
        }
        var expr = Expression.Lambda<Func<object,object>>(
            Expression.Convert(
                Expression.Call(instance, method, args),
                typeof(object)),
            obj);
        return expr.Compile();
    }

    private static Func<object,object> BuildAccessor(FieldInfo field) {
        var obj = Expression.Parameter(typeof(object), "obj");
        var instance = !field.IsStatic ? Expression.Convert(obj, field.DeclaringType!) : null;
        var expr = Expression.Lambda<Func<object,object>>(
            Expression.Convert(
                Expression.Field(instance, field),
                typeof(object)),
            obj);
        return expr.Compile();
    }

    private static object? DictionaryModelAdaptorDelegate(object obj, object? property, string propertyName) {
        var map = (IDictionary)obj;
        object? value;
        if (property == null) {
            value = map[DictionaryDefault];
        } else if (map.Contains(property)) {
            value = map[property];
        } else if (map.Contains(propertyName)) {
            value = map[propertyName]; // if we can't find the key, try ToString version
        } else if (property.Equals(DictionaryKeys)) {
            value = map.Keys;
        } else if (property.Equals(DictionaryValues)) {
            value = map.Values;
        } else {
            value = map[DictionaryDefault]; // not found, use default
        }
        return value;
    }

    private static object? TemplateDictionaryModelAdaptorDelegate(object obj, object? property, string propertyName) =>
        ((ITemplateDictionary)obj).GetValueOrDefault(property, propertyName);

}
