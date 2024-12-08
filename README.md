# StringTemplate-5 for C#

This is a .NET native implementation of [String Template](https://www.stringtemplate.org/).

Unlike the other implementations ([Ken Domino's port](https://github.com/kaby76/Domemtech.StringTemplate4) or
the [original Sam Harwell's port](https://github.com/antlr/antlrcs)), this implementation is not a translation of
Java code to C#.

This library maintains backward compatibility with the syntax of StringTemplate-4, and provides several new features:

- Compatibility with [Microsoft Dependency Injection](https://learn.microsoft.com/en-us/dotnet/core/extensions/dependency-injection)
- Compatibility with [.NET Logging](https://learn.microsoft.com/en-us/dotnet/core/extensions/logging)
- Pluggable management of source discovery, with built-in support for file system and resources
- Pluggable management of output streams, with built-in support for writing to multiple files
- Direct compilation via .NET LINQ expressions 

## Documentation

#TODO:
