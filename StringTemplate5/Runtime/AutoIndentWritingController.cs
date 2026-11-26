using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace StringTemplate5.Runtime;

// Lays out what a template writes: indentation, anchors and wrapping
internal class AutoIndentWritingController {

    // A line width that puts no limit on the length of the lines a template writes
    private const int NoWrapLineWidth = -1;

    private readonly StringBuilder _currentIndent = new ();
    /// <summary>
    /// Stack of indent positions inside the _currentIndent
    /// </summary>
    private readonly Stack<int> _indentPositions = new ();

    /// <summary>
    /// Stack of integer anchors (char positions in line)
    /// </summary>
    private readonly Stack<int> _anchors = new ();

    private int _column;

    // how many BeginIgnoringIndentation calls have not been ended yet
    private int _ignoringIndentation;

    private bool IsIgnoringIndentation => _ignoringIndentation != 0;

    private bool AtStartOfLine => _column == 0;

    // The spaces at the end of a separator written before an item that may wrap: they are written with the
    // item, or dropped if the item wraps, so that a wrapped line does not end in them
    private string _pendingSeparatorEnd = string.Empty;

    public AutoIndentWritingController(string? newline, int? lineWidth = null) {
        NewLine = newline ?? Environment.NewLine;
        LineWidth = lineWidth ?? NoWrapLineWidth;
    }

    protected AutoIndentWritingController(AutoIndentWritingController? other) {
        NewLine = other?.NewLine ?? Environment.NewLine;
        if (other == null) {
            return;
        }
        LineWidth = other.LineWidth;
        // Don't copy anchors, because outer controller deals with them.
        _column = other._column;
        // what the clone pushes is ignored too, because it is written inside what the original ignores
        _ignoringIndentation = other._ignoringIndentation;
    }

    public virtual AutoIndentWritingController Clone() => new AutoIndentWritingController(this);

    // The index in the output of the next character to write; 0 before anything is written
    public int CurrentIndex { get; private set; }

    // The maximum width of the lines, for wrapping
    public int LineWidth { get; set; }

    // The newline this controller writes
    public string NewLine { get; }

    // Sets the next level of indentation
    public void PushIndentation(string indent) {
        _indentPositions.Push(_currentIndent.Length);
        if (!IsIgnoringIndentation) {
            _currentIndent.Append(indent);
        }
    }

    // Drops to the previous level of indentation
    public void PopIndentation() {
        var posToRemove = _indentPositions.Pop();
        _currentIndent.Remove(posToRemove, _currentIndent.Length - posToRemove);
    }

    // Starts ignoring what is pushed from here on: indentation and anchor points pushed while this is on add
    // nothing, while those pushed before still apply. Calls nest, and each is ended by EndIgnoringIndentation.
    public void BeginIgnoringIndentation() => _ignoringIndentation++;

    // Ends what the matching BeginIgnoringIndentation started
    public void EndIgnoringIndentation() => _ignoringIndentation--;

    // Marks the current column as a temporary anchor point; one pushed while ignoring repeats the one in effect,
    // so it changes nothing
    public void PushAnchorPoint() => _anchors.Push(IsIgnoringIndentation ? CurrentAnchor : _column);

    // the anchor point in effect; with none, 0 pads no line
    private int CurrentAnchor => _anchors.TryPeek(out var anchor) ? anchor : 0;

    // Unmarks the anchor point marked last
    public void PopAnchorPoint() => _anchors.Pop();

    // Writes the text, indenting each line as its first character is written
    private int WriteText(TextWriter writer, string str) {
        var n = 0;
        var valueLength = str.Length;
        var newlineLength = NewLine.Length;
        for (var i = 0; i < valueLength; i++) {
            var c = str[i];
            switch (c) {
                // found \n or \r\n newline?
                case '\r':
                    continue;
                case '\n':
                    writer.Write(NewLine);
                    _column = 0;
                    n += newlineLength;
                    CurrentIndex += newlineLength;
                    continue;
            }
            // regular character
            // check to see if we are at the start of a line; need indent if so
            if (AtStartOfLine) {
                n += Indent(writer);
            }
            n++;
            writer.Write(c);
            _column++;
            CurrentIndex++;
        }
        return n;
    }

    // Writes the wrap string, if there is one and the line is full, in place of the spaces at the end of a separator
    // that are waiting; otherwise writes those spaces. They count toward the line, as they would if written.
    // The wrap is written as any other text: the indentation after its newline is written with the next character,
    // so a wrap that nothing follows on its line leaves no indentation behind.
    public int WriteWrap(TextWriter writer, string? wrap) {
        var separatorEnd = _pendingSeparatorEnd;
        _pendingSeparatorEnd = string.Empty;
        // if no wrap is wanted, or we are already at the start of the line (last char was \n),
        // or we have not hit or exceeded the threshold, write the end of the separator instead of a wrap
        if (wrap == null || LineWidth == NoWrapLineWidth || AtStartOfLine
            || _column + separatorEnd.Length < LineWidth) {
            return WriteText(writer, separatorEnd);
        }
        return WriteText(writer, wrap);
    }

    // Writes the string, after the wrap string if one is given and the line is full, and returns how many
    // characters were written, which indentation and wrapping can make more than the length of the string
    public int Write(TextWriter writer, string str, string? wrap = null) =>
        WriteWrap(writer, wrap) + WriteText(writer, str);

    // Writes a separator
    // Writes a separator; before items that wrap, the spaces at its end wait for the next item
    public int WriteSeparator(TextWriter writer, string str, string? wrap) {
        if (wrap == null) {
            return Write(writer, str);
        }
        var trimmed = str.TrimEnd(' ', '\t');
        var n = Write(writer, trimmed);
        // set after writing, since every write starts by writing what is waiting
        _pendingSeparatorEnd = str[trimmed.Length..];
        return n;
    }

    // Writes the end of a separator that is still waiting, after an item that wrote nothing
    public int WritePendingSeparatorEnd(TextWriter writer) => WriteWrap(writer, null);

    protected virtual int Indent(TextWriter writer) {
        var n = _currentIndent.Length;
        writer.Write(_currentIndent);
        // If current anchor is beyond current indent width, indent to anchor
        // *after* doing indents (might be tabs in there or whatever)
        var indentWidth = n;
        if (_anchors.Count > 0 && _anchors.Peek() > indentWidth) {
            var remainder = _anchors.Peek() - indentWidth;
            writer.Write(new string(' ', remainder));
            n += remainder;
        }
        _column += n;
        CurrentIndex += n;
        return n;
    }

}
