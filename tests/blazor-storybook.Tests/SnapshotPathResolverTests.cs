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
}
