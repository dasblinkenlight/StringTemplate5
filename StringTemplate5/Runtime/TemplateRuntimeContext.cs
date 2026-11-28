using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.IO;
using System.Linq;
using StringTemplate5.Compiler;

namespace StringTemplate5.Runtime;

internal sealed class TemplateRuntimeContext {

    // The output that is being written: the writer that receives it, and the controller that lays it out.
    // The scopes form a stack: running a template, turning a value into text, and writing to a named output
    // each put a scope on top of it, and take the scope off when they are done.
    // The writer of this kind of scope belongs to whoever made it.
    private class OutputScope {

        public TextWriter Writer { get; }

        public AutoIndentWritingController Controller { get; }

        public OutputScope? Parent { get; }

        public OutputScope(TextWriter writer, AutoIndentWritingController controller, OutputScope? parent) {
            Writer = writer;
            Controller = controller;
            Parent = parent;
        }

        // called when the scope is taken off the stack
        public virtual void Close() {
        }

    }

    // The scope of an output that a template names; its writer was opened for the scope, and is closed with it
    private sealed class NamedOutputScope : OutputScope {

        public NamedOutputScope(TextWriter writer, AutoIndentWritingController controller, OutputScope? parent) :
            base(writer, controller, parent) {
        }

        public override void Close() => Writer.Dispose();

    }

    private OutputScope _output;

    public AutoIndentWritingController Controller => _output.Controller;

    // Writes into a scope of its own, which is opened first and closed afterward. This is the one place where
    // a failure to open, write or close an output is handled: it is reported, and ends what is written to the scope.
    private int WriteInScope(Func<OutputScope> open, Func<int> write) {
        try {
            _output = open();
            try {
                return write();
            } finally {
                // the scope of the context itself stays at the bottom, so there is a scope left under this one
                var scope = _output;
                _output = scope.Parent!;
                scope.Close();
            }
        } catch (IOException ioe) {
            ErrorListener.IOError(TemplateErrorType.WriteIoError, ioe);
            return 0;
        }
    }

    // finds templates by their full names, ahead of the groups of the running template
    private readonly ICompiledTemplateLookup? _contextLookup;

    private ContextFrame _topFrame = new (CompiledTemplate.MakeEmpty("root-frame"),
        TemplateGroup.InvariantGroup, TemplateGroup.InvariantGroup, [], null);

    private readonly CultureInfo _culture;

    public string NewLine { get; }

    private readonly ModelAdaptorLookupDelegate _adaptorLookup;

    private readonly AttributeRendererLookupDelegate? _rendererLookup;

    private readonly RuntimeVariableLookupDelegate _variableLookup;

    private readonly OutputResolverDelegate? _outputResolver;

    private readonly HashSet<string> _writtenOutputs = [];

    // the named outputs being written by templates on the stack
    private readonly HashSet<string> _openOutputs = [];

    private readonly int _maxTemplateDepth;

    public ITemplateErrorListener ErrorListener { get; }

    private AutoIndentWritingController NoIndentController =>
        new NoIndentWritingController(_output.Controller);

    public TemplateRuntimeContext(
        AutoIndentWritingController controller,
        ITemplateErrorListener errorListener,
        ModelAdaptorLookupDelegate? adaptorLookup = null,
        ICompiledTemplateLookup? templateLookup = null,
        AttributeRendererLookupDelegate? rendererLookup = null,
        RuntimeVariableLookupDelegate? variableLookup = null,
        CultureInfo? culture = null,
        string? newLine = null,
        OutputResolverDelegate? outputResolver = null,
        int maxTemplateDepth = TemplateRendererOptions.DefaultMaxTemplateDepth
    ) {
        // nothing is written before a template runs, which brings a writer of its own
        _output = new OutputScope(TextWriter.Null, controller, null);
        ErrorListener = errorListener;
        _adaptorLookup = adaptorLookup ?? DefaultAdaptorLookup;
        _contextLookup = templateLookup;
        _rendererLookup = rendererLookup;
        _variableLookup = variableLookup ?? EmptyLookup;
        _culture = culture ?? CultureInfo.CurrentCulture;
        NewLine = newLine ?? Environment.NewLine;
        _outputResolver = outputResolver;
        _maxTemplateDepth = maxTemplateDepth;
    }

