namespace StringTemplate5.Runtime;

public sealed class TemplateFrame {

    public TemplateFrame(TemplateFrame? parent = null) {
        Parent = parent;
        StackDepth = (parent?.StackDepth ?? 0) + 1;
    }

    public TemplateFrame? Parent { get; }

    public int StackDepth { get; }

    public int InstructionPointer { get; set; }

    /** If an instance of x is enclosed in a y which is in a z, return
     *  a String of these instance names in order from topmost to lowest;
     *  here that would be "[z y x]".
     */
    public string GetEnclosingInstanceStackString() {
        var names = new string[StackDepth];
        var p = this;
        var i = StackDepth-1;
        while (p != null) {
            names[i--] = "<unknown>"; // TODO: p.Template.impl.Name;
            p = p.Parent;
        }
        System.Diagnostics.Debug.Assert(i == -1);
        return string.Join(" ", names);
    }

}
