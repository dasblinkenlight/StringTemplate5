# StringTemplate5

A C# implementation of the StringTemplate 4 template language  The project follows ST4's template language, not the C# API of other ports. The current version is in .NET 11, using C# 15.

Decisions about behavior, with their reasons, are in `_Docs_/behavior-decisions.md`; when a decision is made or changed, add or replace its row there.

## Layout

- `StringTemplate5.Abstractions` – the public interfaces (`ITemplateLibraryBuilder`, `ITemplateRenderer`,
  `IRuntimeVariables`, `ITemplateSource`, listeners, messages, options).
- `StringTemplate5` – the implementation. Only `StringTemplate` is public; everything else is internal.
  - `Compiler/` – ANTLR grammars (`Compiler/Parser/*.g4`, generated at build), `TemplateCompiler`
    (builds expression trees that call `TemplateRuntimeContext`), `TemplateGroupReader`, `TemplateReferenceChecker`.
  - `Runtime/` – `TemplateRuntimeContext`, `AutoIndentWritingController`, lookups (`HierarchicalLookup`,
    `TemplateLookupAggregate`), sources, renderer and builders.
- `StringTemplate5.Extensions.DependencyInjection` – `AddStringTemplate` and friends.
- `Test-StringTemplate5` – xUnit v3 tests, many ported from ST4; internals through `InternalsVisibleTo`.

## Build and test

```sh
dotnet build
dotnet test                       # from the root; the runner (Microsoft.Testing.Platform) is set in global.json
dotnet test --coverage --coverage-output-format cobertura --coverage-output coverage.cobertura.xml --results-directory TestResults
reportgenerator -reports:TestResults/coverage.cobertura.xml -targetdir:coveragereport -reporttypes:'Html;JsonSummary' '-filefilters:-*.g.cs;-*/obj/*'
```

Branch coverage stays at 100% (the CI workflow in `.github/workflows/build.yml` enforces it).

## How we work

- One item per step. Each step builds, gets reviewed, passes all tests, keeps coverage at 100%, and is committed by me; do not commit.
- Keep changes to the agreed scope, with no broad rewrites. Keep diffs small: when reorganizing code, keep unchanged lines where they were (e.g. put a method extracted from another where the original was).
- For a bug or a behavior change, write the test first and confirm it fails, then fix.
- An uncovered branch gets a test, or is removed if it cannot be reached. Watch for the compiler's cached delegate for a method group (a hidden null check): convert once into a local, or use `new Delegate(...)`.
- When a fix turns out larger or riskier than expected, stop and lay out the options before going on.

## Code style

- Readable C#: private methods rather than long lambdas inside calls.
- Prefer delegates to interfaces for single-question extension points.
- Conveniences are extension methods over the interface's primitive.
- Prefer swapping a delegate to keeping a state flag, where it reads naturally.
- Records are plain data; code that builds expression trees lives in the compiler's methods.
- Comments are `//`, short, and say why; they describe the behavior, not the history of the change.
- Prefer long descriptive names (`CompositeTemplateErrorListener`, not "Tee").
- Prefer missing a warning over reporting a false positive.

## Behavior worth knowing

- A library is frozen by default: the freeze loads every group, checks references, and stops reading
  the sources. A library that is not frozen reads templates as they are asked for.
- `Build` and the string-returning `Render` throw a `TemplateException` without a listener; `Render`
  into a `TextWriter` always takes a listener, and writes as the templates run.
- Templates called or mapped where they are written run straight into the output, through one shared
  `AutoIndentWritingController`; calls and maps used as values, or with `format`, render to a string.
- Attribute renderers apply to values, not to the text a template writes.
- Only templates handed to a render take parameters from the variables; called templates get their
  arguments or defaults.
- `IRuntimeVariables.Add` throws for a name that has a value already; several values go in a collection.
- A folder wins over a group file of the same name, with a warning.
- Writing a named output from inside text being written to it is an error (`OutputAlreadyOpen`).

## Licensing

ST5's own code is MIT (`LICENSE`); code derived from StringTemplate 4, antlrcs and
Domemtech.StringTemplate4 keeps their BSD licenses (`THIRD-PARTY-NOTICES.txt`). Do not add per-file
license headers.
