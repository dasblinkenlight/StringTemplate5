using System;
using System.Diagnostics.CodeAnalysis;

namespace StringTemplate5;

internal delegate bool ModelAdaptorLookupDelegate(Type type, [MaybeNullWhen(returnValue: false)] out ModelAdaptorDelegate res);
