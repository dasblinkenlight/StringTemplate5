# StringTemplate-5 for C#

A C# implementation of [StringTemplate](https://www.stringtemplate.org/), the template engine that
enforces a strict separation between templates and the program that supplies their data: a template
can display the data it is given, but it cannot compute or change anything.

It follows the StringTemplate-4 template language, so existing templates and group files work with
few or no changes. Its API is new and designed for .NET:

- **Templates and data are kept apart.** A template library, a renderer and the data meet only in the call
  that renders a template.
- **Errors can be found ahead of time.** By default, a library reads, compiles and checks all its templates
  when it is built.
- **Templates are compiled into .NET expression trees**, and output is written as the templates run.
- **Template sources are pluggable:** folders, embedded resources and strings are built in.

## Packages

- **StringTemplate5** builds template libraries and renderers.
- **StringTemplate5.Abstractions** holds the interfaces, for code that only renders templates.
- **StringTemplate5.Extensions.DependencyInjection** registers a library and a renderer with
  Microsoft.Extensions.DependencyInjection, and logs what they report.

## Quick start

A template in the file Templates/mail/welcome.st:

```
welcome(user) ::= "Hello, <user.Name>! You have <user.Messages> new messages."
```

Rendering it:

```csharp
using StringTemplate5;

// a library and a renderer are built once and shared
var library = StringTemplate.CreateLibraryBuilder()
    .AddFileSystem("Templates")
    .Build();
var renderer = StringTemplate.CreateRendererBuilder().Build();

var data = StringTemplate.RuntimeVariables().Add("user", new { Name = "Ter", Messages = 3 });
var text = renderer.Render(library.GetRequiredTemplate("mail/welcome"), data);
```

With dependency injection:

```csharp
builder.Services.AddStringTemplate(
    library => library.AddEmbeddedResources<Program>("MyApp.Templates"),
    renderer => renderer.AddDateRenderer());
```

## Documentation

The [README on GitHub](https://github.com/dasblinkenlight/StringTemplate5#readme) covers template sources,
model adaptors, attribute renderers, error handling, named outputs and the differences from StringTemplate-4.

## License

MIT, with the parts derived from StringTemplate 4, antlrcs and Domemtech.StringTemplate4 under their BSD
licenses, which are included in the package.
