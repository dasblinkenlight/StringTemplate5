# StringTemplate-5 for C#

A C# implementation of [StringTemplate](https://www.stringtemplate.org/), the template engine that
enforces a strict separation between templates and the program that supplies their data: a template
can display the data it is given, but it cannot compute or change anything.

It follows the StringTemplate-4 template language, so existing templates and group files work with
few or no changes. However, it is not a port of the Java or C# StringTemplate-4 code
([Sam Harwell's port](https://github.com/antlr/antlrcs), [Ken Domino's port](https://github.com/kaby76/Domemtech.StringTemplate4)). Its API is new, designed for .NET, and does
not attempt to preserve source-level compatibility with C# code written for these implementations.

What is different:

- **Templates and data are kept apart.** A template library, a renderer and the data are separate
  objects with lifetimes of their own, which meet only in the call that renders a template; a template
  never holds the data with which it is rendered.
- **Small public API:** Code that only renders templates can depend on the `StringTemplate5.Abstractions`
  package alone.
- **Errors can be found ahead of time.** By default, a library reads and compiles all its templates when
  it is built. The checker verifies that all templates invoked by name, directly or through `super`, exist,
  and can be used from where they are called.
- **Templates are compiled directly into .NET expression trees**, not into a project-specific bytecode.
  Unlike other libraries, StringTemplate-5 does not offer an interpreted mode.
- **Template sources are pluggable**: folders, embedded resources and strings are built in;
  other stores can be added by implementing `ITemplateSource`.
- **Errors go to the call that causes them.** Building and rendering errors are reported either
  to the error listener provided with the call, or by throwing an exception.

Additions to the template language:

- **An optional `public` keyword** marks the templates and dictionaries that a group offers to code outside it.
  In a library checked ahead of time, the other templates can be used only from within the group and the groups
  that import it, and the library warns about the unreachable ones.
- **The `output` option** redirects an expression output to a named stream, such as a file, so one render
  can produce several files.

Some of its behavior differs from StringTemplate-4 in ways that existing templates may notice.
For example, the data passed to a render fills parameters of the template being rendered, but not
those of the templates it calls, which get theirs from the call's arguments or their defaults.

## Quick start

Templates live in files, one template per `.st` file or several in a `.stg` group file. A template's
full name is its path under the folder the library is built from: `Templates/mail/welcome.st` holds
the template `mail/welcome`, and so would a group file `Templates/mail.stg` that defines `welcome`.
A folder and a group file of the same name cannot both be used: the folder wins, and the group file is
reported with a warning.

```
welcome(user) ::= "Hello, <user.Name>! You have <user.Messages> new messages."
```

### Without dependency injection

```csharp
using StringTemplate5;

// a library is built once and shared; by default it reads and checks every template now
var library = StringTemplate.CreateLibraryBuilder()
    .AddFileSystem("Templates") // the files under the Templates folder
    .Build();

// a renderer is built once and shared, too
var renderer = StringTemplate.CreateRendererBuilder().Build();

// the data of one render: a record or an anonymous type, or a dictionary for data
// whose shape is known only at run time; several values go in a collection
var data = StringTemplate.RuntimeVariables().Add("user", new { Name = "Ter", Messages = 3 });

var text = renderer.Render(library.GetRequiredTemplate("mail/welcome"), data);
```

`Build` throws a `TemplateException` if the templates have errors, and so does `Render` if rendering
reports any. To write to a `TextWriter` as the templates run, pass a listener for the errors too:
`renderer.Render(template, data, writer, errors)`.

### With dependency injection

The `StringTemplate5.Extensions.DependencyInjection` package registers the library and the renderer as
singletons, and an `ITemplateErrorListener` that writes to the application's log.

```csharp
builder.Services.AddStringTemplate(
    library => library.AddEmbeddedResources<Program>("MyApp.Templates"), // resources of Program's assembly named MyApp.Templates.*
    renderer => renderer.AddDateRenderer());
```

```csharp
public sealed class WelcomeMail(ITemplateLookup library, ITemplateRenderer renderer) {

    private readonly ITemplate _template = library.GetRequiredTemplate("mail/welcome");

    public string Compose(User user) =>
        renderer.Render(_template, StringTemplate.RuntimeVariables().Add("user", user));

}
```

A library with errors fails when it is first asked for, after its errors have been logged. Renderer
options can also come from configuration: `services.Configure<TemplateRendererOptions>(...)`.

## Extension points

### Where templates come from

A library can combine several sources, each found under a name of its own:

```csharp
var library = StringTemplate.CreateLibraryBuilder()
    .AddFileSystem("Templates")                                    // the files under the Templates folder
    .AddEmbeddedResources<Program>("MyApp.Mail", mountAs: "mail")  // resources of Program's assembly named MyApp.Mail.*
    .AddStrings(new Dictionary<string,string> { ["footer.st"] = "footer() ::= \"--\"" }, mountAs: "extra")
    .AddSource(new DatabaseTemplateSource(connection), mountAs: "db")
    .Build();
```

A source of your own implements `ITemplateSource`, which opens an item by its path, lists a folder,
and names an item in messages:

```csharp
sealed class DatabaseTemplateSource(DbConnection connection) : ITemplateSource {
    public TextReader? OpenItem(string path) => /* the text stored under the path, or null */;
    public TemplateSourceFolder? ListFolder(string folder) => /* the folder's items and subfolders, or null */;
    public string DescribeItem(string path) => $"db:{path}";
}
```

### How properties of objects are read

Templates read public properties and fields of objects as they are. A model adaptor reads the
properties of objects of a type, and of the types derived from it, in any other way:

```csharp
var renderer = StringTemplate.CreateRendererBuilder()
    .AddModelAdaptor<JsonElement>((obj, _, name) =>
        ((JsonElement)obj).TryGetProperty(name, out var value)
            ? value.ToString()
            : throw new TemplateNoSuchPropertyException(name))
    .Build();
```

### How values are written

An attribute renderer writes the values of a type, and gets the `format` option of the expression:

```csharp
var renderer = StringTemplate.CreateRendererBuilder()
    .AddAttributeRenderer<decimal>((value, format, culture) => ((decimal)value).ToString(format ?? "N2", culture))
    .AddDateRenderer()      // built-in renderers of dates, numbers and strings are added one by one
    .Configure(options => {
        options.Culture = CultureInfo.GetCultureInfo("de-CH");
        options.NewLine = "\n";
        options.LineWidth = 100;
    })
    .Build();
```

```
price(amount) ::= "<amount; format=\"C\">"
```

### Where errors go

Given no listener, `Build` and the `Render` that returns a string throw a `TemplateException` whose
`Messages` list the errors. A render that writes to a `TextWriter` always takes a listener, because what it
has written cannot be taken back. A `CollectingErrorListener` keeps errors and warnings, and any other
`ITemplateErrorListener` can send them anywhere:

```csharp
var errors = new CollectingErrorListener();
var text = renderer.Render(template, data, errors);
foreach (var message in errors.Errors) {
    Console.Error.WriteLine(message.Message);
}
```

### Where named outputs go

The `output` option writes an expression to an output found by name, which a render resolves through
an `OutputResolverDelegate`. This template writes a header and a source file for each class:

```
all(classes) ::= "<classes:{c | <header(c); output={<c.Name>.h}><source(c); output={<c.Name>.cpp}>}>"
```

```csharp
renderer.Render(template, data, outputResolver: StringTemplate.FileOutputResolver("out"));

var outputs = new Dictionary<string,string>();
renderer.Render(template, data, outputResolver: StringTemplate.InMemoryOutputResolver(outputs));

// or anything else that opens a writer by name
renderer.Render(template, data, outputResolver: (name, append) => OpenBlob(name, append));
```

A named output is written as its template runs. Writing to an output again later in the same render
adds to it, but writing to it from inside the text that is being written to it is an error, and that
inner write is skipped.

### What the code outside the templates can use

A group that marks templates `public` offers only those to code outside it; a library checked ahead
of time refuses the others, and warns about those that nothing uses:

```
public page(title, body) ::= "<header(title)><body>"
header(title) ::= "== <title> =="
```

## License

StringTemplate5 is licensed under the MIT license (see [LICENSE](LICENSE)). It started from a fork of
[Domemtech.StringTemplate4](https://github.com/kaby76/Domemtech.StringTemplate4) by Ken Domino, a fork of
the C# port in [antlrcs](https://github.com/antlr/antlrcs) by Sam Harwell, of
[StringTemplate 4](https://github.com/antlr/stringtemplate4) by Terence Parr. The parts derived from them
remain under their BSD licenses, reproduced in [THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt).
