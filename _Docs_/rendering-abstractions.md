# Rendering abstractions: refactoring plan

## Goal

Users of the library configure it, find templates and render them through the types in
`StringTemplate5.Abstractions`, without naming the concrete classes of the main project and without
mixing data into templates (as ST4 does). The only concrete type of the main project that users
name is the entry point that creates the builders.

## Design: one abstraction per lifetime

Objects with different lifetimes are obtained and configured through separate calls, and are not
mixed in the abstractions a user sees.

| Object | Lifetime | What a user does with it | Configured with |
| --- | --- | --- | --- |
| Template library | Long-lived, shared | Configures where templates are read from; obtains templates | Sources, freeze |
| Renderer | Long-lived, shared, immutable | Configures how values of different types are rendered | Model adaptors, attribute renderers, culture, newline, line width; no listener |
| Data | One render, or reused across renders | Combines data objects with the variables passed to templates | Built on its own; refers to neither templates nor a renderer |
| Render call | Transient | Renders a template | A template, data, where the output goes, and optionally an error listener |

Nothing forces an order: the library, the renderer and the data are built independently, and meet only
in the render call.

```csharp
var templates = StringTemplate.CreateLibraryBuilder()
    .AddFileSystem("Templates")
    .AddEmbeddedResources<Program>("MyApp.Mail", mountAs: "mail")
    .Build();

var renderer = StringTemplate.CreateRendererBuilder()
    .AddModelAdaptor<Money>(MoneyAdaptor)
    .Build();

var data = StringTemplate.RuntimeVariables().Add("user", user);

renderer.Render(templates.GetRequiredTemplate("mail/welcome"), data, writer, errors);
```

Consequences of the split:

- **The renderer holds no templates.** A template that calls another by its full name needs its library
  at render time, so a template carries a reference to the library it came from. One renderer can
  render templates of several libraries.
- **Calls take their error listeners.** There is one listener interface, as in ST4. `Build` and
  `Render` take one as an optional argument. A call given no listener collects its errors and throws a
  `TemplateException` carrying them, so a user who keeps all defaults cannot miss an error. Passing a
  listener means the caller handles errors itself, and nothing is thrown.
- **What compiling finds goes to the library's listener.** A frozen library compiles everything in
  `Build`, so `Build`'s listener hears every compile error, and a render reports only runtime errors.
  A library that is not frozen keeps the listener passed to `Build`, and reports to it what compiling
  finds later, whichever call makes it compile; the render that cannot find a template that failed to
  compile reports `NoSuchTemplate` to its own listener. A library is frozen unless the user asks
  otherwise. In development, an application that wants to see edited templates without restarting
  builds a library that is not frozen for each request, or again when a file changes: building one
  reads nothing, so it costs next to nothing.
- **The `output` option is checked when it is used.** The freeze belongs to the library, which cannot
  know whether a render will have somewhere to write named outputs, and a template can reach the option
  through a call by a computed name, which no check ahead of time can follow. A render without a
  resolver reports `NoOutputResolver` at each redirect.
- **The simplest use takes three objects.** Conveniences are extensions over the separate interfaces;
  the interfaces are not merged to shorten it.

## Where things stand

Done before this plan:

- The runtime keeps per-render state on two stacks: template frames, and output scopes (writer and
  writing controller, with an owning subtype for named outputs). I/O failures are handled in one place.
- Lookups and groups are typed internally (`ICompiledTemplateLookup`); the runtime does not cast
  public interfaces to internal types.
- `public` marks the templates and dictionaries a group offers to the outside; `Freeze()` loads and
  checks every group, then stops reading the sources. Using a name that is not public is a warning
  before the freeze and an error after it.
- The `output` option redirects an expression to an output found by name through an
  `OutputResolverDelegate`.
- `IFormalParameter` has `Name` and `IsRequired`; `BuiltinModelAdaptors` and `RuntimeVariables`
  moved into the main project.