    // Writes the object where the template is being written, or to the output that the output option names.
    // The named output gets the text with indentation of its own, and nothing is written here.
    // Writes text of the template itself
    public int WriteText(string text) => _output.Controller.Write(_output.Writer, text);

    public int WriteObjectWithOptions(object? obj, string?[]? options) =>
        ResolveOutputAndWrite(options, () => WriteObjectWithAnchor(obj, options));

    // Writes where the template is being written, and returns how many characters that produced.
    // If the options specify an output, write to that output in a new scope, and return 0,
    // because the current output stays unchanged.
    // If there is no resolver for a name, or we try to open an output that is already open recursively,
    // nothing is written, and an error is reported.
    private int ResolveOutputAndWrite(string?[]? options, Func<int> write) {
        var outputName = options?[(int)RenderOption.Output];
        if (outputName == null) {
            return write();
        }
        var resolver = _outputResolver;
        if (resolver == null) {
            ErrorListener.RuntimeError(TemplateErrorType.NoOutputResolver, null, outputName);
            return 0;
        }
        if (!_openOutputs.Add(outputName)) {
            ErrorListener.RuntimeError(TemplateErrorType.OutputAlreadyOpen, null, outputName);
            return 0;
        }
        try {
            WriteInScope(() =>
                new NamedOutputScope(
                    resolver(outputName, append: !_writtenOutputs.Add(outputName)),
                    new AutoIndentWritingController(NewLine, _output.Controller.LineWidth),
                    _output),
                write);
        } finally {
            _openOutputs.Remove(outputName);
        }
        return 0;
    }

    private int WriteObjectWithAnchor(object? obj, string?[]? options) {
        var needAnchor = options?[(int)RenderOption.Anchor] != null;
        if (needAnchor) {
            _output.Controller.PushAnchorPoint();
        }
        var res = WriteObject(obj, options);
        if (needAnchor) {
            _output.Controller.PopAnchorPoint();
        }
        return res;
    }

    /** Generic method to emit text for an object. It differentiates
     *  between templates, iterable objects, and plain old C# objects (POCOs)
     */
    private int WriteObject(object? obj, string?[]? options) =>
        Builtin.GetEnumeratorFromEnumerable(obj ?? options?[(int)RenderOption.Null]) switch {
            null => 0,
            // A bare template passed as a value, such as a dictionary value, has no group of its own;
            // like an anonymous subtemplate, it is bound to the frame that writes it
            CompiledTemplate template => WriteTemplate(_topFrame.BindSubtemplate(template)),
            CompiledTemplateInfo templateInfo => WriteTemplate(templateInfo),
            IEnumerator enumerator => WriteEnumerator(enumerator, options),
            var poco => WritePlainObject(poco, options)
        };

    // A template written as a value goes to the output it is written to, laid out by the controller of that output
    private int WriteTemplate(CompiledTemplateInfo templateInfo) {
        // this template was passed as data, so it needs to pull its parameters from variables:
        var locals = BuildFrameForTemplate(templateInfo, TemplateArguments.Empty, takesVariables: true);
        return ExecuteTemplate(templateInfo.Template,
            templateInfo.DefinedIn, templateInfo.ResolveFrom,
            _output.Writer, _output.Controller,
            locals, iterationCount: 0);
    }

    private int WriteEnumerator(IEnumerator it, string?[]? options) {
        var n = 0;
        var separator = options?[(int)RenderOption.Separator];
        var wrap = options?[(int)RenderOption.Wrap];
        var seenAValue = false;
        while (it.MoveNext()) {
            var iterValue = it.Current;
            // Write separator after the first value
            var needSeparator = seenAValue &&
                (iterValue != null // either we have a value
            ||  options?[(int)RenderOption.Null] != null); // or no value but null option
            if (needSeparator && separator != null) {
                n += _output.Controller.WriteSeparator(_output.Writer, separator, wrap);
            }
            var nw = WriteObject(iterValue, options);
            if (nw > 0) {
                seenAValue = true;
            }
            n += nw + _output.Controller.WritePendingSeparatorEnd(_output.Writer);
        }
        return n;
    }

