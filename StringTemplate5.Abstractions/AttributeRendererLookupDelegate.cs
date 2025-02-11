using System.Diagnostics.CodeAnalysis;

namespace StringTemplate5;

public delegate bool AttributeRendererLookupDelegate(Type type, [MaybeNullWhen(returnValue: false)] out AttributeRendererDelegate res);