- The variables bind only the templates the user hands over; templates called from templates get
  explicit arguments or defaults (see stage 0).

What a user cannot do yet: render anything. `TemplateRuntimeContext`, `CompiledTemplateInfo`,
`AutoIndentWritingController`, the compiler and `Freeze()` are internal, so only the tests render.

## Conventions

- A single-question extension point is a delegate, not a one-method interface
  (`ModelAdaptorDelegate`, `AttributeRendererDelegate`, `OutputResolverDelegate`).
- The interface keeps the primitive; conveniences are extension methods over it.
- Each stage leaves coverage at 100%, and ends with a commit.
- Tests keep using internal types through `InternalsVisibleTo` where that is simpler, and move
  to the public path as it appears.

## Stages

### Warm-up commits

Small cleanups that depend on nothing else, one commit each:

- Remove `ITemplateRuntimeContext` (empty, never used).
- Remove `ITemplateLookup.NullLookup` (not used by the library).
- `TemplateNoSuchPropertyException`: pass a message to the base class; drop the unused `obj` argument.

### A. Listener types and the collector

Isolated, with no change in behaviour; it gives the tests their final form before the stages that
change how errors travel.

- Move `ITemplateErrorListener`, `TemplateMessage` and `TemplateErrorType` to Abstractions.
- `CollectingErrorListener`, in Abstractions: `Errors` (compile-time, runtime and I/O errors),
  `Warnings`, and `HasErrors`. A caller who wants the errors and warnings without an exception passes
  one and reads it afterward, so no `Try…` variants are needed.
- `TemplateException`, in Abstractions, with a `Messages` property and a message that names the call
  and the count ("rendering resulted in 2 errors").
- The tests that assert errors and warnings switch to `CollectingErrorListener`, replacing
  `BufferedErrorListener` (19 files; its own commit). The collector keeps `TemplateMessage` objects,
  so the assertions compare their `Message` text.

### B. Listeners of the check and the freeze

Internal; the existing tests drive it. Done.

- The reference checker and the freeze take the listener as an argument, and report to it.
- Groups hold no listener. The public `Find…` methods of lookups and groups report nothing: before a
  freeze they return a name that is not public, and after it they refuse it.
- A lookup keeps the listener it was created with, for what compiling finds; the library's `Build`
  will pass its own (stage 0).
- After a freeze, a render reports errors that come from compiling templates only when it resolves a
  template name dynamically (an indirect call, a name with a path). A dynamic name that leads to a
  template whose file failed to compile reports `NoSuchTemplate`, as the frozen library has no such
  template; the freeze has reported the cause.

### 0. The smallest public path

One library, one renderer and one render call, with defaults for everything and the final shape of
`Render`, so that each later stage adds to a path that works and tests can start using it.

- `StringTemplate.CreateLibraryBuilder()` and `StringTemplate.CreateRendererBuilder()` in the main
  project: the only concrete type users name.
- A library builder with one kind of source, building a library that finds templates:
  `Build(ITemplateErrorListener? errorListener = null)`, which freezes the library. The argument that
  skips the freeze comes in stage 1.
- Extract `IRuntimeVariables` from `RuntimeVariables`, in Abstractions: the lookup of a value by name
  (`TryGetValue`) and the methods that build the data (`Add`, `Remove`), which return the
  interface. The class stays in the main project as its implementation; users get one from
  `StringTemplate.RuntimeVariables()`. The interface replaces `RuntimeVariableLookupDelegate` at the
  render call. `Add` throws for a name that has a value already, and there is no `AddMany` (both
  decided after the plan).
- A renderer builder with no settings yet, building an `ITemplateRenderer`:

  ```csharp
  public interface ITemplateRenderer {
      void Render(ITemplate template, IRuntimeVariables data, TextWriter output,
                  ITemplateErrorListener errorListener,
                  OutputResolverDelegate? outputResolver = null);
  }
  ```

  `Render` returns nothing: the character count the runtime uses internally is of no use to callers.
  The listener comes before the resolver: more calls pass a listener than a resolver.
