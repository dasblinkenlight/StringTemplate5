using System.IO;

namespace StringTemplate5.Runtime;

internal interface ITemplateWritingController {

    /** Value that puts no limit on the length of the line
     *  written by the template.
     */
    public const int NoWrapLineWidth = -1;

    /// The newline character used for this controller
    public string NewLine { get; }

    /** Absolute char index into the output of the char that
     *  we're about to write. Returns 0 if no char written yet.
     */
    int CurrentIndex { get; }

    /** Set the maximum width of the output line.
     */
    int LineWidth { get; set; }

    /** Set the next level of indentation.
     */
    void PushIndentation(string indent);

    /** Drop to the prior level of indentation.
     */
    void PopIndentation();

    /** Start ignoring what is pushed from here on: indentation and anchor points pushed while this is on
     *  add nothing, while those pushed before still apply. Calls nest, and each is ended by EndIgnoringIndentation.
     */
    void BeginIgnoringIndentation();

    /** End what the matching BeginIgnoringIndentation started.
     */
    void EndIgnoringIndentation();

    /** Mark the current column as a temporary anchor point.
     */
    void PushAnchorPoint();

    /** Unmark the previously marked temporary anchor point.
     */
    void PopAnchorPoint();

    /** Write the string, and return how many characters were written.
     *  If a non-null wrap string is supplied, use that string for wrapping.
     *  With auto-indentation and wrapping, this number may be higher than
     *  the length of str.
     */
    int Write(TextWriter writer, string str, string? wrap = null);

    /** Write a wrapping string.
     */
    int WriteWrap(TextWriter writer, string? wrap);

    /** Write a separator string.
     */
    int WriteSeparator(TextWriter writer, string str);

    ITemplateWritingController Clone();

}
