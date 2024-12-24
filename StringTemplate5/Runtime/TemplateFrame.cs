using System.Diagnostics;
using StringTemplate5.Compiler;

namespace StringTemplate5.Runtime;

internal sealed class TemplateFrame {

    public TemplateFrame? Parent { get; }
    public int StackDepth { get; }
    private readonly CompiledTemplate _template;
    private readonly object?[] _locals;

    public TemplateFrame(CompiledTemplate template, object?[] locals, TemplateFrame? parent) {
        _template = template;
        _locals = locals;
        Parent = parent;
        StackDepth = (parent?.StackDepth ?? 0) + 1;
    }

    public object? this[int index] => _locals[index];

    private bool TryGetLocal(string name, out object? value) =>
        _template.TryGetLocalFromFrame(this, name, out value);

    public bool TryGetValue(string name, out object? value) {
        var scope = this;
        do {
            if (scope.TryGetLocal(name, out value)) {
                return true;
            }
            scope = scope.Parent;
        } while (scope != null);
        value = null;
        return false;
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
            names[i--] = p._template.Name;
            p = p.Parent;
        }
        Debug.Assert(i == -1);
        return string.Join(" ", names);
    }

}