    private int WritePlainObject(object obj, string?[]? options) {
        string? formatString = null;
        if (options != null) {
            formatString = options[(int)RenderOption.Format];
        }
        var renderer = GetAttributeRenderer(obj.GetType());
        string val;
        if (renderer != null) {
            val = renderer(obj, formatString, _culture);
        } else {
            if (obj is bool b) {
                val = b ? "true" : "false";
            } else {
                val = obj.ToString()!;
            }
        }
        return _output.Controller.Write(_output.Writer, val, options?[(int)RenderOption.Wrap]);
    }

    private AttributeRendererDelegate? GetAttributeRenderer(Type attributeType) =>
        _rendererLookup != null && _rendererLookup(attributeType, out var res) ? res : null;

    public object? GetFrameAttribute(int index) => _topFrame[index];

    // Runs a map whose text is used as a value: the text of each item, and null for an item whose values are all null
    public IList<string?> ApplyTemplate(
        object[] inputs,
        CompiledTemplateInfo[] templates,
        TemplateArguments[] extraArgs,
        bool preserveIndentation
    ) {
        var res = new List<string?>();
        foreach (var call in MapCalls(inputs, templates, extraArgs)) {
            if (call == null) {
                res.Add(null);
                continue;
            }
            using var writer = new StringWriter();
            RunMapCall(call.Value, writer, MakeNestedController(preserveIndentation));
            res.Add(writer.ToString());
        }
        return res;
    }

    // Runs a map without buffering, while keeping indentation. The separator and null options work as usual.
    public int WriteTemplateMap(
        object[] inputs,
        CompiledTemplateInfo[] templates,
        TemplateArguments[] extraArgs,
        string?[]? options
    ) => ResolveOutputAndWrite(options, () => WriteTemplateMapInScope(inputs, templates, extraArgs, options));

    private int WriteTemplateMapInScope(
        object[] inputs,
        CompiledTemplateInfo[] templates,
        TemplateArguments[] extraArgs,
        string?[]? options
    ) {
        var separator = options?[(int)RenderOption.Separator];
        var nullRepresentation = options?[(int)RenderOption.Null];
        var wrap = options?[(int)RenderOption.Wrap];
        var needAnchor = options?[(int)RenderOption.Anchor] != null;
        var controller = _output.Controller;
        if (needAnchor) {
            controller.PushAnchorPoint();
        }
        var n = 0;
        var seenAValue = false;
        foreach (var call in MapCalls(inputs, templates, extraArgs)) {
            if (call == null && nullRepresentation == null) {
                continue;
            }
            if (seenAValue && separator != null) {
                n += controller.WriteSeparator(_output.Writer, separator, wrap);
            }
            // a null item is written as a value, which wraps by itself
            var nw = call == null
                ? WriteObject(null, options)
                : WriteWrap(wrap) + RunMapCall(call.Value, _output.Writer, controller);
            seenAValue |= nw > 0;
            n += nw + controller.WritePendingSeparatorEnd(_output.Writer);
        }
        if (needAnchor) {
            controller.PopAnchorPoint();
        }
        return n;
    }

    private int WriteWrap(string? wrap) => _output.Controller.WriteWrap(_output.Writer, wrap);

    // Represents one call of a map: the template for an item, and the arguments it gets
    private readonly record struct MapCall(CompiledTemplateInfo TemplateInfo, TemplateArguments Args, int IterationNumber);

