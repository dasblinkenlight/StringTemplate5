using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using StringTemplate5.Compiler;

namespace StringTemplate5.Runtime;

public sealed class TemplateRuntimeContext : ITemplateRuntimeContext {

    public ITemplateWritingController Controller { get; private set; }

    private readonly ITemplateErrorListener _errorListener;

    private TypeRegistry<IAttributeRenderer>? _renderers;

    internal Dictionary<string,CompiledTemplate> TemplateLookup { get; set; } = new ();

    private ContextFrame? _topFrame;

    private readonly CultureInfo _culture;

    public string NewLine { get; }

    private readonly Dictionary<string,object?> _ctxVars = new ();

    internal ITemplateErrorListener ErrorListener => _errorListener;

    private static readonly TypeRegistry<ModelAdaptorDelegate> _adaptors = new() {
        {typeof(object), ObjectModelAdaptorDelegate },
        {typeof(IDictionary), MapModelAdaptorDelegate },
        {typeof(TemplateDictionary), TemplateDictionaryModelAdaptorDelegate },
        {typeof(Aggregate), AggregateModelAdaptorDelegate },
    };

    private static readonly Dictionary<Type,Dictionary<string,Func<object,object>?>> _memberAccessors = new();

    private static readonly ITemplateWritingController NoIndentController = new NoIndentWritingController();

    /** When we use key as a value in a dictionary, this is how we signify it. */
    private const string DictionaryKey = "key";
    private const string DefaultKey = "default";
    private const string DictionaryKeys = "keys";
    private const string DictionaryValues = "values";

    public TemplateRuntimeContext(
        ITemplateWritingController controller,
        ITemplateErrorListener errorListener,
        CultureInfo? culture = null,
        string? newLine = null
    ) {
        Controller = controller;
        _errorListener = errorListener;
        _culture = culture ?? CultureInfo.CurrentCulture;
        NewLine = newLine ?? Environment.NewLine;
    }

    internal int WriteObjectCtx(TextWriter writer, object? obj, string?[]? options = null) =>
        WriteObject(writer, Controller, obj, options);

    public TemplateRuntimeContext Add(string name, object? value) {
        ArgumentNullException.ThrowIfNull(name);
        if (!_ctxVars.TryGetValue(name, out var current)) {
            _ctxVars[name] = value;
            return this;
        }
        // If we get here, the attribute will be multivalued
        // convert current attribute to list if it has not been converted yet
        // copy a list inserted by user to Add new value (copy-on-Write semantics)
        var multi = ConvertToAttributeList(current);
        _ctxVars[name] = multi; // replace with list
        // now, Add incoming value to multivalued attribute
        if (value is IList list) {
            // flatten incoming list into existing list
            multi.AddRange(list.Cast<object>());
        } else {
            multi.Add(value);
        }
        return this;
    }

    /** Split "aggregateName.{propName1,propName2}" into list [propName1,propName2]
     *  and the aggregateName. Spaces are allowed around ','.
     */
    public void AddMany(string aggregateSpec, params object[] values) {
        ArgumentNullException.ThrowIfNull(aggregateSpec);
        ArgumentNullException.ThrowIfNull(values);
        if (values.Length == 0) {
            throw new ArgumentException($"missing values for aggregate attribute format: {aggregateSpec}",
                nameof(aggregateSpec));
        }
        var dot = aggregateSpec.IndexOf(".{", StringComparison.Ordinal);
        var finalCurly = aggregateSpec.IndexOf('}');
        if (dot < 0 || finalCurly < 0) {
            throw new ArgumentException($"invalid aggregate attribute format: {aggregateSpec}", nameof(aggregateSpec));
        }
        var aggregateName = aggregateSpec[..dot];
        var propString = aggregateSpec.Substring(dot + 2, aggregateSpec.Length - dot - 3);
        propString = propString.Trim();
        var propNames = propString.Split(',').Select(a => a.Trim()).ToArray();
        if (propNames == null || propNames.Length == 0) {
            throw new ArgumentException($"invalid aggregate attribute format: {aggregateSpec}", nameof(aggregateSpec));
        }
        if (values.Length != propNames.Length) {
            throw new ArgumentException(
                $"number of properties and values mismatch for aggregate attribute format: {aggregateSpec}",
                nameof(aggregateSpec));
        }
        var i = 0;
        var aggregate = new Aggregate();
        foreach (var prop in propNames) {
            var value = values[i++];
            aggregate[prop] = value;
        }
        Add(aggregateName, aggregate); // now add as usual
    }

