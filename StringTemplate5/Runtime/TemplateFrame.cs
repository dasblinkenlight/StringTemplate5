using System.Diagnostics;
using StringTemplate5.Compiler;

namespace StringTemplate5.Runtime;

internal sealed class TemplateFrame {

    public TemplateFrame? Parent { get; }
    public int StackDepth { get; }
    public CompiledTemplate Template;
    private readonly object?[] _locals;

    public TemplateFrame(CompiledTemplate template, object?[] locals, TemplateFrame? parent) {
        Template = template;
        _locals = locals;
        Parent = parent;
        StackDepth = (parent?.StackDepth ?? 0) + 1;
    }

    public object? this[int index] => _locals[index];

    private bool TryGetLocal(string name, out object? value) {
        if (Template.TryGetFrameVariableIndex(name, out var index)) {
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
            dictionary ??= scope.Template.NativeGroup.FindDictionary(name);
            scope = scope.Parent;
        } while (scope != null);
        if (skipDictionaries) {
            value = null;
            return false;
        }
        value = dictionary;
        return value != null;
    }

    /** If an instance of x is enclosed in a y which is in a z, return
     *  a String of these instance names in order from topmost to lowest;
     *  here that would be "[z y x]".
     */
    public string GetEnclosingInstanceStackString() {
        var names = new string[StackDepth];
        var p = this;
        var i = StackDepth-1;
        while (p != null) {
            names[i--] = p.Template.Name;
            p = p.Parent;
        }
        Debug.Assert(i == -1);
        return string.Join(" ", names);
    }

}