    // The calls of a map, one per item, in order, with null for an item whose values are all null. If the templates
    // do not take the arguments, that is reported, and there are no calls.
    private IEnumerable<MapCall?> MapCalls(object[] inputs, CompiledTemplateInfo[] templates, TemplateArguments[] extraArgs) {
        Debug.Assert(templates.Length != 0);
        Debug.Assert(extraArgs.Length == templates.Length);
        var enumerators = inputs.Select(Builtin.GetEnumeratorOrSingleton).ToArray();
        var numParams = templates.Select(t => t.Template.Parameters.Count).Distinct().ToArray();
        if (numParams.Length != 1) {
            ErrorListener.RuntimeError(TemplateErrorType.InconsistentFormalParameters,
                null, string.Join(", ", numParams));
            yield break;
        }
        // all templates in a rotation group must match the number of explicit parameters with extra args
        foreach (var (template, args) in templates.Zip(extraArgs, (t, a) => (t.Template, a))) {
            var numArgs = args.Arguments.Length + enumerators.Length;
            // a pass-through may fill the required parameters that the arguments leave, and reports what it cannot
            if (numArgs > template.Parameters.Count || (!args.HasPassThrough && numArgs < template.RequiredParameterCount)) {
                ErrorListener.RuntimeError(
                    template.IsAnonymous ?
                        TemplateErrorType.AnonMapArgumentCountMismatch :
                        TemplateErrorType.MapArgumentCountMismatch,
                    null, template.Parameters.Count, enumerators.Length);
                yield break;
            }
        }
        // iterate until none of the iterators can produce a value
        var iterationCount = 0;
        var arguments = new object?[enumerators.Length];
        while (true) {
            var allEmpty = true;
            var allNull = true;
            for (var argIndex = 0; argIndex < enumerators.Length; argIndex++) {
                var it = enumerators[argIndex];
                if (it.MoveNext()) {
                    arguments[argIndex] = it.Current;
                    allEmpty = false;
                    allNull &= arguments[argIndex] == null;
                } else {
                    arguments[argIndex] = null;
                }
            }
            if (allEmpty) {
                yield break;
            }
            if (allNull) {
                yield return null;
                continue;
            }
            // a map over several templates, as in <xs:a(),b()>, takes them in turn: a for the first item, b for
            // the second, and again for the third; items whose values are all null do not take a turn
            var templateIndex = iterationCount % templates.Length;
            yield return new MapCall(templates[templateIndex], extraArgs[templateIndex].Amend(arguments), iterationCount++);
        }
    }

    private int RunMapCall(MapCall call, TextWriter writer, AutoIndentWritingController controller) {
        var locals = BuildFrameForTemplate(call.TemplateInfo, call.Args, takesVariables: false);
        return ExecuteTemplate(call.TemplateInfo.Template,
            call.TemplateInfo.DefinedIn,
            call.TemplateInfo.ResolveFrom,
            writer, controller, locals, call.IterationNumber);
    }

    public object? GetAttribute(string name, bool skipDictionaries = false) {
        if (_topFrame.TryGetValue(name, skipDictionaries, out var res)) {
            return res;
        }
        if (_variableLookup(name, out res)) {
            return res;
        }
        ErrorListener.RuntimeError(TemplateErrorType.NoSuchAttribute, null, name);
        return null;
    }

    private bool TryGetFrameAttribute(string name, out object? res) {
        if (_topFrame.TryGetValue(name, skipDictionaries: true, out res)) {
            return true;
        }
        res = null;
        return false;
    }

    public object? GetObjectProperty(object? obj, object? property) {
        if (obj == null) {
            ErrorListener.RuntimeError(TemplateErrorType.NoSuchProperty, null, $"null.{property}");
            return null;
        }
        if (!_adaptorLookup(obj.GetType(), out var adaptorDelegate)) {
            return null;
        }
        var propName = ToString(property) ?? "null";
        try {
            return adaptorDelegate(obj, property, propName);
        } catch (TemplateNoSuchPropertyException e) {
            ErrorListener.RuntimeError(TemplateErrorType.NoSuchProperty, e, e.PropertyName);
        }
        return null;
    }

    public CompiledTemplateInfo? GetTemplate(object? nameObj) {
        if (nameObj != null) {
            var name = ToString(nameObj)!;
            var byFullName = _contextLookup?.FindTemplateInfo(name);
            var res = byFullName ?? _topFrame.FindTemplate(name);
            if (res == null) {
                ErrorListener.RuntimeError(TemplateErrorType.NoSuchTemplate, null, name);
                return null;
            }
            // a template found by a path belongs to another group, which decides whether it can be used here
            var owner = byFullName != null ? byFullName.ResolveFrom : _topFrame.FindGroupOfPath(name);
            return owner == null || _topFrame.CanUseTemplateOf(owner, name, ErrorListener) ? res : null;
        }
        ErrorListener.RuntimeError(TemplateErrorType.InvalidTemplateNameSpecifier, null);
        return null;
    }

