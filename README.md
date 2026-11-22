# StringTemplate-5 for C#

A C# implementation of [StringTemplate](https://www.stringtemplate.org/), the template engine that
enforces a strict separation between templates and the program that supplies their data: a template
can display the data it is given, but it cannot compute or change anything.

It follows the StringTemplate-4 template language, so existing templates and group files work with
few or no changes, but it is not a port of the Java or C# StringTemplate-4 code
([Sam Harwell's port](https://github.com/antlr/antlrcs), [Ken Domino's port](https://github.com/kaby76/Domemtech.StringTemplate4)). Its API is new, designed for .NET, and does
attempt to preserve the source-level compatibility with C# code of these implementations.

What is different:

- **Templates and data are kept apart.** A template library, a renderer and the data are separate
  objects with lifetimes of their own, which meet only in the call that renders a template; a template
  never holds the data with witch it is rendered.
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