    private static AttributeList ConvertToAttributeList(object? value) {
        AttributeList multi;
        switch (value) {
            case AttributeList list:
                // already a list made by Template
                multi = list;
                break;
            case IList listAttr:
                // existing attribute is non-Template List
                // must copy to a Template-managed list before adding new attribute
                // (can't alter incoming attributes)
                multi = new AttributeList(listAttr.Count);
                multi.AddRange(listAttr.Cast<object>());
                break;
            default:
                // value is a non-list, and we want to Add an attribute
                // must convert value existing to list
                multi = [
                    value // Add previous single-valued attribute
                ]; // make list to hold multiple values
                break;
        }
        return multi;
    }

    /** Generic method to emit text for an object. It differentiates
     *  between templates, iterable objects, and plain old Java objects (POJOs)
     */
    private int WriteObject(
        TextWriter writer,
        ITemplateWritingController controller,
        object? obj,
        string?[]? options
    ) {
        var n = 0;
        if (obj == null) {
            if (options?[(int)RenderOption.Null] != null) {
                obj = options[(int)RenderOption.Null] ?? string.Empty;
            } else {
                return 0;
            }
        }
        if (obj is CompiledTemplate template) {
            var wrap = options?[(int)RenderOption.Wrap];
            if (wrap != null) {
                // if we have a wrap string, then inform writer it
                // might need to wrap
                try {
                    Controller.WriteWrap(writer, wrap);
                } catch (IOException ioe) {
                    _errorListener.IOError(TemplateErrorType.WriteIoError, ioe);
                }
            }
            return ExecuteTemplate(template, writer, BuildFrameForTemplate(template, TemplateArguments.Empty), 0);
        }
        Debug.Assert(obj != null);
        obj = GetEnumeratorFromEnumerable(obj); // normalize
        try {
            n = obj is IEnumerator ?
                WriteIterator(writer, controller, obj, options) :
                WritePlainObject(writer, controller, obj!, options);
        } catch (IOException ioe) {
            _errorListener.IOError(TemplateErrorType.WriteIoError, ioe, obj!);
        }
        return n;
    }

    private int WriteIterator(
        TextWriter writer,
        ITemplateWritingController controller,
        object? obj,
        string?[]? options
    ) {
        if (obj == null) {
            return 0;
        }
        var n = 0;
        var it = (IEnumerator)obj;
        string? separator = null;
        if (options != null) {
            separator = options[(int)RenderOption.Separator];
        }
        var seenAValue = false;
        while (it.MoveNext()) {
            var iterValue = it.Current;
            // Write separator after the first value
            var needSeparator = seenAValue &&
                (iterValue != null // either we have a value
            ||  options?[(int)RenderOption.Null] != null); // or no value but null option
            if (needSeparator && separator != null) {
                n += controller.WriteSeparator(writer, separator);
            }
            var nw = WriteObject(writer, controller, iterValue, options);
            if (nw > 0) {
                seenAValue = true;
            }
            n += nw;
        }
        return n;
    }

    private int WritePlainObject(
        TextWriter writer,
        ITemplateWritingController controller,
        object obj,
        string?[]? options
    ) {
        string? formatString = null;
        if (options != null) {
            formatString = options[(int)RenderOption.Format];
        }
        var r = GetAttributeRenderer(obj.GetType());
        string? val;
        if (r != null) {
            val = r.Render(obj, formatString, _culture);
        } else {
            if (obj is bool b) {
                val = b ? "true" : "false";
            } else {
                val = obj.ToString();
            }
        }
        return options?[(int)RenderOption.Wrap] != null ?
            controller.Write(writer, val ?? "", options[(int)RenderOption.Wrap]) :
            controller.Write(writer, val ?? "");
    }

    private static object? GetEnumeratorFromEnumerable(object? obj) => obj switch {
        null => null,
        string str => str,
        IDictionary dictionary => dictionary.Keys.GetEnumerator(),
        ICollection collection => collection.GetEnumerator(),
        IEnumerable enumerable => enumerable.GetEnumerator(),
        _ => obj
    };

    private static IEnumerator GetEnumeratorOrSingleton(object obj) {
        if (GetEnumeratorFromEnumerable(obj) is IEnumerator iter) {
            return iter;
        }
        // the object is not enumerable, make a singleton
        return new [] { obj }.GetEnumerator();
    }