- Extensions: `Render(template, data, outputResolver = null) : string`, which throws on errors, and
  `Render(template, data, errorListener, outputResolver = null) : string`, which reports them.
- The renderer is immutable and shared; each call creates its own `TemplateRuntimeContext`. Until
  stage 2 a render uses today's defaults: `Environment.NewLine`, the current culture, no line width.
- A template carries the library it came from, which the render uses for full names. A template that
  the library did not create is rejected, so the runtime never receives an `ITemplate` it does not know.
- The data refers to neither templates nor a renderer, so one data object can be rendered with
  several templates, and one template with several data objects.
- Named outputs: the resolver is an argument of the call, next to the writer; the renderer holds
  none. Built-in resolvers come from `StringTemplate`: `FileOutputResolver(path)` writes files under a
  folder, and throws if the folder does not exist or cannot be written to;
  `InMemoryOutputResolver(dictionary)` writes the text of each output into a dictionary the user
  provides, when the writing of the output ends; the first writing of a name in a render replaces what
  the dictionary held, as the file resolver replaces a file. Each render tracks the names it has written, so a repeated name appends. Without a resolver, the redirect reports `NoOutputResolver`, as today.
- One internal helper runs each public call with the caller's listener, or with a new
  `CollectingErrorListener` that it checks when the call is done, throwing a `TemplateException` if
  it has errors. Warnings alone never throw. The throw comes after the call has finished, never from
  inside the listener, so no lock is held and no cache entry is half-filled when it happens. It comes
  with the first public calls that use it, so that it is covered from the start.
- Errors of a render go to the listener passed to `Render`, or are thrown at the end. They are the
  render's runtime errors; for a library that is not frozen, why a template failed to compile goes to
  the library's listener, and the render reports the template it cannot find. A render to a writer that throws has already written its output, complete
  but with the flaws the errors describe. A render to a string that throws loses its output; a caller
  who wants the output despite errors passes a listener.
- The variables bind the templates the user hands over: the rendered template, and templates passed
  in the variables and written as values. Their parameters take values from the variables ahead of
  their defaults. A template called from a template gets only the arguments of the call or its
  defaults, and a missing argument is an error. This is already in place.

### 1. Template library

Where templates are read from, how they are obtained, and the freeze.

- `ITemplateSource`, in Abstractions, extracted from the abstract members of `HierarchicalLookup`:
  `OpenItem(path)` returns a `TextReader`, so the source decides the encoding; `ListFolder(folder)`
  returns a `TemplateSourceFolder` with the paths of the folder's items and subfolders, or null if
  there is no such folder, so that each folder is listed once, and the lookup picks the kinds of items
  it reads; `DescribeItem(path)` names an item in messages. `HierarchicalLookup` wraps any source.
- The paths of a source are `/`-separated and relative to its root, with no leading `/`, on every
  platform; the lookup normalizes its own keys before passing them on.
- Every source can list its items. A source that cannot (a database read by name, say) could be
  supported later by making the listing optional, and refusing to freeze such a source.
- Built-in sources: filesystem, embedded resources, and a new in-memory one (path → text), which also
  gives tests a public path. The in-memory source copies the dictionary, and its root folder always
  exists, so an empty dictionary builds an empty library.
- Library builder: `AddFileSystem(root, mountAs)`, which checks that the folder exists when it is added;
  `AddEmbeddedResources(assembly, root, mountAs)`, with the extension `AddEmbeddedResources<TMarker>`
  that takes the assembly of a type (no `GetCallingAssembly()`); `AddStrings(dictionary, mountAs)`;
  `AddSource(source, mountAs)`, which the others call. Each build makes lookups of its own for the
  sources.
- `Build` assembles the aggregate, so the rule that a lookup must join an aggregate before use
  disappears from the public surface.
