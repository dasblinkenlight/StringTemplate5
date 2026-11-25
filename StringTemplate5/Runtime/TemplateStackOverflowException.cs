using System;

namespace StringTemplate5.Runtime;

internal sealed class TemplateStackOverflowException(string templateStack) : Exception {
    public string TemplateStack { get; } = templateStack;
}