    public void RegisterRenderer(Type attributeType, IAttributeRenderer renderer) {
        _renderers ??= new TypeRegistry<IAttributeRenderer>();
        _renderers[attributeType] = renderer;
    }

    private IAttributeRenderer? GetAttributeRenderer(Type attributeType) {
        if (_renderers == null) {
            return null;
        }
        _renderers.TryGetValue(attributeType, out var renderer);
        return renderer;
    }

    private object? GetContextVariable(string name) => _ctxVars.GetValueOrDefault(name);

    internal object? GetFrameAttribute(int index) =>
        (_topFrame ?? throw new InvalidOperationException("Context not initialized."))[index];

    internal IList<string?> ApplyTemplate(object[] inputs, CompiledTemplate?[]? templates, TemplateArguments[] extraArgs) {
        if (templates == null || templates.Length == 0) {
            return Array.Empty<string>();
        }
        Debug.Assert(extraArgs.Length == templates.Length);
        var enumerators = inputs.Select(GetEnumeratorOrSingleton).ToArray();
        // all templates in a rotation group must match the number of explicit parameters with extra args
        foreach (var (template, args) in templates.Where(t => t != null).Zip(extraArgs, (t, a) => (t, a))) {
            var numArgs = args.Arguments.Length + enumerators.Length;
            if (numArgs != template!.Parameters.Count) {
                _errorListener.RuntimeError(TemplateErrorType.FormalParametersMismatch,
                    null, enumerators.Length, template.Parameters.Count);
                return [];
            }
        }
        var numParams = templates.Where(t => t != null).Select(t => t!.Parameters.Count).Distinct().ToArray();
        if (numParams.Length != 1) {
            _errorListener.RuntimeError(TemplateErrorType.InconsistentFormalParameters,
                null, string.Join(", ", numParams));
            return [];
        }
        // iterate until none of the iterators can produce a value
        var iterationCount = 0;
        var res = new List<string?>();
        var arguments = new object?[enumerators.Length];
        while (true) {
            var allEmpty = true;
            var allNull = true;
            for (var argIndex = 0; argIndex < enumerators.Length; argIndex++) {
                var it = enumerators[argIndex];
                if (it.MoveNext()) {
                    arguments[argIndex] = it.Current;
                    allEmpty = false;
                    allNull &= arguments[argIndex] == null;
                } else {
                    arguments[argIndex] = null;
                }
            }
            if (allEmpty) {
                break;
            }
            if (allNull) {
                res.Add(null);
                continue;
            }
            var template = templates[iterationCount % templates.Length];
            if (template == null) {
                res.Add(null);
                continue;
            }
            var amendedArgs = extraArgs[iterationCount % templates.Length].Amend(arguments);
            using var writer = new StringWriter();
            var argsObj = BuildFrameForTemplate(template,amendedArgs);
            ExecuteTemplate(template, writer, argsObj, iterationCount++);
            res.Add(writer.ToString());
        }
        return res;
    }

    internal object? GetAttribute(string name, bool skipDictionaries = false) {
        if (_topFrame?.TryGetValue(name, skipDictionaries, out var res) == true) {
            return res;
        }
        if (_ctxVars.TryGetValue(name, out res)) {
            return res;
        }
        _errorListener.RuntimeError(TemplateErrorType.NoSuchAttribute, null, name);
        return null;
    }

    private bool TryGetFrameAttribute(string name, out object? res) {
        if (_topFrame?.TryGetValue(name, skipDictionaries: true, out res) == true) {
            return true;
        }
        res = null;
        return false;
    }

    internal object? GetObjectProperty(object? obj, object? property) {
        if (obj == null) {
            _errorListener.RuntimeError(TemplateErrorType.NoSuchProperty, null, $"null.{property}");
            return null;
        }
        if (!_adaptors.TryGetValue(obj.GetType(), out var adaptorDelegate) || adaptorDelegate == null) {
            return null;
        }
        var propName = ToString(property) ?? "null";
        try {
            return adaptorDelegate(obj, property, propName);
        } catch (TemplateNoSuchPropertyException e) {
            _errorListener.RuntimeError(TemplateErrorType.NoSuchProperty,
                e, $"{obj.GetType().Name}.{propName}");
        }
        return null;
    }

    internal CompiledTemplate? GetTemplate(object name) => TemplateLookup.GetValueOrDefault(name.ToString()!);

