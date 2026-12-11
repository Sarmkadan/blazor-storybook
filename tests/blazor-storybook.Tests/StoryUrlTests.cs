using BlazorStorybook;

namespace BlazorStorybook.Tests;

public sealed class StoryUrlTests
{
    private static StoryUrl Create(string basePath = "/storybook")
    {
        return new StoryUrl(new StorybookOptions { BasePath = basePath });
    }

    [Fact]
    public void Constructor_NullOptions_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new StoryUrl(null!));
    }

    [Fact]
    public void ForStory_WithoutViewport_HasNoQuery()
    {
        Assert.Equal("/storybook/story/buttons/primary", Create().ForStory("buttons/primary"));
    }

    [Fact]
    public void ForStory_MobileViewport_IncludesDprQuery()
    {
        string url = Create().ForStory("buttons/primary", new Viewport(375, 812, 2.0));

        Assert.Equal("/storybook/story/buttons/primary?w=375&h=812&dpr=2", url);
    }

    [Fact]
    public void ForStory_UnitScale_OmitsDpr()
    {
        string url = Create().ForStory("buttons/primary", Viewport.Desktop);

        Assert.Equal("/storybook/story/buttons/primary?w=1280&h=720", url);
    }

    [Fact]
    public void ForStory_FractionalScale_UsesInvariantDecimalSeparator()
    {
        string url = Create().ForStory("button", new Viewport(800, 600, 1.5));

        Assert.Equal("/storybook/story/button?w=800&h=600&dpr=1.5", url);
    }

    [Fact]
    public void ForStory_InvalidId_Throws()
    {
        Assert.Throws<ArgumentException>(() => Create().ForStory("buttons/Big Button"));
    }

    [Fact]
    public void ForStory_KelvinSignId_Throws()
    {
        Assert.Throws<ArgumentException>(() => Create().ForStory("buttons/Key"));
    }

    [Fact]
    public void ForStory_NullId_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => Create().ForStory(null!));
    }

    [Fact]
    public void ForStory_InvalidViewport_Throws()
    {
        Assert.Throws<ArgumentException>(() => Create().ForStory("button", default(Viewport)));
    }

    [Theory]
    [InlineData("storybook", "/storybook")]
    [InlineData("/storybook", "/storybook")]
    [InlineData("storybook/", "/storybook")]
    [InlineData("/storybook/", "/storybook")]
    [InlineData("  /storybook  ", "/storybook")]
    [InlineData("/", "/")]
    [InlineData("", "/")]
    public void ForIndex_NormalizesBasePath(string basePath, string expected)
    {
        Assert.Equal(expected, Create(basePath).ForIndex());
    }

    [Theory]
    [InlineData("storybook/")]
    [InlineData("/storybook/")]
    public void ForStory_NormalizedBasePath_ProducesSameUrl(string basePath)
    {
        Assert.Equal("/storybook/story/button", Create(basePath).ForStory("button"));
    }

    [Fact]
    public void ForStory_RootBasePath_HasNoDoubleSlash()
    {
        Assert.Equal("/story/button", Create("/").ForStory("button"));
    }

    [Fact]
    public void TryParse_ForStoryOutput_RoundTrips()
    {
        var storyUrl = Create();
        string url = storyUrl.ForStory("buttons/primary", new Viewport(375, 812, 2.0));

        bool parsed = storyUrl.TryParse(url, out string? storyId, out Viewport? viewport);

        Assert.True(parsed);
        Assert.Equal("buttons/primary", storyId);
        Assert.Equal(new Viewport(375, 812, 2.0), viewport);
    }

    [Fact]
    public void TryParse_NoQuery_ReturnsNullViewport()
    {
        bool parsed = Create().TryParse("/storybook/story/buttons/primary", out string? storyId, out Viewport? viewport);

        Assert.True(parsed);
        Assert.Equal("buttons/primary", storyId);
        Assert.Null(viewport);
    }

    [Fact]
    public void TryParse_TrailingSlash_IsTolerated()
    {
        bool parsed = Create().TryParse("/storybook/story/buttons/primary/?w=1280&h=720", out string? storyId, out Viewport? viewport);

        Assert.True(parsed);
        Assert.Equal("buttons/primary", storyId);
        Assert.Equal(Viewport.Desktop, viewport);
    }

    [Fact]
    public void TryParse_EncodedSegments_AreUnescaped()
    {
        bool parsed = Create().TryParse("/storybook/story/buttons/primary%2Dlarge", out string? storyId, out Viewport? viewport);

        Assert.True(parsed);
        Assert.Equal("buttons/primary-large", storyId);
        Assert.Null(viewport);
    }

    [Fact]
    public void TryParse_MissingDpr_DefaultsToOne()
    {
        bool parsed = Create().TryParse("/storybook/story/button?w=1280&h=720", out _, out Viewport? viewport);

        Assert.True(parsed);
        Assert.Equal(1.0, viewport!.Value.DeviceScaleFactor);
    }

    [Theory]
    [InlineData("/storybook/story/button?w=16385&h=720")]
    [InlineData("/storybook/story/button?w=1280&h=16385")]
    [InlineData("/storybook/story/button?w=2147483647&h=2147483647")]
    [InlineData("/storybook/story/button?w=1280&h=720&dpr=8.01")]
    [InlineData("/storybook/story/button?w=1280&h=720&dpr=0.09")]
    [InlineData("/storybook/story/button?w=1280&h=720&dpr=1e-320")]
    [InlineData("/storybook/story/button?w=1280&h=720&dpr=1e300")]
    public void TryParse_ViewportOutOfBounds_ReturnsFalse(string pathAndQuery)
    {
        bool parsed = Create().TryParse(pathAndQuery, out string? storyId, out Viewport? viewport);

        Assert.False(parsed);
        Assert.Null(storyId);
        Assert.Null(viewport);
    }

    [Fact]
    public void TryParse_ViewportAtMaxDimension_Succeeds()
    {
        bool parsed = Create().TryParse("/storybook/story/button?w=16384&h=16384", out _, out Viewport? viewport);

        Assert.True(parsed);
        Assert.Equal(new Viewport(16384, 16384, 1.0), viewport);
    }

    [Theory]
    [InlineData("8", 8.0)]
    [InlineData("0.1", 0.1)]
    public void TryParse_ScaleAtBounds_Succeeds(string dpr, double expected)
    {
        bool parsed = Create().TryParse($"/storybook/story/button?w=1&h=1&dpr={dpr}", out _, out Viewport? viewport);

        Assert.True(parsed);
        Assert.Equal(expected, viewport!.Value.DeviceScaleFactor);
    }

    [Fact]
    public void ForStory_LargeViewport_StillFormats()
    {
        string url = Create().ForStory("button", new Viewport(20000, 100));

        Assert.EndsWith("?w=20000&h=100", url, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("/storybook")]
    [InlineData("/storybook/")]
    [InlineData("/storybook/story")]
    [InlineData("/storybook/story/")]
    [InlineData("/other/story/button")]
    [InlineData("/storybookx/story/button")]
    [InlineData("/storybook/story/button?w=0&h=720")]
    [InlineData("/storybook/story/button?w=abc&h=720")]
    [InlineData("/storybook/story/button?w=1280")]
    [InlineData("/storybook/story/button?dpr=2")]
    [InlineData("/storybook/story/button?w=1280&h=720&dpr=-1")]
    [InlineData("/storybook/story/button/Bad Id")]
    public void TryParse_InvalidInput_ReturnsFalse(string pathAndQuery)
    {
        bool parsed = Create().TryParse(pathAndQuery, out string? storyId, out Viewport? viewport);

        Assert.False(parsed);
        Assert.Null(storyId);
        Assert.Null(viewport);
    }

    [Fact]
    public void TryParse_PercentEncodedKelvinSign_ReturnsFalse()
    {
        bool parsed = Create().TryParse("/storybook/story/buttons/%E2%84%AAey", out string? storyId, out Viewport? viewport);

        Assert.False(parsed);
        Assert.Null(storyId);
        Assert.Null(viewport);
    }

    [Fact]
    public void TryParse_RootBasePath_ParsesStory()
    {
        bool parsed = Create("/").TryParse("/story/button", out string? storyId, out _);

        Assert.True(parsed);
        Assert.Equal("button", storyId);
    }

    [Fact]
    public void TryParse_NullInput_ReturnsFalse()
    {
        bool parsed = Create().TryParse(null!, out string? storyId, out Viewport? viewport);

        Assert.False(parsed);
        Assert.Null(storyId);
        Assert.Null(viewport);
    }
}
