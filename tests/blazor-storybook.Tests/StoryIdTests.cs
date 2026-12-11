using BlazorStorybook;

namespace BlazorStorybook.Tests;

public sealed class StoryIdTests
{
    [Theory]
    [InlineData(" /Buttons//Primary/ ", "buttons/primary")]
    [InlineData("buttons/primary", "buttons/primary")]
    [InlineData("Buttons", "buttons")]
    [InlineData("a//b///c", "a/b/c")]
    [InlineData("/", "")]
    [InlineData("  / ", "")]
    public void Normalize_TrimsSlashesCollapsesAndLowerCases(string input, string expected)
    {
        Assert.Equal(expected, StoryId.Normalize(input));
    }

    [Fact]
    public void Normalize_Null_ThrowsArgumentException()
    {
        ArgumentException ex = Assert.Throws<ArgumentException>(() => StoryId.Normalize(null!));

        Assert.Equal("id", ex.ParamName);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Normalize_EmptyOrWhitespace_ThrowsArgumentException(string input)
    {
        Assert.Throws<ArgumentException>(() => StoryId.Normalize(input));
    }

    [Theory]
    [InlineData("buttons/primary")]
    [InlineData("a1/b-2_c")]
    [InlineData("single")]
    [InlineData("0")]
    public void IsValid_WellFormedId_ReturnsTrue(string id)
    {
        Assert.True(StoryId.IsValid(id));
    }

    // IsValid normalizes its input first (see StoryId remarks), so these are valid after normalization.
    [Theory]
    [InlineData("Buttons/Primary")]
    [InlineData(" /buttons/primary/ ")]
    [InlineData("buttons//primary")]
    public void IsValid_NonNormalizedId_ReturnsTrueBecauseItIsValidAfterNormalization(string id)
    {
        Assert.True(StoryId.IsValid(id));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("/")]
    [InlineData("buttons/primary with space")]
    [InlineData("buttons/my button")]
    [InlineData("buttons/../primary")]
    [InlineData("..")]
    [InlineData("buttons/..")]
    [InlineData("buttons/-primary")]
    [InlineData("buttons/_primary")]
    [InlineData("buttons/primary.large")]
    [InlineData("buttons/prié")]
    public void IsValid_MalformedId_ReturnsFalse(string? id)
    {
        Assert.False(StoryId.IsValid(id));
    }

    // Non-ASCII characters are rejected before lower-casing; several of these lower-case to ASCII letters
    // (U+212A KELVIN SIGN -> 'k', U+0130 -> 'i' in invariant culture).
    [Theory]
    [InlineData("buttons/Key")]
    [InlineData("İd")]
    [InlineData("café")]
    [InlineData("ａbc")]
    [InlineData("a/б")]
    public void IsValid_NonAsciiCharacters_ReturnsFalse(string id)
    {
        Assert.False(StoryId.IsValid(id));
    }

    [Theory]
    [InlineData("Buttons/Primary")]
    [InlineData("KEY")]
    public void IsValid_AsciiUpperCase_StillTrue(string id)
    {
        Assert.True(StoryId.IsValid(id));
    }

    [Theory]
    [InlineData("a/b/c", 3)]
    [InlineData("buttons", 1)]
    [InlineData("buttons//primary", 2)]
    public void Segments_CountsNormalizedSegments(string id, int expectedCount)
    {
        Assert.Equal(expectedCount, StoryId.Segments(id).Count);
    }

    [Fact]
    public void Segments_ReturnsSegmentsInOrder()
    {
        IReadOnlyList<string> segments = StoryId.Segments(" /Buttons/Primary/Large/ ");

        Assert.Equal(["buttons", "primary", "large"], segments);
    }

    [Fact]
    public void Segments_OnlySlashes_ReturnsEmpty()
    {
        Assert.Empty(StoryId.Segments("/"));
    }

    [Theory]
    [InlineData("a/b/c", "a/b")]
    [InlineData("buttons/primary", "buttons")]
    [InlineData("/Buttons//Primary/Large/", "buttons/primary")]
    public void Parent_ReturnsIdWithoutLastSegment(string id, string expected)
    {
        Assert.Equal(expected, StoryId.Parent(id));
    }

    [Theory]
    [InlineData("a")]
    [InlineData(" /A/ ")]
    public void Parent_TopLevelId_ReturnsNull(string id)
    {
        Assert.Null(StoryId.Parent(id));
    }

    [Theory]
    [InlineData("a/b/c", "c")]
    [InlineData("buttons/primary-large", "primary-large")]
    [InlineData("single", "single")]
    [InlineData("/Buttons/Primary/", "primary")]
    public void Name_ReturnsLastSegment(string id, string expected)
    {
        Assert.Equal(expected, StoryId.Name(id));
    }

    [Theory]
    [InlineData("buttons/primary-large", "Primary large")]
    [InlineData("buttons/primary_large", "Primary large")]
    [InlineData("buttons/primary--large__x", "Primary large x")]
    [InlineData("buttons", "Buttons")]
    public void ToDisplayTitle_ReplacesSeparatorsAndCapitalizes(string id, string expected)
    {
        Assert.Equal(expected, StoryId.ToDisplayTitle(id));
    }
}