    internal string RunTemplateByName(
        string name,
        TemplateArguments args,
        bool preserveIndentation,
        int iterationNumber) =>
        TemplateLookup.TryGetValue(name, out var template) ?
            RunTemplate(template, args, preserveIndentation, iterationNumber) :
            string.Empty;

    internal string RunImportedTemplateByName(
        string name,
        TemplateArguments args,
        bool noIndentation,
        int iterationNumber) {
        if (_topFrame!.TryGetImportedTemplate(name, out var template)) {
            return RunTemplate(template, args, noIndentation, iterationNumber);
        }
        return string.Empty;
    }

    internal string RunTemplate(
        CompiledTemplate template,
        TemplateArguments args,
        bool preserveIndentation = false,
        int iterationNumber = 0
    ) {
        Debug.Assert(args.ArgNames == null || args.ArgNames.Length == args.Arguments.Length);
        using var writer = new StringWriter();
        var locals = BuildFrameForTemplate(template, args);
        var oldController = Controller;
        try {
            if (!preserveIndentation) {
                Controller = NoIndentController;
            }
            ExecuteTemplate(template, writer, locals, iterationNumber);
        } finally {
            Controller = oldController;
        }
        return writer.ToString();
    }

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

    internal static bool CheckTrue(object? a) => a switch {
        null => false,
        bool b => b,
        string => true,
        ICollection collection => collection.Count > 0,
        IEnumerable enumerable => enumerable.Cast<object>().Any(),
        _ => true
    };

    internal string? ToString(object? value) {
        switch (value) {
            case null:
                return null;
            case string s:
                return s;
        }
        var sw = new StringWriter();
        WriteObject(sw, NoIndentController, value, options: null);
        return sw.ToString();
    }

    private static object? MapModelAdaptorDelegate(object obj, object? property, string propertyName) {
        var map = (IDictionary)obj;
        object? value;
        if (property == null) {
            value = map[DefaultKey];
        } else if (map.Contains(property)) {
            value = map[property];
        } else if (map.Contains(propertyName)) {
            value = map[propertyName]; // if we can't find the key, try ToString version
        } else if (property.Equals(DictionaryKeys)) {
            value = map.Keys;
        } else if (property.Equals(DictionaryValues)) {
            value = map.Values;
        } else {
            value = map[DefaultKey]; // not found, use default
        }
        if (ReferenceEquals(value, DictionaryKey)) {
            value = property;
        }
        return value;
    }

    private static object? TemplateDictionaryModelAdaptorDelegate(object obj, object? property, string propertyName) =>
        obj is not TemplateDictionary dict ? null : dict.GetValueOrDefault(property, propertyName);

    private static object? AggregateModelAdaptorDelegate(object obj, object? property, string propertyName) =>
        MapModelAdaptorDelegate(((Aggregate)obj).Properties, property, propertyName);

    private static object ObjectModelAdaptorDelegate(object obj, object? property, string propertyName) {
        ArgumentNullException.ThrowIfNull(obj);
        var c = obj.GetType();
        if (property == null) {
            throw new TemplateNoSuchPropertyException(obj, $"{c.FullName}.{propertyName}");
        }
        var accessor = FindMember(c, propertyName);
        if (accessor == null) {
            throw new TemplateNoSuchPropertyException(obj, $"{c.FullName}.{propertyName}");
        }
        return accessor.Invoke(obj);
    }