    public CompiledTemplateInfo? GetImportedTemplate(string name) {
        if (_topFrame.TryGetImportedTemplate(name, out var template)) {
            return template;
        }
        if (!TemplateGroup.IsRegionName(name)) {
            ErrorListener.RuntimeError(TemplateErrorType.NoImportedTemplate, null, name);
        }
        return null;
    }

    // Anonymous subtemplates inherit the defined-in and resolve-from groups of the enclosing frame.
    public CompiledTemplateInfo BindSubtemplate(CompiledTemplate subtemplate) =>
        _topFrame.BindSubtemplate(subtemplate);

    // Runs the template of a render, which takes its parameters from the variables, and writes it to the output
    // as it runs
    public void RunTopLevelTemplate(CompiledTemplateInfo templateInfo, TextWriter output) {
        try {
            var locals = BuildFrameForTemplate(templateInfo, TemplateArguments.Empty, takesVariables: true);
            ExecuteTemplateAndReportErrors(templateInfo.Template, templateInfo,
                output, MakeNestedController(preserveIndentation: true), locals, iterationNumber: 0);
        } catch (TemplateStackOverflowException e) {
            // nesting that is too deep ends the whole render, and is reported once
            ErrorListener.RuntimeError(TemplateErrorType.TemplateStackOverflow, null, e.TemplateStack);
        }
    }

    // Runs a template that a template writes where it is, straight into the output it is written to; the template
    // goes on with the indentation in effect, and without the indentation it pushes itself unless it preserves it
    public int WriteTemplateCall(
        CompiledTemplateInfo? templateInfo,
        TemplateArguments args,
        bool preserveIndentation,
        int iterationNumber,
        string?[]? options
    ) {
        if (templateInfo == null) {
            return 0;
        }
        return ResolveOutputAndWrite(options,
            () => WriteTemplateCallInScope(templateInfo, args, preserveIndentation, iterationNumber, options));
    }

    private int WriteTemplateCallInScope(
        CompiledTemplateInfo templateInfo,
        TemplateArguments args,
        bool preserveIndentation,
        int iterationNumber,
        string?[]? options
    ) {
        Debug.Assert(args.ArgNames == null || args.ArgNames.Length == args.Arguments.Length);
        var locals = BuildFrameForTemplate(templateInfo, args, takesVariables: false);
        var controller = _output.Controller;
        // the anchor is pushed before indentation is ignored, so that it applies
        var needAnchor = options?[(int)RenderOption.Anchor] != null;
        if (needAnchor) {
            controller.PushAnchorPoint();
        }
        var n = WriteWrap(options?[(int)RenderOption.Wrap]);
        if (!preserveIndentation) {
            controller.BeginIgnoringIndentation();
        }
        try {
            return n + ExecuteTemplateAndReportErrors(templateInfo.Template, templateInfo,
                _output.Writer, controller, locals, iterationNumber);
        } finally {
            if (!preserveIndentation) {
                controller.EndIgnoringIndentation();
            }
            if (needAnchor) {
                controller.PopAnchorPoint();
            }
        }
    }

    // Runs a template whose text is used as a value
    public string RunTemplate(
        CompiledTemplateInfo? templateInfo,
        TemplateArguments args,
        bool preserveIndentation,
        int iterationNumber = 0
    ) {
        if (templateInfo == null) {
            return string.Empty;
        }
        var template = templateInfo.Template;
        Debug.Assert(args.ArgNames == null || args.ArgNames.Length == args.Arguments.Length);
        var locals = BuildFrameForTemplate(templateInfo, args, takesVariables: false);
        return ExecuteTemplateToString(template, templateInfo, preserveIndentation, locals, iterationNumber);
    }

    // Template defaults of parameters run in the defined-in and resolve-from groups of the template that declares them
    private string RunTopLevelTemplateWithTemporaryLocals(
        CompiledTemplate template,
        CompiledTemplateInfo declaringTemplate,
        object?[] locals
    ) => ExecuteTemplateToString(template, declaringTemplate, preserveIndentation: true, locals, iterationNumber: 0);

