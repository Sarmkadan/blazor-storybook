using BlazorStorybook;

namespace BlazorStorybook.Tests;

public sealed class VisualDiffResultGuardTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_InvalidStoryId_Throws(string? storyId)
    {
        var ex = Assert.Throws<ArgumentException>(() =>
            new VisualDiffResult(storyId!, Viewport.Desktop, VisualDiffStatus.Passed, 0.0, null));
        Assert.Equal("StoryId", ex.ParamName);
    }

    [Theory]
    [InlineData(-0.01)]
    [InlineData(1.01)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void Constructor_DiffRatioOutOfRange_Throws(double diffRatio)
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() =>
            new VisualDiffResult("story", Viewport.Desktop, VisualDiffStatus.Failed, diffRatio, null));
        Assert.Equal("DiffRatio", ex.ParamName);
    }

    [Fact]
    public void Constructor_UndefinedStatus_Throws()
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() =>
            new VisualDiffResult("story", Viewport.Desktop, (VisualDiffStatus)99, 0.0, null));
        Assert.Equal("Status", ex.ParamName);
    }

    [Theory]
    [InlineData(0.01)]
    [InlineData(1.0)]
    public void Constructor_NewBaselineWithNonZeroDiffRatio_Throws(double diffRatio)
    {
        var ex = Assert.Throws<ArgumentException>(() =>
            new VisualDiffResult("story", Viewport.Desktop, VisualDiffStatus.NewBaseline, diffRatio, null));
        Assert.Equal("DiffRatio", ex.ParamName);
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(0.5)]
    [InlineData(1.0)]
    public void Constructor_DiffRatioBoundaries_Succeeds(double diffRatio)
    {
        var result = new VisualDiffResult("story", Viewport.Desktop, VisualDiffStatus.Failed, diffRatio, "diff.png");

        Assert.Equal(diffRatio, result.DiffRatio);
    }

    [Fact]
    public void Constructor_ValidParameters_Succeeds()
    {
        var result = new VisualDiffResult("button-primary", Viewport.Desktop, VisualDiffStatus.Passed, 0.0, null);

        Assert.Equal("button-primary", result.StoryId);
        Assert.Equal(Viewport.Desktop, result.Viewport);
        Assert.Equal(VisualDiffStatus.Passed, result.Status);
        Assert.Equal(0.0, result.DiffRatio);
        Assert.Null(result.DiffImagePath);
    }

    [Fact]
    public void Constructor_NewBaselineWithZeroDiffRatio_Succeeds()
    {
        var result = new VisualDiffResult("story", Viewport.Desktop, VisualDiffStatus.NewBaseline, 0.0, null);

        Assert.Equal(VisualDiffStatus.NewBaseline, result.Status);
    }
}
