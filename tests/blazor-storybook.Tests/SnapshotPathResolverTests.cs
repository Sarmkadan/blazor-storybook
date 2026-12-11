using BlazorStorybook;

namespace BlazorStorybook.Tests;

public sealed class SnapshotPathResolverTests
{
    private static SnapshotPathResolver CreateResolver() => new(new StorybookOptions());

    [Fact]
    public void Ctor_NullOptions_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new SnapshotPathResolver(null!));
    }

    [Fact]
    public void GetBaselinePath_UsesStoryIdSegmentsAsDirectories()
    {
        var resolver = CreateResolver();

        string path = resolver.GetBaselinePath("buttons/primary", new Viewport(1280, 720));

        Assert.Equal(Path.Combine("__snapshots__", "buttons", "primary.1280x720@1x.png"), path);
    }

    [Fact]
    public void GetBaselinePath_TopLevelId_HasNoSubDirectory()
    {
        var resolver = CreateResolver();

        string path = resolver.GetBaselinePath("button", Viewport.Desktop);

        Assert.Equal(Path.Combine("__snapshots__", "button.1280x720@1x.png"), path);
    }

    [Fact]
    public void GetDiffPath_UsesDiffOutputDirectory()
    {
        var resolver = CreateResolver();

        string path = resolver.GetDiffPath("buttons/primary", Viewport.Mobile);

        Assert.Equal(Path.Combine("__snapshots__", "__diff__", "buttons", "primary.375x812@2x.png"), path);
    }

    [Fact]
    public void GetBaselinePath_CustomDirectory_IsUsedAsRoot()
    {
        var options = new StorybookOptions { BaselineDirectory = "visual" };
        var resolver = new SnapshotPathResolver(options);

        string path = resolver.GetBaselinePath("cards/info", Viewport.Desktop);

        Assert.Equal(Path.Combine("visual", "cards", "info.1280x720@1x.png"), path);
    }

    public static TheoryData<Viewport, string> ViewportSuffixCases => new()
    {
        { Viewport.Desktop, "1280x720@1x" },
        { Viewport.Mobile, "375x812@2x" },
        { new Viewport(100, 100, 1.5), "100x100@1.5x" },
    };

    [Theory]
    [MemberData(nameof(ViewportSuffixCases))]
    public void GetViewportSuffix_FormatsScaleFactor(Viewport viewport, string expected)
    {
        var resolver = CreateResolver();

        Assert.Equal(expected, resolver.GetViewportSuffix(viewport));
    }

    [Fact]
    public void GetViewportSuffix_InvalidViewport_Throws()
    {
        var resolver = CreateResolver();

        Assert.Throws<ArgumentException>(() => resolver.GetViewportSuffix(default));
    }

    [Fact]
    public void GetBaselinePath_SanitizesInvalidFileNameChars()
    {
        var resolver = CreateResolver();
        char invalid = Path.GetInvalidFileNameChars()[0];

        string path = resolver.GetBaselinePath($"group{invalid}a/name{invalid}b", Viewport.Desktop);

        Assert.Equal(Path.Combine("__snapshots__", "group_a", "name_b.1280x720@1x.png"), path);
    }

    [Theory]
    [InlineData("../escape")]
    [InlineData("a/../b")]
    [InlineData("a/..")]
    public void GetBaselinePath_RejectsParentTraversal(string storyId)
    {
        var resolver = CreateResolver();

        Assert.Throws<ArgumentException>(() => resolver.GetBaselinePath(storyId, Viewport.Desktop));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("///")]
    public void GetBaselinePath_EmptyId_Throws(string storyId)
    {
        var resolver = CreateResolver();

        Assert.Throws<ArgumentException>(() => resolver.GetBaselinePath(storyId, Viewport.Desktop));
    }

    [Fact]
    public void GetBaselinePath_NullId_ThrowsArgumentNull()
    {
        var resolver = CreateResolver();

        Assert.Throws<ArgumentNullException>(() => resolver.GetBaselinePath(null!, Viewport.Desktop));
    }

    private static string ExpectedPath(string root, string relative) =>
        Path.Combine([root, .. relative.Split('/')]);

    [Theory]
    [InlineData("forms/input:focus", "forms/input_focus.1280x720@1x.png")]
    [InlineData("a*b?c", "a_b_c.1280x720@1x.png")]
    [InlineData("q\"<>|", "q____.1280x720@1x.png")]
    [InlineData("tab\tx", "tab_x.1280x720@1x.png")]
    public void GetBaselinePath_ReplacesWindowsInvalidCharsOnEveryPlatform(string storyId, string expected)
    {
        var resolver = CreateResolver();

        string path = resolver.GetBaselinePath(storyId, Viewport.Desktop);

        Assert.Equal(ExpectedPath("__snapshots__", expected), path);
    }

    [Fact]
    public void GetBaselinePath_LowerCasesSegments()
    {
        var resolver = CreateResolver();

        string upper = resolver.GetBaselinePath("Buttons/Primary", Viewport.Desktop);
        string lower = resolver.GetBaselinePath("buttons/primary", Viewport.Desktop);

        Assert.Equal(lower, upper);
        Assert.Equal(ExpectedPath("__snapshots__", "buttons/primary.1280x720@1x.png"), upper);
    }

    [Theory]
    [InlineData("a/.")]
    [InlineData("./a")]
    [InlineData("a/./b")]
    public void GetBaselinePath_DotSegment_Throws(string storyId)
    {
        var resolver = CreateResolver();

        var exception = Assert.Throws<ArgumentException>(() => resolver.GetBaselinePath(storyId, Viewport.Desktop));

        Assert.Equal("storyId", exception.ParamName);
    }

    [Fact]
    public void GetBaselinePath_TrailingDotOrSpaceInSegment_Replaced()
    {
        var resolver = CreateResolver();

        string dot = resolver.GetBaselinePath("group./name", Viewport.Desktop);
        string space = resolver.GetBaselinePath("group /name", Viewport.Desktop);

        Assert.Equal(ExpectedPath("__snapshots__", "group_/name.1280x720@1x.png"), dot);
        Assert.Equal(ExpectedPath("__snapshots__", "group_/name.1280x720@1x.png"), space);
    }

    [Theory]
    [InlineData("con", "_con.1280x720@1x.png")]
    [InlineData("a/NUL/b", "a/_nul/b.1280x720@1x.png")]
    [InlineData("com1", "_com1.1280x720@1x.png")]
    [InlineData("lpt9.final", "_lpt9.final.1280x720@1x.png")]
    [InlineData("console", "console.1280x720@1x.png")]
    [InlineData("com10", "com10.1280x720@1x.png")]
    public void GetBaselinePath_ReservedDeviceNames_ArePrefixed(string storyId, string expected)
    {
        var resolver = CreateResolver();

        string path = resolver.GetBaselinePath(storyId, Viewport.Desktop);

        Assert.Equal(ExpectedPath("__snapshots__", expected), path);
    }

    [Fact]
    public void GetDiffPath_AppliesSameRules()
    {
        var resolver = CreateResolver();

        string path = resolver.GetDiffPath("Forms/input:focus", Viewport.Desktop);

        Assert.Equal(Path.Combine("__snapshots__", "__diff__", "forms", "input_focus.1280x720@1x.png"), path);
    }
}