    private string ExecuteTemplateToString(
        CompiledTemplate template,
        CompiledTemplateInfo binding,
        bool preserveIndentation,
        object?[] locals,
        int iterationNumber
    ) {
        using var writer = new StringWriter();
        ExecuteTemplateAndReportErrors(template, binding,
            writer, MakeNestedController(preserveIndentation), locals, iterationNumber);
        return writer.ToString();
    }

    // Runs a template in the defined-in and resolve-from groups of the given template instance, reporting errors it raises;
    // returns how many characters it wrote, which is 0 for a template that fails
    private int ExecuteTemplateAndReportErrors(
        CompiledTemplate template,
        CompiledTemplateInfo binding,
        TextWriter writer,
        AutoIndentWritingController controller,
        object?[] locals,
        int iterationNumber
    ) {
        try {
            return ExecuteTemplate(template,
                binding.DefinedIn,
                binding.ResolveFrom,
                writer, controller, locals, iterationNumber);
        } catch (TemplateStackOverflowException) {
            throw;
        } catch (Exception e) {
            ErrorListener.RuntimeError(TemplateErrorType.ErrorRunningTemplate, e, template.Name, e.Message);
            return 0;
        }
    }

    public string? ToString(object? value) {
        switch (value) {
            case null:
                return null;
            case string s:
                return s;
        }
        var sw = new StringWriter();
        WriteInScope(() => new OutputScope(sw, NoIndentController, _output), () => WriteObject(value, options: null));
        return sw.ToString();
    }

    public string? CheckIsString(object? value, string errorContext) {
        switch (value) {
            case null: return null;
            case string s: return s;
            default:
                ErrorListener.RuntimeError(TemplateErrorType.ExpectingString, null, errorContext, value.GetType());
                return null;
        }
    }

    private AutoIndentWritingController MakeNestedController(bool preserveIndentation) =>
        preserveIndentation ? _output.Controller.Clone() : NoIndentController;

