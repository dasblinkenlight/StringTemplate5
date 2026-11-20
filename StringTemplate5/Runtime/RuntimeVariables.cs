using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace StringTemplate5.Runtime;

internal class RuntimeVariables : IRuntimeVariables {

    private readonly Dictionary<string,object?> _ctxVars = new ();

    public bool TryGetValue(string key, out object? value) =>
        _ctxVars.TryGetValue(key, out value);

    public IRuntimeVariables Add(string name, object? value) {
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

    public IRuntimeVariables Remove(string name) {
        _ctxVars.Remove(name);
        return this;
    }

    /** Split "aggregateName.{propName1,propName2}" into list [propName1,propName2]
     *  and the aggregateName. Spaces are allowed around ','.
     */
    public IRuntimeVariables AddMany(string aggregateSpec, params object[] values) {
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
        if (propNames.Any(string.IsNullOrWhiteSpace)) {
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
        return this;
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

    /** Just an alias for List, but this way I can track whether a
     *  list is something Template created or it's an incoming list.
     */
    private sealed class AttributeList : List<object?> {
        public AttributeList(int capacity) : base(capacity) {
        }
        public AttributeList() {
        }
    }

    public sealed class Aggregate {
        public Dictionary<string,object> Properties { get; } = new ();
        public object this[string propertyName] {
            set => Properties[propertyName] = value;
        }
    }

}
