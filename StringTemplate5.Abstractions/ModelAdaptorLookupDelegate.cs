using System.Diagnostics.CodeAnalysis;

namespace StringTemplate5;

public delegate bool ModelAdaptorLookupDelegate(Type type, [MaybeNullWhen(returnValue: false)] out ModelAdaptorDelegate res);
