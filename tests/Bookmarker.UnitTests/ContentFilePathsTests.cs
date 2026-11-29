namespace Bookmarker.UnitTests;

// Covers specs/configuration.md, "Relative paths" — how a tab's Files entries are located.
public class ContentFilePathsTests : IDisposable
{
    // <temp>/repo/bookmarks/.bookmarker.test.json is the root config; <temp>/repo/notes sits beside
    // the bookmarks folder so ".." entries have somewhere to go.
    private readonly string _root =
        Path.Combine(Path.GetTempPath(), $"bookmarker-tests-{Guid.NewGuid():N}");

    private readonly string _configDirectory;
    private readonly string _configFile;

    public ContentFilePathsTests()
    {
        _configDirectory = Path.Combine(_root, "repo", "bookmarks");
        _configFile = Path.Combine(_configDirectory, ".bookmarker.test.json");
        Directory.CreateDirectory(_configDirectory);
        Directory.CreateDirectory(Path.Combine(_root, "repo", "notes"));
    }

    public void Dispose()
    {
        if (Directory.Exists(_root)) Directory.Delete(_root, recursive: true);
        GC.SuppressFinalize(this);
    }

    private string Touch(params string[] segments)
    {
        var path = Path.Combine([_root, .. segments]);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, "{}");
        return path;
    }

    [Fact]
    public void Resolve_RelativeEntry_IsResolvedAgainstTheConfigDirectory()
    {
        var resolved = ContentFilePaths.Resolve(".bookmarker.work.json", _configFile);

        Assert.Equal(Path.Combine(_configDirectory, ".bookmarker.work.json"), resolved);
    }

    // The service runs as LocalSystem, whose working directory means nothing to the user — a
    // relative entry must never be anchored there.
    [Fact]
    public void Resolve_RelativeEntry_IgnoresTheWorkingDirectory()
    {
        var original = Environment.CurrentDirectory;
        try
        {
            Environment.CurrentDirectory = _root;

            var resolved = ContentFilePaths.Resolve("a.json", _configFile);

            Assert.Equal(Path.Combine(_configDirectory, "a.json"), resolved);
        }
        finally
        {
            Environment.CurrentDirectory = original;
        }
    }

    [Fact]
    public void Resolve_AbsoluteEntry_IsReturnedUnchanged()
    {
        var absolute = Path.Combine(_root, "elsewhere", ".bookmarker.other.json");

        Assert.Equal(absolute, ContentFilePaths.Resolve(absolute, _configFile));
    }

    [Fact]
    public void Resolve_ParentSegments_ClimbOutOfTheConfigDirectory()
    {
        var resolved = ContentFilePaths.Resolve("../notes/.bookmarks.x.json", _configFile);

        Assert.Equal(Path.Combine(_root, "repo", "notes", ".bookmarks.x.json"), resolved);
    }

    [Fact]
    public void Resolve_CurrentDirectorySegments_AreCollapsed()
    {
        var resolved = ContentFilePaths.Resolve("./sub/./a.json", _configFile);

        Assert.Equal(Path.Combine(_configDirectory, "sub", "a.json"), resolved);
    }

    [Theory]
    [InlineData("sub/a.json")]
    [InlineData(@"sub\a.json")]
    [InlineData(@"sub/deeper\..\a.json")]
    public void Resolve_EitherSeparator_NamesTheSameFile(string configured)
    {
        var resolved = ContentFilePaths.Resolve(configured, _configFile);

        Assert.Equal(Path.Combine(_configDirectory, "sub", "a.json"), resolved);
    }

    [Theory]
    [InlineData(@"..\notes\.bookmarks.x.json")]
    [InlineData("../notes/.bookmarks.x.json")]
    public void Resolve_ParentSegmentsWithEitherSeparator_ReachTheSameFile(string configured)
    {
        var resolved = ContentFilePaths.Resolve(configured, _configFile);

        Assert.Equal(Path.Combine(_root, "repo", "notes", ".bookmarks.x.json"), resolved);
    }

    [Fact]
    public void Resolve_FollowsTheConfigFileThatWasLoaded()
    {
        var otherConfig = Path.Combine(_root, "other", ".bookmarker.json");

        Assert.Equal(Path.Combine(_root, "other", "a.json"), ContentFilePaths.Resolve("a.json", otherConfig));
        Assert.Equal(Path.Combine(_configDirectory, "a.json"), ContentFilePaths.Resolve("a.json", _configFile));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Resolve_BlankEntry_ResolvesToNothing(string configured)
    {
        Assert.Null(ContentFilePaths.Resolve(configured, _configFile));
    }

    [Fact]
    public void ResolveExisting_RelativeFileThatExists_IsReturnedAsItsResolvedPath()
    {
        var file = Touch("repo", "bookmarks", ".bookmarker.work.json");

        var existing = ContentFilePaths.ResolveExisting([".bookmarker.work.json"], _configFile);

        Assert.Equal([file], existing);
    }

    [Fact]
    public void ResolveExisting_RelativeFileThatIsMissing_IsSkippedWithoutError()
    {
        var existing = ContentFilePaths.ResolveExisting([".bookmarker.not-yet.json", "../nowhere/x.json"], _configFile);

        Assert.Empty(existing);
    }

    [Fact]
    public void ResolveExisting_AbsoluteFileThatIsMissing_IsStillSkipped()
    {
        var missing = Path.Combine(_root, "unmounted", "x.json");

        Assert.Empty(ContentFilePaths.ResolveExisting([missing], _configFile));
    }

    [Fact]
    public void ResolveExisting_BlankEntries_AreSkipped()
    {
        Assert.Empty(ContentFilePaths.ResolveExisting(["", "  "], _configFile));
    }

    [Fact]
    public void ResolveExisting_MixedEntries_KeepsTheConfiguredOrderAndDropsTheMissing()
    {
        var relative = Touch("repo", "bookmarks", "a.json");
        var sibling = Touch("repo", "notes", "b.json");
        var absolute = Touch("elsewhere", "c.json");

        var existing = ContentFilePaths.ResolveExisting(
            ["a.json", "missing.json", @"..\notes\b.json", absolute], _configFile);

        Assert.Equal([relative, sibling, absolute], existing);
    }
}