    private object?[] BuildFrameForTemplate(CompiledTemplateInfo templateInfo, TemplateArguments args, bool takesVariables) {
        var template = templateInfo.Template;
        if (args.Arguments.Length > template.Parameters.Count) {
            ErrorListener.RuntimeError(TemplateErrorType.ArgumentCountMismatch, null,
                args.Arguments.Length, template.Name, template.Parameters.Count);
            return new object?[template.Parameters.Count];
        }
        // validate names and decide if we need to re-order arguments
        var needReordering = false;
        var argNameIndex = new int[args.ArgNames?.Length ?? 0];
        var includedInNames = new bool[template.Parameters.Count];
        if (args.ArgNames != null) {
            for (var i = 0; i < args.ArgNames.Length; ++i) {
                if (template.TryGetFrameVariableIndex(args.ArgNames[i], out var idx)) {
                    if (idx != i) {
                        needReordering = true;
                    }
                    argNameIndex[i] = idx;
                    includedInNames[idx] = true;
                } else {
                    ErrorListener.RuntimeError(
                        TemplateErrorType.ArgumentNameUnknown, null, args.ArgNames[i]);
                    return new object?[template.Parameters.Count];
                }
            }
        }
        var unassignedCount = template.Parameters.Count;
        var assigned = new bool[template.Parameters.Count];
        for (var i = 0; i != template.Parameters.Count; i++) {
            // implicit parameters cannot follow non-implicit parameters, so we can stop early
            if (!template.Parameters[i].IsImplicit) {
                break;
            }
            assigned[i] = true;
            unassignedCount--;
        }
        // prepare locals
        var locals = new object?[template.Parameters.Count];
        // copy arguments into parameter positions
        if (!needReordering) {
            args.Arguments.CopyTo(locals, 0);
            for (var i = 0; i != args.Arguments.Length; i++) {
                if (!assigned[i]) {
                    assigned[i] = true;
                    unassignedCount--;
                }
            }
        } else {
            Debug.Assert(args.ArgNames != null);
            for (var i = 0; i < args.ArgNames.Length; ++i) {
                // We know the lookup is going to succeed
                var argIndex = argNameIndex[i];
                locals[argIndex] = args.Arguments[i];
                if (!assigned[argIndex]) {
                    assigned[argIndex] = true;
                    unassignedCount--;
                }
            }
            // the arguments after the named ones, which a map adds, fill the parameters not named, in order
            var paramIndex = 0;
            for (var i = args.ArgNames.Length; i < args.Arguments.Length; ++i) {
                while (includedInNames[paramIndex]) {
                    paramIndex++;
                    // The number of arguments does not exceed the number of parameters, and each name takes
                    // at most one parameter, leaving an unnamed parameter for each unnamed argument
                    Debug.Assert(paramIndex < includedInNames.Length);
                }
                locals[paramIndex] = args.Arguments[i];
                assigned[paramIndex] = true;
                Debug.Assert(unassignedCount > 0);
                unassignedCount--;
                paramIndex++;
            }
        }
        // assign pass-through values ahead of the defaults
        var missingPassThroughNames = new HashSet<string>();
        if (args.HasPassThrough) {
            Debug.Assert(args.ArgNames != null);
            // the parameters that named or mapped arguments have filled keep their values
            foreach (var param in template.Parameters.Where(p => !assigned[p.Index])) {
                if (TryGetFrameAttribute(param.Name, out var value)) {
                    locals[param.Index] = value;
                    assigned[param.Index] = true;
                    unassignedCount--;
                } else {
                    missingPassThroughNames.Add(param.Name);
                }
            }
        }
        // provide values for the omitted parameters
        // run template defaults after non-template defaults
        var deferred = new List<FormalParameter>();
        foreach (var param in template.Parameters) {
            var index = param.Index;
            // When we have named arguments, we skip locals with non-null values;
            // For positional arguments, skip positions up to arguments.Length.
            if (locals[index] != null || (args.ArgNames == null && index < args.Arguments.Length)) {
                continue;
            }
            if (takesVariables && _variableLookup(param.Name, out locals[index])) {
                if (!assigned[index]) {
                    assigned[index] = true;
                    unassignedCount--;
                }
                continue;
            }
            if (param.DefaultValue != null) {
                locals[index] = param.DefaultValue;
                if (!assigned[index]) {
                    assigned[index] = true;
                    unassignedCount--;
                    missingPassThroughNames.Remove(param.Name);
                }
                continue;
            }
            Debug.Assert(locals[index] == null);
            if (param.TemplateDefault != null) {
                deferred.Add(param);
                if (!assigned[index]) {
                    assigned[index] = true;
                    unassignedCount--;
                    missingPassThroughNames.Remove(param.Name);
                }
            }
        }
        // run template defaults
        foreach (var param in deferred) {
            Debug.Assert(param.TemplateDefault != null);
            locals[param.Index] = RunTopLevelTemplateWithTemporaryLocals(param.TemplateDefault, templateInfo, locals);
        }
        // sanity check: unassignedCount cannot go negative
        Debug.Assert(unassignedCount >= 0);
        if (missingPassThroughNames.Count != 0) {
            foreach (var missingPassThroughName in missingPassThroughNames) {
                ErrorListener.RuntimeError(TemplateErrorType.NoSuchAttributePassThrough, null, missingPassThroughName);
            }
        } else if (unassignedCount != 0 && !takesVariables) {
            ErrorListener.RuntimeError(TemplateErrorType.ArgumentCountMismatch, null,
                template.Parameters.Count - unassignedCount, template.Name, template.Parameters.Count);
        }
        return locals;
    }

    private int ExecuteTemplate(
        CompiledTemplate template,
        TemplateGroup definedIn,
        TemplateGroup resolveFrom,
        TextWriter writer,
        AutoIndentWritingController controller,
        object?[] locals,
        int iterationCount
    ) {
        var frame = new ContextFrame(template,
            definedIn,
            resolveFrom,
            locals, _topFrame);
        if (frame.Depth > _maxTemplateDepth) {
            throw new TemplateStackOverflowException(frame.GetEnclosingInstanceStackString());
        }
        _topFrame = frame;
        try {
            return WriteInScope(
                () => new OutputScope(writer, controller, _output),
                () => template.Execute(this, iterationCount));
        } finally {
            _topFrame = _topFrame.Parent!; // sentinel "root" frame is never null
        }
    }

