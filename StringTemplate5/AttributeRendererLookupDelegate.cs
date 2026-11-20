using System;
using System.Diagnostics.CodeAnalysis;

namespace StringTemplate5;

internal delegate bool AttributeRendererLookupDelegate(Type type, [MaybeNullWhen(returnValue: false)] out AttributeRendererDelegate res);
