using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace StringTemplate5.Runtime;

// Lays out what a template writes: indentation, anchors and wrapping
internal class AutoIndentWritingController {

    // A line width that puts no limit on the length of the lines a template writes
    public const int NoWrapLineWidth = -1;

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

    // Writes the string, after the wrap string if one is given and the line is full, and returns how many
    // characters were written, which indentation and wrapping can make more than the length of the string
    public int Write(TextWriter writer, string str, string? wrap = null) {
        var n = WriteWrap(writer, wrap);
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

    // Writes the wrap string, if there is one and the line is full
    public int WriteWrap(TextWriter writer, string? wrap) {
        // wrap is optional
        if (wrap == null) {
            return 0;
        }
        // if we want to wrap, but already at the start of the line (last char was \n)
        // or we have not hit or exceeded the threshold, do not write a wrap.
        if (LineWidth == NoWrapLineWidth || AtStartOfLine || _column < LineWidth) {
            return 0;
        }
        // ok to wrap
        // Walk wrap string and look for A\nB.  Spit out A\n
        // then spit indent or anchor, whichever is larger,
        // then spit out B.
        var n = 0;
        foreach (var c in wrap) {
            switch (c) {
                case '\r':
                    continue;
                case '\n':
                    writer.Write(NewLine);
                    n += NewLine.Length;
                    _column = 0;
                    CurrentIndex += NewLine.Length;
                    n += Indent(writer);
                    // continue writing any chars out
                    break;
                default:
                    // Write A or B part
                    n++;
                    writer.Write(c);
                    _column++;
                    CurrentIndex++;
                    break;
            }
        }
        return n;
    }

    // Writes a separator
    public int WriteSeparator(TextWriter writer, string str) => Write(writer, str, null);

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