- Obtaining templates: the library is what `ITemplateLookup` is today (templates, groups and
  dictionaries by name). The `Find…` methods report nothing. They return null for a name that is
  missing or broken. A name that is not public is returned, with no warning, before a freeze, and
  refused (null) after it. Extension, in Abstractions: `GetRequiredTemplate(path)`, which throws a
  `TemplateException` saying that there is no such template, also for one that a frozen library
  refuses as not public: through `ITemplateLookup`, the two look the same; why a template file failed
  to compile goes to the library's listener.
- The library is frozen when it is built, unless the user asks otherwise:
  `Build(ITemplateErrorListener? errorListener = null, bool freeze = true)`. With a freeze, `Build`
  reports everything the freeze finds; given no listener, it throws if the freeze found errors.
  Without a freeze, `Build` reads nothing; the library keeps the listener for what compiling finds
  later, and a library built with no listener reports it to no one.

### 2. Renderer

How values of different types are rendered, and how the output is laid out.

- Renderer builder: `AddModelAdaptor(type, adaptor)` and `AddAttributeRenderer(type, renderer)`, which
  replace what was added for the type before, with generic extensions, starting from the default model
  adaptors (`BuiltinModelAdaptors.DefaultAdaptors`).
- The date, number and string attribute renderers are not applied by default; a user adds each one
  explicitly: `AddDateRenderer()` (`DateTime`, `DateTimeOffset`), `AddNumberRenderer()` (the numeric
  types of .NET), `AddStringRenderer()`.
- `Build()` gives the renderer copies of both registries, which nothing adds to afterward. A lookup
  still fills a registry's cache, which is a `ConcurrentDictionary`, so a renderer can be shared between
  threads.
