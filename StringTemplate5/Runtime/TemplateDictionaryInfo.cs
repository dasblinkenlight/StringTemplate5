using System;

namespace StringTemplate5.Runtime;

// A dictionary together with the group it belongs to. For a dictionary kept in its own file
// that is the group of its folder, which is read only when it is asked for (hence Lazy<>).
internal sealed record TemplateDictionaryInfo(TemplateDictionary Dictionary, Lazy<TemplateGroup> Group);