    private static Func<object,object>? FindMember(Type type, string name) {
        ArgumentNullException.ThrowIfNull(type);
        ArgumentNullException.ThrowIfNull(name);
        lock (_memberAccessors) {
            Func<object,object>? accessor = null;
            if (_memberAccessors.TryGetValue(type, out var members)) {
                if (members.TryGetValue(name, out accessor)) {
                    return accessor;
                }
            } else {
                members = new Dictionary<string,Func<object,object>?>();
                _memberAccessors[type] = members;
            }
            // must look up using reflection
            var methodSuffix = char.ToUpperInvariant(name[0]) + name[1..];
            var checkOriginalName = !string.Equals(methodSuffix, name);
            MethodInfo? method = null;
            if (method == null) {
                var p = type.GetProperty(methodSuffix);
                if (p == null && checkOriginalName) {
                    p = type.GetProperty(name);
                }
                if (p != null) {
                    method = p.GetGetMethod();
                }
            }
            if (method == null) {
                method = type.GetMethod("Get" + methodSuffix, Type.EmptyTypes);
                if (method == null && checkOriginalName) {
                    method = type.GetMethod("Get" + name, Type.EmptyTypes);
                }
            }
            if (method == null) {
                method = type.GetMethod("get_" + methodSuffix, Type.EmptyTypes);
                if (method == null && checkOriginalName) {
                    method = type.GetMethod("get_" + name, Type.EmptyTypes);
                }
            }
            if (method == null) {
                method = type.GetMethod(name, Type.EmptyTypes);
            }
            if (method != null) {
                accessor = BuildAccessor(method);
            } else {
                // try getting an indexer
                method = type.GetMethod("get_Item", [typeof(string)]);
                if (method == null) {
                    var property = type.GetProperties().FirstOrDefault(IsIndexer);
                    if (property != null) {
                        method = property.GetGetMethod();
                    }
                }
                if (method != null) {
                    accessor = BuildAccessor(method, name);
                } else {
                    // try for a visible field
                    var field = type.GetField(name);
                    // also check .NET naming convention for fields
                    if (field == null) {
                        field = type.GetField("_" + name);
                    }
                    if (field != null) {
                        accessor = BuildAccessor(field);
                    }
                }
            }
            members[name] = accessor;
            return accessor;
        }
    }

    private static bool IsIndexer(PropertyInfo propertyInfo) {
        if (propertyInfo == null) {
            throw new ArgumentNullException(nameof(propertyInfo));
        }
        var indexParameters = propertyInfo.GetIndexParameters();
        return indexParameters.Length > 0 && indexParameters[0].ParameterType == typeof(string);
    }

    private static Func<object,object> BuildAccessor(MethodInfo method) {
        var obj = Expression.Parameter(typeof(object), "obj");
        var instance = !method.IsStatic ? Expression.Convert(obj, method.DeclaringType!) : null;
        var expr = Expression.Lambda<Func<object,object>>(
            Expression.Convert(
                Expression.Call(instance, method),
                typeof(object)),
            obj);
        return expr.Compile();
    }

    private object?[] BuildFrameForTemplate(ITemplate template, TemplateArguments args) {
        if (args.Arguments.Length > template.Parameters.Count) {
            _errorListener.RuntimeError(TemplateErrorType.ArgumentCountMismatch, null,
                args.Arguments.Length, template.Name, template.Parameters.Count);
            return new object?[template.Parameters.Count];
        }
        // validate names and decide if we need to re-order arguments
        var needReordering = false;
        var argNameIndex = new int[args.ArgNames?.Length ?? 0];
        var includedInNames = new bool[template.Parameters.Count];
        if (args.ArgNames != null) {
            for (var i = 0; i < args.ArgNames.Length; ++i) {
                if (template.TryGetFrameVariableIndex(args.ArgNames[i], out var idx)) {
                    if (idx != i) {
                        needReordering = true;
                    }
                    argNameIndex[i] = idx;
                    includedInNames[idx] = true;
                } else {
                    _errorListener.RuntimeError(
                        TemplateErrorType.ArgumentNameUnknown, null, args.ArgNames[i]);
                    return new object?[template.Parameters.Count];
                }
            }
        }
        // prepare locals
        var locals = new object?[template.Parameters.Count];
        // copy arguments into parameter positions
        if (!needReordering) {
            args.Arguments.CopyTo(locals, 0);
        } else {
            Debug.Assert(args.ArgNames != null);
            for (var i = 0; i < args.ArgNames.Length; ++i) {
                // We know the lookup is going to succeed
                locals[argNameIndex[i]] = args.Arguments[i];
            }
        }
        // assign pass-through values ahead of the defaults
        if (args.HasPassThrough) {
            Debug.Assert(args.ArgNames != null);
            foreach (var param in template.Parameters.Where(p => !includedInNames[p.Index])) {
                if (TryGetFrameAttribute(param.Name, out var value)) {
                    locals[param.Index] = value;
                }
            }
        }
        // provide values for the omitted parameters
        foreach (var param in template.Parameters.OfType<FormalParameter>()) {
            var index = param.Index;
            // When we have named arguments, we skip locals with non-null values;
            // For positional arguments, skip positions up to arguments.Length.
            if (locals[index] != null || (args.ArgNames == null && index < args.Arguments.Length)) {
                continue;
            }
            locals[index] = GetContextVariable(param.Name) ?? param.DefaultValue;
            if (locals[index] == null && param.TemplateDefault != null) {
                locals[index] = RunTemplate(param.TemplateDefault, TemplateArguments.Empty);
            }
        }
        return locals;
    }

