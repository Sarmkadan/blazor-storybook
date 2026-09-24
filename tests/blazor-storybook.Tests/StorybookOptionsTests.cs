using BlazorStorybook;

namespace BlazorStorybook.Tests;

public sealed class StorybookOptionsTests
{
    [Fact]
    public void Defaults_AreSane()
    {
        var options = new StorybookOptions();

        Assert.Equal("/storybook", options.BasePath);
        Assert.True(options.HotReload);
        Assert.InRange(options.DiffThreshold, 0, 1);
        Assert.Single(options.Viewports);
        Assert.Equal(Viewport.Desktop, options.Viewports[0]);
    }

    [Fact]
    public void StoryCatalog_RequiresOptions()
    {
        Assert.Throws<ArgumentNullException>(() => new StoryCatalog(null!));
    }
}
