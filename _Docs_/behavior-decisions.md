# Design decisions about behavior

How StringTemplate5 behaves where more than one behavior was reasonable, and why. The shape of the API
(types, methods, arguments) is in the code; this file records what the code does and the reasons for it.
When a decision changes, replace its row.

| Question | Decision |
| --- | --- |
| **Source name resolution** | |
| Which of a folder and a group file of the same name (`p/` and `p.stg`) is used. | The folder is used; the group file is reported as a warning `GroupFileHiddenByFolder`. Only the name next to a folder needs checking, and only when that group file exists: everything under the folder stays visible, so nothing deeper is affected. This is a change from ST4, which lets the group file win. |
| **Data handling** | |
| Which templates take parameters from the variables. | Only the templates provided by the user: the rendered template, and templates passed in the variables to be written as values. They take parameters from the variables ahead of their defaults. Templates called from templates get only explicit arguments or defaults, so a variable cannot override a called template's default unnoticed. |
| What `IRuntimeVariables.Add` does with a name that already has a value. | It throws `ArgumentException`, as `Dictionary.Add` does. Several values should go in as a collection; turning a value into a list (ST4's behavior) silently hides mistakes. |
| How to pass aggregate items with multiple properties. | The properties of an item come from a record or an anonymous type, checked by the compiler, or from a dictionary for data whose shape is known only at run time, such as the columns of a CSV file; aggregate spec of ST4 is not necessary in the C# implementation.|
| Whether a renderer offers values of its own (globals) besides the data passed in a call. | No, a renderer carries no data of its own. |
| How a map with named extra arguments fills the parameters of its template. | The named arguments go to their parameters, and the mapped values fill the parameters not named, in order. |
| **Rendering** | |
| Whether the date, number and string renderers apply by default. | No, renderers are added to the renderer builder explicitly. |
| Whether attribute renderers apply to what a template writes. | No, renderers render values, and the text a called or mapped template writes is not rendered again. The `format` option on a call or map renders that text, as `<(t()); format="cap">` does. |
| How a render writes its output. | As the templates run. The top-level template writes into the caller's writer, and a template called or mapped where it is written runs into the same writer and writing controller, so the indentation and anchors in effect apply to it directly. Calls and maps used as values, and those with the `format` option, render into a string first. |
| How a template that does not preserve indentation, such as a `super.` call, runs in the shared controller. | The controller ignores what is pushed while it runs, and what was pushed before still applies; a clone made inside ignores too. A template written as text in an indirect position uses `NoIndentWritingController`, which indents nothing. |
| Where trailing spaces go when a line wraps. | The spaces at the end of a separator are dropped when the next item wraps, and written when it does not. The indentation after a wrap is written with the next character, so a wrap that nothing follows on its line leaves no indentation. Spaces that come from values or template text are kept. |
| How `true`, `false` and `(conditions)` behave outside a condition. | They are values like any other: they can be passed, listed or written, and are written as `true` and `false`, or by an attribute renderer for `bool`. |
| **Named outputs** | |
| Where the output resolver comes from. | It is given to each render call; the renderer holds none. |
| How the built-in resolvers write. | `FileOutputResolver(path)` writes files under a folder, and throws when it is created if the folder does not exist or cannot be written to. `InMemoryOutputResolver(dictionary)` writes the text of each output into a dictionary the user provides, when the writing of the output ends. The first writing of a name in a render replaces what was there, as a file is replaced; each render tracks the names it has written, so a repeated name appends. |
| Whether a call or map for a named output runs when there is no resolver. | No, `NoOutputResolver` is reported, and the template does not run, so it reports nothing of its own. |
| What happens when a template writes to a named output from inside text that is being written to the same output. | It is an error, `OutputAlreadyOpen`, and the inner write is skipped. Writing an output from inside itself depends on the resolver and the platform. Counting how many writes hold the output open, and writing the inner text where it is, was considered; the error leaves that option open. |
| **Errors** | |
| Who receives errors. | `Build` and `Render` take listeners. What compiling finds goes to `Build`'s listener, which a library that is not frozen keeps for the compiles that happen later; a render's listener gets its runtime errors; the renderer has none; the public `Find…` methods report nothing. Errors are not recorded per source item and replayed to later callers: passing the caller's listener through every lookup would cost more than it buys, as it would serve only libraries that are not frozen. |
| What happens when a call is given no listener. | `Build`, and the `Render` that returns a string, collect the errors in a `CollectingErrorListener` and throw a `TemplateException` with them when the call is done; warnings alone never throw. A `Render` into a `TextWriter` always takes a listener: it writes as the templates run, so what it has written cannot be taken back, and the caller decides where errors go. Outputs that the `output` option names are written as the templates run either way, so a render that throws may have written some of them. |
| Whether `NoSuchTemplate`, `InvalidTemplateNameSpecifier` and `TemplateNotPublic` are compile-time errors. | No, they are runtime errors. A dynamic name comes from data or from the application, and the same templates succeed with other names; the freeze already reports static names as compile-time errors, with positions. |
| What happens when templates nest deeper than the renderer allows. | The render stops, and reports `TemplateStackOverflow` once. The depth depends on the data as well as on the templates (a template recursing over a tree or a list nests as deep as the data), so it is an error of the render, not an exception. The limit is `TemplateRendererOptions.MaxTemplateDepth`, 150 by default and at most 8192, because a real stack overflow ends the process. |
| What happens when a model adaptor or an attribute renderer throws. | The exception is reported as `ErrorRunningTemplate`, with the exception as its cause, whatever its type, and the render goes on. |
| **Freeze** | |
| Whether a library is frozen by default. | Yes, so the default path reports everything at `Build` and throws. A library that is not frozen is a choice made for development or for lazy loading, together with a listener; built with none, it reports what compiling finds later to no one. |
| What a render of a frozen library reports about compiling. | Nothing: `Build` has reported it. After a freeze, a render reports errors that come from compiling templates only when resolving a template name dynamically. |
| What a dynamic name that leads to a template whose file failed to compile reports, after a freeze. | `NoSuchTemplate`; `Build` has reported the cause. |
| What the public `Find…` methods do with a name that is not public. | Before a freeze, they return it, with no warning: returning null would make a library behave differently as soon as names are marked `public`. After a freeze, it is refused. |
| Whether the freeze checks that templates using the `output` option will have a resolver. | No. A template can reach the option through a call by a computed name, so a check ahead of time cannot shield a render from the error; a render without a resolver reports `NoOutputResolver` at each redirect. |
| **Dependency injection** | |
| What happens when a library built through DI has errors. | They are logged, and asking for the library throws a `TemplateException`, so a broken library fails at startup. |
| Where the renderer's options come from in DI. | `IOptions<TemplateRendererOptions>` first, then the callback. |
| Whether DI supports keyed registrations for separate template sets. | No. Mounting several sources in one library covers the same need. |
