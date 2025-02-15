namespace StringTemplate5.Compiler;

// Distinguish among <@r()>, <@r>...<@end>,
// and @t.r() ::= "..." defined manually by coder
internal enum RegionType {
    // The region is defined by <@r()>
    Implicit,
    // The region is defined by <@r>...<@end>
    Embedded,
    // The region is defined by @t.r ::= "..."
    Explicit
}
