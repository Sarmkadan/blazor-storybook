using BlazorStorybook;
using Microsoft.Extensions.Options;

namespace BlazorStorybook.Tests;

public sealed class StorybookOptionsValidatorTests
{
    private readonly StorybookOptionsValidator _validator = new();

    [Fact]
    public void Defaults_Pass()
    {
        var options = new StorybookOptions();
        var result = _validator.Validate(null, options);
        Assert.True(result.Succeeded, result.FailureMessage);
    }

    [Fact]
    public void GetErrors_Defaults_ReturnsEmpty()
    {
        var errors = StorybookOptionsValidator.GetErrors(new StorybookOptions());
        Assert.Empty(errors);
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    public void BasePath_Empty_Fails(string? basePath)
    {
        var options = new StorybookOptions { BasePath = basePath! };
        var result = _validator.Validate(null, options);
        Assert.True(result.Failed);
        Assert.Contains("BasePath must not be empty", result.FailureMessage);
    }

    [Theory]
    [InlineData("storybook")]
    [InlineData("no-slash")]
    public void BasePath_NoLeadingSlash_Fails(string basePath)
    {
        var options = new StorybookOptions { BasePath = basePath };
        var result = _validator.Validate(null, options);
        Assert.True(result.Failed);
        Assert.Contains("BasePath must start with '/'", result.FailureMessage);
    }

    [Theory]
    [InlineData("/story book")]
    [InlineData("/story\tbook")]
    public void BasePath_ContainsWhitespace_Fails(string basePath)
    {
        var options = new StorybookOptions { BasePath = basePath };
        var result = _validator.Validate(null, options);
        Assert.True(result.Failed);
        Assert.Contains("BasePath must not contain whitespace", result.FailureMessage);
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    public void Title_Empty_Fails(string? title)
    {
        var options = new StorybookOptions { Title = title! };
        var result = _validator.Validate(null, options);
        Assert.True(result.Failed);
        Assert.Contains("Title must not be empty", result.FailureMessage);
    }

    [Theory]
    [InlineData(-0.1)]
    [InlineData(1.1)]
    [InlineData(-1.0)]
    [InlineData(2.0)]
    public void DiffThreshold_OutOfRange_Fails(double threshold)
    {
        var options = new StorybookOptions { DiffThreshold = threshold };
        var result = _validator.Validate(null, options);
        Assert.True(result.Failed);
        Assert.Contains("DiffThreshold must be between 0 and 1", result.FailureMessage);
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(0.5)]
    [InlineData(1.0)]
    public void DiffThreshold_InRange_Passes(double threshold)
    {
        var options = new StorybookOptions { DiffThreshold = threshold };
        var errors = StorybookOptionsValidator.GetErrors(options);
        Assert.DoesNotContain(errors, e => e.Contains("DiffThreshold"));
    }

    [Fact]
    public void DiffThreshold_NaN_Fails()
    {
        var options = new StorybookOptions { DiffThreshold = double.NaN };
        var errors = StorybookOptionsValidator.GetErrors(options);
        Assert.Contains(errors, e => e.Contains("DiffThreshold"));
    }

    [Theory]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void DiffThreshold_Infinity_Fails(double threshold)
    {
        var options = new StorybookOptions { DiffThreshold = threshold };
        var errors = StorybookOptionsValidator.GetErrors(options);
        Assert.Contains(errors, e => e.Contains("DiffThreshold"));
    }

    [Theory]
    [InlineData("snap", "snap/")]
    [InlineData("snap", "./snap")]
    [InlineData("a/../snap", "snap")]
    public void BaselineAndDiffOutput_EquivalentPaths_Fail(string baseline, string diff)
    {
        var options = new StorybookOptions { BaselineDirectory = baseline, DiffOutputDirectory = diff };
        var errors = StorybookOptionsValidator.GetErrors(options);
        Assert.Contains("BaselineDirectory and DiffOutputDirectory must not be equal.", errors);
    }

    [Fact]
    public void Baseline_InsideDiffOutput_Fails()
    {
        var options = new StorybookOptions { BaselineDirectory = "out/diff/base", DiffOutputDirectory = "out/diff" };
        var errors = StorybookOptionsValidator.GetErrors(options);
        Assert.Contains("BaselineDirectory must not be inside DiffOutputDirectory.", errors);
    }

    [Fact]
    public void DiffOutput_InsideBaseline_Passes()
    {
        var errors = StorybookOptionsValidator.GetErrors(new StorybookOptions());
        Assert.Empty(errors);
    }

    [Fact]
    public void DiffOutput_InsideBaselineSubdirectory_Passes()
    {
        var options = new StorybookOptions { BaselineDirectory = "snap", DiffOutputDirectory = "snap/diff" };
        var errors = StorybookOptionsValidator.GetErrors(options);
        Assert.Empty(errors);
    }

    [Fact]
    public void Directories_SiblingWithCommonPrefix_Pass()
    {
        var options = new StorybookOptions { BaselineDirectory = "snap", DiffOutputDirectory = "snap-diff" };
        var errors = StorybookOptionsValidator.GetErrors(options);
        Assert.Empty(errors);
    }

    [Fact]
    public void Title_Whitespace_Fails()
    {
        var options = new StorybookOptions { Title = "   " };
        var errors = StorybookOptionsValidator.GetErrors(options);
        Assert.Contains("Title must not be empty.", errors);
    }

    [Theory]
    [InlineData("/sb?x")]
    [InlineData("/sb#x")]
    public void BasePath_QueryOrFragmentChars_Fail(string basePath)
    {
        var options = new StorybookOptions { BasePath = basePath };
        var errors = StorybookOptionsValidator.GetErrors(options);
        Assert.Contains("BasePath must not contain '?' or '#'.", errors);
    }

    [Fact]
    public void BasePath_NonBreakingSpace_Fails()
    {
        var options = new StorybookOptions { BasePath = "/sb x" };
        var errors = StorybookOptionsValidator.GetErrors(options);
        Assert.Contains("BasePath must not contain whitespace.", errors);
    }

    [Fact]
    public void BaselineDirectory_Empty_Fails()
    {
        var options = new StorybookOptions { BaselineDirectory = "" };
        var result = _validator.Validate(null, options);
        Assert.True(result.Failed);
        Assert.Contains("BaselineDirectory must not be empty", result.FailureMessage);
    }

    [Fact]
    public void DiffOutputDirectory_Empty_Fails()
    {
        var options = new StorybookOptions { DiffOutputDirectory = "" };
        var result = _validator.Validate(null, options);
        Assert.True(result.Failed);
        Assert.Contains("DiffOutputDirectory must not be empty", result.FailureMessage);
    }

    [Fact]
    public void BaselineAndDiffOutput_Equal_Fails()
    {
        var options = new StorybookOptions
        {
            BaselineDirectory = "same",
            DiffOutputDirectory = "same"
        };
        var result = _validator.Validate(null, options);
        Assert.True(result.Failed);
        Assert.Contains("BaselineDirectory and DiffOutputDirectory must not be equal", result.FailureMessage);
    }

    [Fact]
    public void Viewports_Empty_Fails()
    {
        var options = new StorybookOptions();
        options.Viewports.Clear();
        var result = _validator.Validate(null, options);
        Assert.True(result.Failed);
        Assert.Contains("Viewports must contain at least one entry", result.FailureMessage);
    }

    [Fact]
    public void Viewports_InvalidDimensions_Fails()
    {
        var options = new StorybookOptions();
        options.Viewports.Clear();
        // Use default(Viewport) which has Width=0, Height=0, DeviceScaleFactor=0
        options.Viewports.Add(default);
        var result = _validator.Validate(null, options);
        Assert.True(result.Failed);
        Assert.Contains("Viewports[0].Width must be greater than 0", result.FailureMessage);
        Assert.Contains("Viewports[0].Height must be greater than 0", result.FailureMessage);
        Assert.Contains("Viewports[0].DeviceScaleFactor must be greater than 0", result.FailureMessage);
    }

    [Fact]
    public void Viewports_ValidEntries_Passes()
    {
        var options = new StorybookOptions();
        // Default already has Desktop viewport
        var errors = StorybookOptionsValidator.GetErrors(options);
        Assert.DoesNotContain(errors, e => e.Contains("Viewports"));
    }

    [Fact]
    public void Multiple_Errors_AreCollected()
    {
        var options = new StorybookOptions
        {
            BasePath = "",
            Title = "",
            DiffThreshold = 5.0,
            BaselineDirectory = "",
            DiffOutputDirectory = ""
        };
        options.Viewports.Clear();
        var errors = StorybookOptionsValidator.GetErrors(options);
        Assert.True(errors.Count >= 5);
    }
}