- An options class, `TemplateRendererOptions`: culture (null for the thread's), newline, line width.
  `Configure(options => ...)` on the renderer builder; `Build()` copies the options.
- The writing controller is created per render from the options, and is internal: the options are
  the only way to configure the layout.
- The renderer has no error listener and no data of its own (no globals): it only says how values are
  written.

### 3. Public surface cleanup

Once stages 0 to 2 are in, make internal or remove what the builders replace:

- Internal: `TemplateLookupFilesystem`, `TemplateLookupResource`, `HierarchicalLookup`,
  `DirectTemplateLookup`, `TemplateLookupAggregate`, `DefaultTemplateErrorListener`, `Renderer`,
  `BuiltinModelAdaptors` and `RuntimeVariables`. Afterward the only public type of the main project is
  `StringTemplate`.
- Move from Abstractions into the main project, as internal: `TypeRegistry`, and the delegates that
  only the runtime uses, `ModelAdaptorLookupDelegate`, `AttributeRendererLookupDelegate` and
  `RuntimeVariableLookupDelegate`.
- `ITemplateGroup`: keep `FindTemplate` and `FindDictionary`, as `ITemplateLookup` does, and drop
  `TryGetTemplate` and `TryGetDictionary`, which the tests keep as extension methods over `Find…`; stop
  inheriting `ITemplateLookup`, so a group has no `FindGroup` (group names are relative, lookup names are
  paths). No listing of names: nothing asks for one.
- Namespaces: public types move out of `StringTemplate5.Runtime`, which keeps the internals. With every
  public type of the main project internal but `StringTemplate`, which is in `StringTemplate5`, this
  needs nothing more.

### 4. Dependency injection

- A separate project (`StringTemplate5.Extensions.DependencyInjection`), so the core has no
  `Microsoft.Extensions.*` dependency.
- The library and the renderer register as two independent singletons, each built the first time it is
  asked for, through a thin wrapper over its builder: `services.AddTemplateLibrary(builder => ..., freeze)`
  and `services.AddTemplateRenderer(builder => ...)`, and `services.AddStringTemplate(library => ...,
  renderer => ..., freeze)`, which calls both, for the usual case. The extension methods are in the
  `Microsoft.Extensions.DependencyInjection` namespace, as is usual.
- An `ITemplateErrorListener` that writes to `ILogger` (category "StringTemplate5", or nowhere without
  logging), registered with `TryAdd` so it can be replaced. `AddTemplateLibrary` passes it to the
  library's `Build`; render calls take it from the container and pass it themselves.
- A frozen library's build reports to the listener and to a collector; any error makes asking for the
  library throw a `TemplateException`, so a broken library fails at startup. A library that is not
  frozen reports to the listener only.
- Renderer options through `IOptions<TemplateRendererOptions>`, applied first; the callback can change
  them.

## Decisions

Record each decision in the last column when it is made, and update the stage it affects.

| Stage | Question | Decision |
| --- | --- | --- |
| All | How the abstractions are divided. | By lifetime: a template library, a renderer, data, and the render call, each obtained and configured through separate calls (2026-11-16). |
| 0 | What the abstraction for passing data is. | An interface extracted from `RuntimeVariables` (2026-11-16). |
| 0 | What the class with the `Create…Builder` methods is called. | `StringTemplate`: it is a factory of builders, but "StringTemplateFactory" would read as a factory of string templates, and "StringTemplateBuilderFactory" is too long (2026-11-17). |
| 1 | What the library builder's `Build()` returns. | `ITemplateLookup`: it finds templates, groups and dictionaries, which is all a render needs. No interface for the whole library is added, because the freeze is asked for at build time (2026-11-17). |
| B, 0 | Who receives errors. | `Build(listener, freeze)` and `Render(…, listener)` take listeners. What compiling finds goes to `Build`'s listener, which a library that is not frozen keeps for the compiles that happen later; a render's listener gets its runtime errors; the renderer has none; the public `Find…` methods report nothing (2026-11-18). This replaces recording the errors met while reading each source item and replaying them to every call that reaches it (2026-11-17): passing the caller's listener through every lookup cost more than it bought, as it served only libraries that are not frozen. |
| 0, 1 | Whether a library is frozen by default. | Yes: `Build(errorListener, freeze = true)`, so the default path reports everything at `Build` and throws. A library that is not frozen is a choice made for development or for lazy loading, together with a listener; built with none, it reports what compiling finds later to no one (2026-11-19). |
| B | What a render of a frozen library reports about the library. | Nothing about compiling: `Build` has reported it. After a freeze, a render reports errors that come from compiling templates only when resolving a template name dynamically (2026-11-17). |
| B | What a dynamic name that leads to a template whose file failed to compile reports, after a freeze. | `NoSuchTemplate`; `Build` has reported the cause (2026-11-17). |
| B | Whether these errors become compile-time errors. | No: `NoSuchTemplate`, `InvalidTemplateNameSpecifier` and `TemplateNotPublic` stay runtime errors. A dynamic name comes from data or from the application, and the same templates succeed with other names; the freeze already reports static names as compile-time errors, with positions (2026-11-17). |
| A, 0 | What happens when a call is given no listener. | It collects the errors in a `CollectingErrorListener` and throws a `TemplateException` with them when the call is done; warnings alone never throw. `CollectingErrorListener` is public, keeps errors and warnings in separate lists, and is what the tests use (2026-11-17). |
| 1 | What the public `Find…` methods do with a name that is not public, before a freeze. Today they warn and return it; with no listener on a lookup the warning has nowhere to go. Returning null is stricter, but a library then behaves differently as soon as names are marked `public`, frozen or not; returning it silently keeps today's behaviour without the warning. | Return it, with no warning; after a freeze it is refused (2026-11-17). |
| 1 | How the freeze is asked for. | An argument of the build: `Build(bool freeze)`. A built library has no freeze method. If a frozen library ever needs a type of its own, add `BuildFrozen()`; a builder method that switches the freeze on was the other close choice (2026-11-17). |
| 1 | How the caller of `Build(freeze: true)` learns that the freeze found errors. | Given no listener, `Build` throws a `TemplateException`; given one, the caller reads it, for example a `CollectingErrorListener`. No `TryBuild` (2026-11-17). |
| 2 | Whether the date, number and string renderers apply by default or are added with `AddDefaultRenderers()`. | Added explicitly; none applies by default (2026-11-17). |
| 2 | How users add the built-in date, number and string renderers. | One builder method each: `AddDateRenderer()`, `AddNumberRenderer()`, `AddStringRenderer()`, each registering its renderer for the types it handles (2026-11-20). |
| 2 | Whether `ITemplateWritingController` stays public as an extension point or becomes internal. | It becomes internal (2026-11-17), and is later removed (2026-11-26): `AutoIndentWritingController` and its no-indent subclass were its only implementations, and the test that needed another one uses a writer that fails instead. |
| 0 | Which members of `RuntimeVariables` the interface has. Rendering needs only the lookup of a value by name, which alone would be a one-method interface, against the convention; `Add`, `Remove` and `AddMany` build the data. | The extracted `IRuntimeVariables` has the lookup and the methods that build the data (2026-11-17). |
| 0 | Whether `Add` keeps turning a repeated name into a list (ST4 behaviour), and whether `AddMany` stays: records and anonymous types now cover aggregates. | Neither (2026-11-26). `Add` throws `ArgumentException` for a name that has a value already, as `Dictionary.Add` does: several values go in a collection, and turning a value into a list silently hid mistakes. `AddMany` is removed with its `Aggregate` and model adaptor: a record or an anonymous type is checked by the compiler and takes a collection or a projection in one call, and a dictionary covers data whose shape is known only at run time, such as the columns of a CSV file, with any names, which the aggregate spec could not parse. This replaces "both stay for now, and are decided after comparing samples" (2026-11-17). |
| 0 | Whether the variables bind only the top-level template's parameters. Today they also fill unassigned parameters of nested templates, ahead of their defaults. | Only the templates handed over by the user (the rendered template, and templates passed in the variables and written as values) take parameters from the variables, ahead of their defaults; templates called from templates get only explicit arguments or defaults (2026-11-18). This replaces "the variables keep filling unassigned parameters of nested templates" (2026-11-17), which let a variable override a called template's default unnoticed. |
| 2 | Whether a renderer offers values of its own (globals) besides the data of a call. | No: a renderer carries no data of its own (2026-11-17). |
| 0 | How users get an `IRuntimeVariables`. | `StringTemplate.RuntimeVariables()`, so that users name no concrete type of the main project (2026-11-19). |
| 0 | How users get the built-in output resolvers. | `StringTemplate.FileOutputResolver(path)`, which throws if the folder does not exist or cannot be written to, and `StringTemplate.InMemoryOutputResolver(dictionary)`, which writes into a dictionary the user provides (2026-11-19). |
| 0 | Whether the output resolver is given to each render call, set on the renderer, or set on the renderer with a per-call override. | An optional `OutputResolverDelegate` on each render call (2026-11-17). This replaces "one resolver per renderer". |
| 1 | Whether the freeze checks that templates using the `output` option will have a resolver. | No: the check is dropped, with `canWriteOutputs` and `OutputOptionWithoutResolver`. A template can reach the option through a call by a computed name, so a check ahead of time cannot shield a render from the error; a render without a resolver reports `NoOutputResolver` at each redirect (2026-11-19). This replaces "no resolver for a template of a frozen library that is known to need one is an error" (2026-11-17). |
| 0 | In which order `Render` takes its optional arguments. | The error listener before the output resolver: more calls pass a listener than a resolver, so they can pass it without naming it (2026-11-18). |
| All | In which order the stages run. | Warm-up commits first, then the listener groundwork (A, B), so that the public path starts with per-call listeners. `Render` gets its final signature in stage 0, which absorbs the data and render-call stages (2026-11-18). |
| 3 | Which of the duplicate pairs `ITemplateGroup` keeps. | `FindTemplate` and `FindDictionary`, as `ITemplateLookup` does; no listing of template names (2026-11-20). |
| 4 | What happens when a library built through DI has errors. | They are logged, and asking for the library throws a `TemplateException`, so a broken library fails at startup (2026-11-22). |
| 4 | Where the renderer's options come from in DI. | `IOptions<TemplateRendererOptions>` first, then the callback (2026-11-22). |
| 0 | Whether a render into a `TextWriter` can do without a listener. | No: it writes as the templates run, so what it has written cannot be taken back, and the caller decides where errors go. A render without a listener returns a string, which is complete text by nature, and throws a `TemplateException` on errors. Outputs that the `output` option names are written as the templates run either way (2026-11-24). This replaces one `Render` that buffered and threw without a listener, and streamed with one. |
| Streaming | How a render writes its output. | As the templates run. The top-level template writes into the caller's writer, and a template called or mapped where it is written runs into the same writer and writing controller, so the indentation and anchors in effect apply to it directly. Calls and maps used as values, and those with the `format` option, still render into a string first (2026-11-24). This replaces rendering every called template into a string that its caller then wrote again, applying its own indentation. |
| Streaming | How a template that does not preserve indentation, such as a `super.` call, runs in a shared controller. | The controller ignores what is pushed while it runs, and what was pushed before still applies; a clone made inside ignores too (2026-11-24). A template written as text in an indirect position keeps using `NoIndentWritingController`, which indents nothing. |
| Streaming | Whether attribute renderers apply to what a template writes. | No: renderers render values, and the text a called or mapped template writes is not rendered again. The `format` option on a call or map renders that text, as `<(t()); format="cap">` does (2026-11-24). Before, the text was rendered again whenever it was written as a string. |
| Streaming | What happens when a template writes to a named output from inside text that is being written to the same output. | It is an error, `OutputAlreadyOpen`, and the inner write is skipped (2026-11-25). Writing the output from inside itself depends on the resolver and the platform, and before streaming it gave an order that no one chose. Counting how many writes hold the output open, and writing the inner text where it is, was considered; the error leaves that option open. |
| Streaming | Whether a call or map for a named output runs when there is no resolver. | No: `NoOutputResolver` is reported, and the template does not run, so it reports nothing of its own (2026-11-25). |
| Sources | Which of a folder and a group file of the same name (`p/` and `p.stg`) is used. | The folder, and the group file is reported once with the warning `GroupFileHiddenByFolder` (2026-11-25). Only the name next to a folder needs checking, and only when that group file exists: everything under the folder stays visible, so nothing deeper is affected. This reverses ST4, which lets the group file win, as the ported test `TestCantSeeGroupDirIfGroupFileOfSameName` showed; the test is now `TestCantSeeGroupFileIfGroupDirOfSameName`. It replaces a partial precedence: the group file hid the folder's templates, but not its dictionary files, which were attributed to the group file's group, or its subfolders. |
| 4 | Whether the first version supports keyed registrations for separate template sets. | No (2026-11-17). Keyed registrations would let one application register several libraries under different keys and inject one by key; mounting several sources in one library covers the same need. |

## Known rough edges, outside this plan

- Before a freeze, a template file found by its path is compiled twice, so its compile errors are
  reported twice: once on its own, and once with the other files of its folder. Taking it from the
  folder's group instead was tried (2026-11-25) and dropped: a library that is not frozen would then
  read each folder once, and no longer find a file added to a folder it had already read.
- A frozen lookup still takes its lock on reads. Optional, after profiling: it matters only with many
  renders running in parallel on one library, which is not the expected use. The fix has two parts: the
  freeze also caches the templates of group files, which the first lookup after the freeze still caches
  under the write lock, and the lookups then read snapshots without the lock.
- The dead-code warning has no position: compiled templates do not record where they were defined.