    private static bool EmptyLookup(string name, out object? value) {
        value = null;
        return false;
    }

    private static ModelAdaptorLookupDelegate DefaultAdaptorLookup => BuiltinModelAdaptors.DefaultAdaptors.TryGetValue;

    public sealed class NoIndentWritingController : AutoIndentWritingController {
        public NoIndentWritingController(AutoIndentWritingController? parent = null) :
            base(parent) {
        }
        protected override int Indent(TextWriter _) {
            return 0;
        }
        public override AutoIndentWritingController Clone() => new NoIndentWritingController(this);
    }

    private sealed class ContextFrame {

        public ContextFrame? Parent { get; }

        // how many templates run inside one another here; the root frame runs none
        public int Depth { get; }

        private readonly CompiledTemplate _template;
        private readonly TemplateGroup _definedIn;
        private readonly TemplateGroup _resolveFrom;
        private readonly object?[] _locals;

        public ContextFrame(CompiledTemplate template,
            TemplateGroup definedIn,
            TemplateGroup resolveFrom,
            object?[] locals, ContextFrame? parent) {
            _template = template;
            _definedIn = definedIn;
            _resolveFrom = resolveFrom;
            _locals = locals;
            Parent = parent;
            Depth = parent == null ? 0 : parent.Depth + 1;
        }

        public object? this[int index] => _locals[index];

        private bool TryGetLocal(string name, out object? value) {
            if (_template.TryGetFrameVariableIndex(name, out var index)) {
                value = _locals[index];
                return true;
            }
            value = null;
            return false;
        }

        public bool TryGetValue(string name, bool skipDictionaries, out object? value) {
            var scope = this;
            // first non-null dictionary we find as we travel down the stack
            ITemplateDictionary? dictionary = null;
            do {
                if (scope.TryGetLocal(name, out value)) {
                    return true;
                }
                // dictionaries come from the group where the template is defined first,
                // then from the resolve-from group
                dictionary ??= scope._definedIn.FindTemplateDictionary(name) ??
                    scope._resolveFrom.FindTemplateDictionary(name);
                scope = scope.Parent;
            } while (scope != null);
            if (skipDictionaries) {
                value = null;
                return false;
            }
            value = dictionary;
            return value != null;
        }

        // Names called from the template are resolved from the resolve-from group,
        // and the callee keeps it (polymorphic behavior). There is no fallback on the defined-in group:
        // the resolve-from group is that group, or imports it, so it already reaches every template
        // the defined-in group could find.
        public CompiledTemplateInfo? FindTemplate(string name) => _resolveFrom.FindTemplateInfo(name);

        // The other group that a name with a path leads to from the resolve-from group, if it leads to one
        public TemplateGroup? FindGroupOfPath(string name) =>
            name.Contains('/') ? _resolveFrom.FindGroupOfLookedUpTemplate(name) : null;

        public bool CanUseTemplateOf(TemplateGroup owner, string path, ITemplateErrorListener listener) =>
            owner.AllowsUseFrom(_resolveFrom, path, listener);

        // super.x() is looked up among the imports of the defined-in group,
        // but keeps the resolve-from group of the caller.
        public bool TryGetImportedTemplate(string name, [MaybeNullWhen(returnValue: false)] out CompiledTemplateInfo template) {
            if (_definedIn.TryLookUpImportedTemplate(name, out var res, out var definedIn)) {
                template = new CompiledTemplateInfo(res, definedIn, _resolveFrom);
                return true;
            }
            template = null;
            return false;
        }

        public CompiledTemplateInfo BindSubtemplate(CompiledTemplate subtemplate) =>
            new(subtemplate, _definedIn, _resolveFrom);

        /** If an instance of x is enclosed in a y which is in a z, return
         *  a String of these instance names in order from topmost to lowest;
         *  here that would be "[z y x]".
         */
        public string GetEnclosingInstanceStackString() {
            var names = new string[Depth + 1];
            var p = this;
            var i = Depth;
            while (p != null) {
                names[i--] = p._template.Name;
                p = p.Parent;
            }
            Debug.Assert(i == -1);
            return string.Join(" ", names);
        }

    }

}
