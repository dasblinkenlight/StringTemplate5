using StringTemplate5;
using StringTemplate5.Compiler;
using StringTemplate5.Runtime;

namespace Test_StringTemplate5;

public class TestAggregateLookup : AbstractParserTester {

    public TestAggregateLookup(ITestOutputHelper output) : base(output) {
    }

    private TemplateLookupAggregate MakeAggregateLookup(string resourceRoot = "agg") {
        var resLookup = MakeResourceLookup("rs", resourceRoot);
        var fileLookup = MakeFilesystemLookup("fs");
        var lookup = new TemplateLookupAggregate(fileLookup, resLookup);
        return lookup;
    }

    [Fact]
    public void TestLookupFileFromResource() {
        const string templates = "supp() ::= <<from-file>>";
        WriteFile("filefromres.stg", templates);
        var lookup = MakeAggregateLookup();
        var st = lookup.FindTemplate("rs/filefromres/main");
        Assert.NotNull(st);
        const string expected = "from-file";
        var ctx = MakeRuntimeContext();
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestLookupResourceFromFile() {
        const string templates = """
            import "rs/resfromfile.stg"
            main() ::= "<supp()>"
            """;
        WriteFile("filefromres.stg", templates);
        var lookup = MakeAggregateLookup();
        var st = lookup.FindTemplate("fs/filefromres/main");
        Assert.NotNull(st);
        const string expected = "from-resource";
        var ctx = MakeRuntimeContext();
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestLookupDictFromFile() {
        const string templates = """
            var(type,w,name) ::= "<type> <name> = <rs/typeInit.(type)>;"
            """;
        WriteFile("var.st", templates);
        var lookup = MakeAggregateLookup("dict");
        var st = lookup.FindTemplate("fs/var");
        Assert.NotNull(st);
        const string expected = "long y = 0LL;";
        var ctx = MakeRuntimeContext(
            runtimeVars: MakeRuntimeVariables(("w", "L"), ("type", "long"), ("name", "y")));
        var result = Render(st, ctx);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TestImportTemplateFileFromOtherMember() {
        // importing a template file goes through the aggregate, which finds it in another member
        WriteFile(Path.Combine("a", "g.stg"), """
            import "fs2/x.st"
            main() ::= "<x()>"
            """);
        WriteFile(Path.Combine("b", "x.st"), "x() ::= \"from x\"");
        var lookup = new TemplateLookupAggregate(MakeFilesystemLookup("fs1", "a"), MakeFilesystemLookup("fs2", "b"));
        var st = lookup.FindTemplate("fs1/g/main");
        Assert.NotNull(st);
        Assert.Equal("from x", Render(st, MakeRuntimeContext()));
    }

    [Fact]
    public void TestAggregateFindsGroupAndDictionaryOfMembers() {
        WriteFile("g.stg", "a() ::= \"a\"");
        var lookup = MakeAggregateLookup("dict");
        Assert.NotNull(lookup.FindGroup("fs/g"));
        Assert.NotNull(lookup.FindDictionary("rs/typeInit"));
        Assert.Null(lookup.FindDictionary("rs/missing"));
    }

    [Fact]
    public void TestRootTemplateCallsSiblingWithLogicalName() {
        // templates in the root folder of a named lookup belong to its root group,
        // so they can call each other by their short names
        WriteFile("a.st", "a() ::= \"[<b()>]\"");
        WriteFile("b.st", "b() ::= \"root b\"");
        var lookup = MakeFilesystemLookup("fs");
        var st = lookup.FindTemplate("fs/a");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext();
        Assert.Equal("[root b]", Render(st, ctx));
    }

    [Fact]
    public void TestRootTemplateSeesRootDictionaryWithLogicalName() {
        // dictionaries in the root folder of a named lookup belong to its root group
        WriteFile("a.st", "a() ::= \"[<d.k>]\"");
        WriteFile("d.std", "d ::= [\"k\":\"root value\"]");
        var lookup = MakeFilesystemLookup("fs");
        var st = lookup.FindTemplate("fs/a");
        Assert.NotNull(st);
        var ctx = MakeRuntimeContext();
        Assert.Equal("[root value]", Render(st, ctx));
    }

    [Fact]
    public void TestFileLookupRootDoesNotExist() {
        Assert.Throws<ArgumentException>(() => MakeFilesystemLookup("fs", "doesNotExist"));
    }

    [Fact]
    public void TestFileLookupGroupDirectoryDoesNotExist() {
        var lookup = MakeFilesystemLookup("fs");
        Assert.Null(lookup.FindGroup("fs/doesNotExist"));
    }

    [Fact]
    public void TestResourceLookupRootDoesNotExist() {
        Assert.Throws<ArgumentException>(() => MakeResourceLookup("rs", "doesNotExist"));
    }

    [Fact]
    public void TestResourceLookupGroupDirectoryWithNoTemplates() {
        var lookup = MakeResourceLookup("rs");
        Assert.NotNull(lookup.FindGroup("rs/agg"));
    }

    [Fact]
    public void TestResourceLookupEmptyTemplateName() {
        var lookup = MakeResourceLookup("rs");
        Assert.Null(lookup.FindTemplate("rs/"));
    }

    [Fact]
    public void TestResourceLookupEmptyGroupName() {
        var lookup = MakeResourceLookup("rs");
        Assert.Null(lookup.FindGroup("rs/"));
    }

    [Fact]
    public void TestPublicModifierInGroupDirectory() {
        // template and dictionary files of a folder carry the public modifier into the folder's group
        WriteFile(Path.Combine("d1", "a.st"), "public a() ::= \"a\"");
        WriteFile(Path.Combine("d1", "b.st"), "b() ::= \"b\"");
        WriteFile(Path.Combine("d1", "c.std"), "public c ::= [\"k\":\"v\"]");
        WriteFile(Path.Combine("d1", "d.std"), "d ::= [\"k\":\"v\"]");
        var lookup = MakeFilesystemLookup();
        var group = lookup.FindTemplateGroup("d1");
        Assert.NotNull(group);
        Assert.Empty(Errors);
        Assert.True(group.PublicTemplates.SetEquals(["a"]));
        Assert.True(group.PublicDictionaries.SetEquals(["c"]));
        Assert.True(group.TryGetTemplate("b", out _));
        Assert.True(group.TryGetDictionary("d", out _));
        // a public template is still found by its path
        Assert.NotNull(lookup.FindTemplate("d1/a"));
        Assert.NotNull(lookup.FindDictionary("d1/c"));
    }

    [Fact]
    public void TestFileLookupSubgroupNames() {
        WriteFile(Path.Combine("d1", "a.st"), "a() ::= \"a\"");
        WriteFile(Path.Combine("d1", "sub", "b.st"), "b() ::= \"b\"");
        WriteFile(Path.Combine("d2", "c.st"), "c() ::= \"c\"");
        var source = new FileSystemTemplateSource(Root.FullName);
        Assert.Equal(["d1", "d2"], source.ListFolder("")!.Folders.Order());
        Assert.Equal(["d1/sub"], source.ListFolder("d1")!.Folders);
        Assert.Empty(source.ListFolder("d2")!.Folders);
    }

    [Fact]
    public void TestResourceLookupSubgroupNames() {
        var source = new EmbeddedResourceTemplateSource(GetType().Assembly, $"{GetType().Namespace}.TestResources");
        Assert.Equal(["agg", "dict", "dir1", "dir2", "invalid", "nested"], source.ListFolder("")!.Folders.Order());
        Assert.Equal(["nested/sub"], source.ListFolder("nested")!.Folders);
        Assert.Empty(source.ListFolder("nested/sub")!.Folders);
    }

    [Fact]
    public void TestLoadAllGroups() {
        WriteFile("a.st", "a() ::= \"a\"");
        WriteFile("g.stg", "x() ::= \"x\"");
        WriteFile(Path.Combine("d1", "b.st"), "b() ::= \"b\"");
        WriteFile(Path.Combine("d1", "h.stg"), "y() ::= \"y\"");
        WriteFile(Path.Combine("d1", "sub", "c.st"), "c() ::= \"c\"");
        // a folder that only holds another folder is still a group, with nothing in it
        WriteFile(Path.Combine("e", "sub", "d.st"), "d() ::= \"d\"");
        var lookup = MakeFilesystemLookup();
        var groups = lookup.LoadAllGroups();
        Assert.Empty(Errors);
        // the root group, two group files and four folders
        Assert.Equal(7, groups.Count);
        foreach (var name in new[] { "g.stg", "d1", "d1/h.stg", "d1/sub", "e", "e/sub" }) {
            Assert.Contains(lookup.FindTemplateGroup(name), groups);
        }
        Assert.Contains(groups, g => g.TryGetTemplate("a", out _));
    }

    [Fact]
    public void TestLoadAllGroupsWithGroupFileNamedAsFolder() {
        // the folder takes the name, so the group file is not a group of its own
        WriteFile("p.stg", "x() ::= \"x\"");
        WriteFile(Path.Combine("p", "y.st"), "y() ::= \"y\"");
        var lookup = MakeFilesystemLookup();
        var groups = lookup.LoadAllGroups();
        Assert.Equal(2, groups.Count);
        Assert.Contains(lookup.FindTemplateGroup("p"), groups);
        Assert.DoesNotContain(groups, g => g.TryGetTemplate("x", out _));
        Assert.Contains("p.stg", Assert.Single(Warnings));
    }

    [Fact]
    public void TestLoadAllGroupsOfResources() {
        var lookup = MakeResourceLookup();
        var groups = lookup.LoadAllGroups();
        foreach (var name in new[] { "sample.stg", "agg", "agg/resfromfile.stg", "dict", "dir1", "dir2", "nested/sub" }) {
            Assert.Contains(lookup.FindTemplateGroup(name), groups);
        }
        Assert.Contains(groups, g => g.TryGetTemplate("top", out _));
    }

    [Fact]
    public void TestLoadAllGroupsOfAggregate() {
        WriteFile(Path.Combine("a", "x.st"), "x() ::= \"x\"");
        WriteFile(Path.Combine("b", "y.st"), "y() ::= \"y\"");
        var lookup = new TemplateLookupAggregate(MakeFilesystemLookup("fs1", "a"), MakeFilesystemLookup("fs2", "b"));
        var groups = lookup.LoadAllGroups();
        Assert.Equal(2, groups.Count);
        Assert.Contains(groups, g => g.TryGetTemplate("x", out _));
        Assert.Contains(groups, g => g.TryGetTemplate("y", out _));
    }

    [Fact]
    public void TestFrozenLookupDoesNotReadItsSource() {
        WriteFile("a.st", "a() ::= \"[<@r>a<@end>]<d1/b()><g/x()>\"");
        WriteFile("d.std", "d ::= [\"k\":\"root\"]");
        WriteFile("g.stg", "x() ::= \"x\"");
        WriteFile(Path.Combine("d1", "b.st"), "b() ::= \"b\"");
        WriteFile(Path.Combine("d1", "e.std"), "e ::= [\"k\":\"folder\"]");
        var lookup = MakeFilesystemLookup();
        // a folder that is not there is remembered as such
        Assert.Null(lookup.FindGroup("missing"));
        Assert.True(lookup.Freeze(ErrorListener));
        Assert.Empty(Errors);
        // what is added or removed afterward makes no difference
        WriteFile("late.st", "late() ::= \"late\"");
        WriteFile(Path.Combine("late", "c.st"), "c() ::= \"c\"");
        File.Delete(Path.Combine(Root.FullName, "a.st"));
        File.Delete(Path.Combine(Root.FullName, "d.std"));
        Directory.Delete(Path.Combine(Root.FullName, "d1"), recursive: true);
        Assert.Null(lookup.FindTemplate("late"));
        Assert.Null(lookup.FindGroup("late"));
        Assert.Null(lookup.FindDictionary("late"));
        Assert.NotNull(lookup.FindGroup("d1"));
        Assert.NotNull(lookup.FindDictionary("d"));
        Assert.NotNull(lookup.FindDictionary("d1/e"));
        var st = lookup.FindTemplate("a");
        Assert.NotNull(st);
        Assert.Equal("[a]bx", Render(st, MakeRuntimeContext()));
    }

    [Fact]
    public void TestFreezeReportsUnresolvedCall() {
        WriteFile("a.st", "a() ::= \"<missing()>\"");
        var lookup = MakeFilesystemLookup();
        Assert.False(lookup.Freeze(ErrorListener));
        var error = Assert.Single(Errors);
        Assert.EndsWith("no such template: missing", error);
    }

    [Fact]
    public void TestFreezeReportsFileThatDoesNotCompile() {
        WriteFile("a.st", "a() ::= \"a\"");
        WriteFile("b.st", "b( ::= \"b\"");
        var lookup = MakeFilesystemLookup();
        Assert.False(lookup.Freeze(ErrorListener));
        Assert.NotEmpty(Errors);
        Assert.NotNull(lookup.FindTemplate("a"));
        Assert.Null(lookup.FindTemplate("b"));
    }

    [Fact]
    public void TestFreezeReportsTemplateWithMismatchedName() {
        WriteFile("a.st", "a() ::= \"a\"");
        WriteFile("invalid.st", "somethingOtherThanInvalid() ::= \"x\"");
        var lookup = MakeFilesystemLookup();
        Assert.False(lookup.Freeze(ErrorListener));
        var error = Assert.Single(Errors);
        Assert.EndsWith("must contain template with matching name; got: somethingOtherThanInvalid", error);
        Assert.Null(lookup.FindTemplate("invalid"));
    }

    [Fact]
    public void TestTemplateWithMismatchedNameIsReportedOnce() {
        // the lookup by name reports the file, and reading its folder for the template next to it does not again
        WriteFile("a.st", "a() ::= \"a\"");
        WriteFile("invalid.st", "somethingOtherThanInvalid() ::= \"x\"");
        var lookup = MakeFilesystemLookup();
        Assert.Null(lookup.FindTemplate("invalid"));
        Assert.NotNull(lookup.FindTemplate("a"));
        var error = Assert.Single(Errors);
        Assert.EndsWith("must contain template with matching name; got: somethingOtherThanInvalid", error);
    }

    [Fact]
    public void TestFreezeAggregate() {
        // x is called across the member lookups; the call to missing fails in the second one
        WriteFile(Path.Combine("a", "x.st"), "x() ::= \"x\"");
        WriteFile(Path.Combine("b", "y.st"), "y() ::= \"<fs1/x()><missing()>\"");
        var lookup = new TemplateLookupAggregate(MakeFilesystemLookup("fs1", "a"), MakeFilesystemLookup("fs2", "b"));
        Assert.False(lookup.Freeze(ErrorListener));
        var error = Assert.Single(Errors);
        Assert.EndsWith("no such template: missing", error);
        // both members are frozen
        WriteFile(Path.Combine("a", "late.st"), "late() ::= \"late\"");
        WriteFile(Path.Combine("b", "late.st"), "late() ::= \"late\"");
        Assert.Null(lookup.FindTemplate("fs1/late"));
        Assert.Null(lookup.FindTemplate("fs2/late"));
        Assert.NotNull(lookup.FindTemplate("fs1/x"));
    }

    [Fact]
    public void TestFreezeAggregateWithFileThatDoesNotCompile() {
        WriteFile(Path.Combine("a", "x.st"), "x( ::= \"x\"");
        WriteFile(Path.Combine("b", "y.st"), "y() ::= \"y\"");
        var lookup = new TemplateLookupAggregate(MakeFilesystemLookup("fs1", "a"), MakeFilesystemLookup("fs2", "b"));
        Assert.False(lookup.Freeze(ErrorListener));
        Assert.NotEmpty(Errors);
        Assert.NotNull(lookup.FindTemplate("fs2/y"));
    }

    [Fact]
    public void TestErrorCountingListener() {
        var listener = new ErrorCountingListener(new CollectingErrorListener());
        var msg = new GenericTemplateMessage(TemplateErrorType.WriteIoError, null, []);
        listener.CompileTimeError(msg);
        listener.RuntimeError(msg);
        listener.IOError(msg);
        listener.Warning(msg);
        Assert.Equal(3, listener.ErrorCount);
    }

    [Fact]
    public void TestDictionaryInGroupDirectory() {
        // dictionaries in a group folder are stored under their short names
        WriteFile(Path.Combine("d1", "a.st"), "a() ::= \"[<d.k>]\"");
        WriteFile(Path.Combine("d1", "d.std"), "d ::= [\"k\":\"group value\"]");
        var lookup = MakeFilesystemLookup();
        var group = lookup.FindGroup("d1");
        Assert.NotNull(group);
        Assert.True(group.TryGetDictionary("d", out _));
        Assert.True(group.TryGetTemplate("a", out var st));
        var ctx = MakeRuntimeContext();
        Assert.Equal("[group value]", Render(st, ctx));
    }

    // A folder next to a group file of the same name wins: the group file is hidden, with a warning
    private void WriteFolderNextToGroupFile() {
        WriteFile("p.stg", "x() ::= \"group x\"\ng() ::= \"group g\"");
        WriteFile(Path.Combine("p", "x.st"), "public x() ::= \"folder x\"");
        WriteFile(Path.Combine("p", "d.std"), "public d ::= [\"k\":\"folder d\"]");
    }

    [Fact]
    public void TestFolderHidesGroupFileOfTheSameName() {
        WriteFolderNextToGroupFile();
        var lookup = MakeFilesystemLookup();
        var x = lookup.FindTemplate("p/x");
        Assert.NotNull(x);
        Assert.Equal("folder x", Render(x, MakeRuntimeContext()));
        Assert.Null(lookup.FindTemplate("p/g"));
        // a dictionary file of the folder belongs to the folder's group
        var d = lookup.FindDictionaryInfo("p/d");
        Assert.NotNull(d);
        Assert.Same(lookup.FindTemplateGroup("p"), d.Group.Value);
        // the group file is reported once, however many lookups find it hidden
        Assert.Contains("p.stg", Assert.Single(Warnings));
    }

    [Fact]
    public void TestFolderHidesGroupFileOfTheSameNameInFrozenLookup() {
        WriteFolderNextToGroupFile();
        var lookup = MakeFilesystemLookup();
        Assert.True(lookup.Freeze(ErrorListener));
        var x = lookup.FindTemplate("p/x");
        Assert.NotNull(x);
        Assert.Equal("folder x", Render(x, MakeRuntimeContext()));
        Assert.Null(lookup.FindTemplate("p/g"));
        Assert.Contains("p.stg", Assert.Single(Warnings));
    }

    [Fact]
    public void TestDictionaryLookupIsCached() {
        WriteFile("d.std", "d ::= [\"k\":\"v\"]");
        var lookup = MakeFilesystemLookup();
        var first = lookup.FindDictionary("d");
        Assert.NotNull(first);
        Assert.Same(first, lookup.FindDictionary("d"));
    }

    [Fact]
    public void TestGroupDictionaryFallsBackOnRootLookup() {
        // a group asked for a dictionary it does not hold falls back on the lookup it came from
        WriteFile(Path.Combine("d1", "a.st"), "a() ::= \"a\"");
        WriteFile("d.std", "d ::= [\"k\":\"root value\"]");
        var lookup = MakeFilesystemLookup();
        var group = lookup.FindGroup("d1");
        Assert.NotNull(group);
        Assert.True(group.TryGetDictionary("d", out var dict));
        Assert.Equal("root value", dict.GetValueOrDefault("k", "k"));
    }

    [Fact]
    public void TestResourceLookupGroupDirectoryDoesNotExist() {
        var lookup = MakeResourceLookup("rs");
        Assert.Null(lookup.FindGroup("rs/doesNotExist"));
    }

    [Fact]
    public void TestGroupFindsSubfolderTemplateWithLogicalName() {
        // a group from a named lookup finds templates in its subfolders by relative name
        WriteFile(Path.Combine("d1", "a.st"), "a() ::= \"a\"");
        WriteFile(Path.Combine("d1", "sub", "b.st"), "b() ::= \"sub b\"");
        var lookup = MakeFilesystemLookup("fs");
        var group = lookup.FindGroup("fs/d1");
        Assert.NotNull(group);
        Assert.True(group.TryGetTemplate("sub/b", out var st));
        Assert.Equal("sub b", Render(st, MakeRuntimeContext()));
    }

    [Fact]
    public void TestGroupFindsGroupFileTemplateWithLogicalName() {
        // a group from a named lookup finds templates in group files inside its folder
        WriteFile(Path.Combine("d1", "a.st"), "a() ::= \"a\"");
        WriteFile(Path.Combine("d1", "g.stg"), "c() ::= \"group file c\"\n");
        var lookup = MakeFilesystemLookup("fs");
        var group = lookup.FindGroup("fs/d1");
        Assert.NotNull(group);
        Assert.True(group.TryGetTemplate("g/c", out var st));
        Assert.Equal("group file c", Render(st, MakeRuntimeContext()));
    }

    [Fact]
    public void TestStandaloneTemplateInSubfolderCallsSibling() {
        // a standalone template resolves the names it calls from its own folder, not from the root
        WriteFile("y.st", "y() ::= \"root y\"");
        WriteFile(Path.Combine("sub", "x.st"), "x() ::= \"[<y()>]\"");
        WriteFile(Path.Combine("sub", "y.st"), "y() ::= \"sub y\"");
        var lookup = MakeFilesystemLookup();
        var st = lookup.FindTemplate("sub/x");
        Assert.NotNull(st);
        Assert.Equal("[sub y]", Render(st, MakeRuntimeContext()));
    }

    [Fact]
    public void TestGroupFileSharedBetweenFindGroupAndFindTemplate() {
        // a group file is loaded once, whether it is reached as a group or through a template name,
        // so templates imported into the group are visible to templates found by their full names
        WriteFile("g.stg", "a() ::= \"[<b()>]\"\n");
        WriteFile(Path.Combine("other", "b.st"), "b() ::= \"other b\"");
        var lookup = MakeFilesystemLookup();
        var group = lookup.FindGroup("g");
        Assert.NotNull(group);
        var other = lookup.FindGroup("other");
        Assert.NotNull(other);
        group.ImportTemplates(other);
        var st = lookup.FindTemplate("g/a");
        Assert.NotNull(st);
        Assert.Equal("[other b]", Render(st, MakeRuntimeContext()));
    }

    // The files under a folder, through a source that other sources can change
    private class FileSystemSourceWrapper(string root) : ITemplateSource {
        private readonly FileSystemTemplateSource _source = new(root);
        public virtual TextReader? OpenItem(string path) => _source.OpenItem(path);
        public TemplateSourceFolder? ListFolder(string folder) => _source.ListFolder(folder);
        public string DescribeItem(string path) => _source.DescribeItem(path);
    }

    // Holds each thread at a barrier when it opens the given item, so that every thread
    // misses the cache before any of them writes to it
    private sealed class BarrierSource(string root, string itemPath, Barrier barrier) : FileSystemSourceWrapper(root) {
        public override TextReader? OpenItem(string path) {
            if (path == itemPath) {
                barrier.SignalAndWait(TimeSpan.FromSeconds(10));
            }
            return base.OpenItem(path);
        }
    }

    private static HierarchicalLookup BarrierLookup(string root, string itemPath, Barrier barrier) =>
        new(new BarrierSource(root, itemPath, barrier), "", new CollectingErrorListener());

    [Fact]
    public async Task TestConcurrentFirstFindGroupReturnsCachedInstance() {
        WriteFile("g.stg", "a() ::= \"a\"\n");
        using var barrier = new Barrier(2);
        var lookup = BarrierLookup(Root.FullName, "g.stg", barrier);
        var results = await Task.WhenAll(
            Task.Run(() => lookup.FindGroup("g")),
            Task.Run(() => lookup.FindGroup("g")));
        Assert.NotNull(results[0]);
        Assert.Same(results[0], results[1]);
    }

    [Fact]
    public async Task TestConcurrentFirstFindTemplateReturnsCachedInstance() {
        WriteFile("g.stg", "a() ::= \"a\"\n");
        using var barrier = new Barrier(2);
        var lookup = BarrierLookup(Root.FullName, "g.stg", barrier);
        var results = await Task.WhenAll(
            Task.Run(() => lookup.FindTemplate("g/a")),
            Task.Run(() => lookup.FindTemplate("g/a")));
        Assert.NotNull(results[0]);
        Assert.Same(results[0], results[1]);
        // the template is bound to the one cached instance of its group file
        var templateInfo = Assert.IsType<CompiledTemplateInfo>(results[0]);
        Assert.Same(lookup.FindGroup("g"), templateInfo.DefinedIn);
    }

    [Fact]
    public void TestMemberLookupResolvesImportsThroughAggregate() {
        // a member lookup reached directly resolves imports through its aggregate
        WriteFile("filefromres.stg", "import \"rs/resfromfile.stg\"\nmain() ::= \"<supp()>\"\n");
        var fileLookup = MakeFilesystemLookup("fs");
        _ = new TemplateLookupAggregate(fileLookup, MakeResourceLookup("rs", "agg"));
        var st = fileLookup.FindTemplate("fs/filefromres/main");
        Assert.NotNull(st);
        Assert.Equal("from-resource", Render(st, MakeRuntimeContext()));
    }

    [Fact]
    public void TestMemberLookupDoesNotChangeAggregateResults() {
        // reaching a member directly first does not change what the aggregate hands out later
        WriteFile("filefromres.stg", "import \"rs/resfromfile.stg\"\nmain() ::= \"<supp()>\"\n");
        var fileLookup = MakeFilesystemLookup("fs");
        var lookup = new TemplateLookupAggregate(fileLookup, MakeResourceLookup("rs", "agg"));
        var direct = fileLookup.FindTemplate("fs/filefromres/main");
        var st = lookup.FindTemplate("fs/filefromres/main");
        Assert.NotNull(st);
        Assert.Same(direct, st);
        Assert.Equal("from-resource", Render(st, MakeRuntimeContext()));
    }

    [Fact]
    public void TestMemberLookupGroupFallsBackOnAggregateForDictionaries() {
        // groups from a member lookup find fully qualified dictionaries of other members
        WriteFile(Path.Combine("d1", "a.st"), "a() ::= \"a\"");
        var fileLookup = MakeFilesystemLookup("fs");
        _ = new TemplateLookupAggregate(fileLookup, MakeResourceLookup("rs", "dict"));
        var group = fileLookup.FindGroup("fs/d1");
        Assert.NotNull(group);
        Assert.True(group.TryGetDictionary("rs/typeInit", out _));
    }

    [Fact]
    public void TestLookupCannotJoinTwoAggregates() {
        var fileLookup = MakeFilesystemLookup("fs");
        _ = new TemplateLookupAggregate(fileLookup);
        Assert.Throws<InvalidOperationException>(() => new TemplateLookupAggregate(fileLookup));
    }

    [Fact]
    public void TestUsedLookupCannotJoinAggregate() {
        // results handed out before joining would be bound to the lookup instead of the aggregate
        var fileLookup = MakeFilesystemLookup("fs");
        Assert.Null(fileLookup.FindTemplate("fs/missing"));
        Assert.Throws<InvalidOperationException>(() => new TemplateLookupAggregate(fileLookup));
    }

    [Fact]
    public async Task TestConcurrentFirstFindDictionaryReturnsCachedInstance() {
        WriteFile("d.std", "d ::= [\"k\":\"v\"]");
        using var barrier = new Barrier(2);
        var lookup = BarrierLookup(Root.FullName, "d.std", barrier);
        var results = await Task.WhenAll(
            Task.Run(() => lookup.FindDictionary("d")),
            Task.Run(() => lookup.FindDictionary("d")));
        Assert.NotNull(results[0]);
        Assert.Same(results[0], results[1]);
    }

    [Fact]
    public void TestFindDictionaryWithLogicalNameOnly() {
        var lookup = MakeFilesystemLookup("fs");
        Assert.Null(lookup.FindDictionary("fs/"));
    }

    // Behaves as if the given files were deleted after their folder had been listed
    private sealed class VanishingSource(string root, params string[] vanishedPaths) : FileSystemSourceWrapper(root) {
        public override TextReader? OpenItem(string path) =>
            vanishedPaths.Contains(path) ? null : base.OpenItem(path);
    }

    [Fact]
    public void TestGroupDirectorySkipsFilesThatVanish() {
        // a file listed in a group folder but gone when it is opened is skipped; the rest of the group loads
        WriteFile(Path.Combine("d1", "a.st"), "a() ::= \"a\"");
        WriteFile(Path.Combine("d1", "b.st"), "b() ::= \"b\"");
        WriteFile(Path.Combine("d1", "d.std"), "d ::= [\"k\":\"v\"]");
        var lookup = new HierarchicalLookup(
            new VanishingSource(Root.FullName, "d1/b.st", "d1/d.std"), "", new CollectingErrorListener());
        var group = lookup.FindGroup("d1");
        Assert.NotNull(group);
        Assert.True(group.TryGetTemplate("a", out _));
        Assert.False(group.TryGetTemplate("b", out _));
        Assert.False(group.TryGetDictionary("d", out _));
    }

}
