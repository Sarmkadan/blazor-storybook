using BlazorStorybook;

namespace BlazorStorybook.Tests;

public sealed class ViewportGuardTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-100)]
    public void Constructor_InvalidWidth_Throws(int width)
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() => new Viewport(width, 600));
        Assert.Equal("Width", ex.ParamName);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-100)]
    public void Constructor_InvalidHeight_Throws(int height)
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() => new Viewport(800, height));
        Assert.Equal("Height", ex.ParamName);
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(-0.5)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void Constructor_InvalidDeviceScaleFactor_Throws(double scaleFactor)
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() => new Viewport(800, 600, scaleFactor));
        Assert.Equal("DeviceScaleFactor", ex.ParamName);
    }

    [Fact]
    public void Constructor_ValidParameters_Succeeds()
    {
        var viewport = new Viewport(1920, 1080, 1.5);

        Assert.Equal(1920, viewport.Width);
        Assert.Equal(1080, viewport.Height);
        Assert.Equal(1.5, viewport.DeviceScaleFactor);
        Assert.True(viewport.IsValid);
    }

    [Fact]
    public void Desktop_IsValid()
    {
        var desktop = Viewport.Desktop;
        Assert.Equal(1280, desktop.Width);
        Assert.Equal(720, desktop.Height);
        Assert.Equal(1.0, desktop.DeviceScaleFactor);
        Assert.True(desktop.IsValid);
    }

    [Fact]
    public void Mobile_IsValid()
    {
        var mobile = Viewport.Mobile;
        Assert.Equal(375, mobile.Width);
        Assert.Equal(812, mobile.Height);
        Assert.Equal(2.0, mobile.DeviceScaleFactor);
        Assert.True(mobile.IsValid);
    }

    [Fact]
    public void Default_IsInvalid()
    {
        var viewport = default(Viewport);
        Assert.False(viewport.IsValid);
    }
}