    /// <summary>
    /// Builds an accessor for an indexer property that returns a takes a string argument.
    /// </summary>
    private static Func<object,object> BuildAccessor(MethodInfo method, string argument) {
        var obj = Expression.Parameter(typeof(object), "obj");
        var instance = !method.IsStatic ? Expression.Convert(obj, method.DeclaringType!) : null;
        var expr = Expression.Lambda<Func<object,object>>(
            Expression.Convert(
                Expression.Call(instance, method, Expression.Constant(argument)),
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

    private int ExecuteTemplate(
        CompiledTemplate template,
        TextWriter writer,
        object?[] locals,
        int iterationCount
    ) {
        _topFrame = new ContextFrame(template, locals, _topFrame);
        try {
            return template.Execute(writer, this, iterationCount);
        } finally {
            _topFrame = _topFrame!.Parent;
        }
    }

#region Builtin Functions

    /** Return the first attribute if multiple valued or the attribute
     *  itself if single-valued.  Used in &lt;names:First()&gt;
     */
    internal static object? BuiltinFirst(object? obj) {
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
    internal static object? BuiltinLast(object? obj) {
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
    internal static object? BuiltinRest(object? obj) {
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

    internal static object? BuiltinTrunc(object? obj) {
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
    internal static object? BuiltinStrip(object? obj) {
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
    internal static object? BuiltinReverse(object? obj) {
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
    internal static object? BuiltinLength(object? obj) {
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

    internal static object? BuiltinTrim(object? obj) => obj is string str ? str.Trim() : obj;

    internal static object? BuiltinStrlen(object? obj) => obj is string str ? str.Length : obj;

#endregion

    /** Just an alias for ArrayList, but this way I can track whether a
     *  list is something Template created or it's an incoming list.
     */
    private sealed class AttributeList : List<object?> {
        public AttributeList(int capacity) : base(capacity) {
        }
        public AttributeList() {
        }
    }

    internal sealed class NoIndentWritingController : AutoIndentWritingController {
        public NoIndentWritingController() : base(Environment.NewLine) {
        }
        protected override int Indent(TextWriter _) {
            return 0;
        }
    }

    private sealed class Aggregate {
        public Dictionary<string,object> Properties { get; } = new ();
        public object this[string propertyName] {
            set => Properties[propertyName] = value;
        }
    }

    private sealed class ContextFrame {

        public ContextFrame? Parent { get; }
        private readonly int _stackDepth;
        private readonly CompiledTemplate _template;
        private readonly object?[] _locals;

        public ContextFrame(CompiledTemplate template, object?[] locals, ContextFrame? parent) {
            _template = template;
            _locals = locals;
            Parent = parent;
            _stackDepth = (parent?._stackDepth ?? 0) + 1;
            if (_stackDepth > 200) {
                throw new InvalidOperationException($"Template stack overflow: {GetEnclosingInstanceStackString()}");
            }
        }

        public object? this[int index] => _locals[index];

        private bool TryGetLocal(string name, out object? value) {
            if (_template.TryGetFrameVariableIndex(name, out var index)) {
                value = _locals[index];
                return true;
            }
            value = null;
            return false;
        }

        public bool TryGetValue(string name, bool skipDictionaries, out object? value) {
            var scope = this;
            // first non-null dictionary we find as we travel down the stack
            TemplateDictionary? dictionary = null;
            do {
                if (scope.TryGetLocal(name, out value)) {
                    return true;
                }
                dictionary ??= scope._template.NativeGroup.FindDictionary(name);
                scope = scope.Parent;
            } while (scope != null);
            if (skipDictionaries) {
                value = null;
                return false;
            }
            value = dictionary;
            return value != null;
        }

        public bool TryGetImportedTemplate(string name, [MaybeNullWhen(returnValue: false)]  out CompiledTemplate template) =>
            _template.NativeGroup.TryLookUpImportedTemplate(name, out template);

        /** If an instance of x is enclosed in a y which is in a z, return
         *  a String of these instance names in order from topmost to lowest;
         *  here that would be "[z y x]".
         */
        private string GetEnclosingInstanceStackString() {
            var names = new string[_stackDepth];
            var p = this;
            var i = _stackDepth-1;
            while (p != null) {
                names[i--] = p._template.Name;
                p = p.Parent;
            }
            Debug.Assert(i == -1);
            return string.Join(" ", names);
        }

    }

}
