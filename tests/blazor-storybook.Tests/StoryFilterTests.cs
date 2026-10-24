using BlazorStorybook;

namespace BlazorStorybook.Tests;

public sealed class StoryFilterTests
{
    private static readonly Story Primary = new("buttons/primary", "Primary button", typeof(string), null, ["form", "Dark"]);
    private static readonly Story Large = new("buttons/large", "Large button", typeof(int), null, ["form"]);
    private static readonly Story Card = new("cards/basic", "Basic card", typeof(string), null, null);

    private static readonly IStory[] All = [Primary, Large, Card];

    [Fact]
    public void Empty_IsEmpty_AndMatchesEverything()
    {
        Assert.True(StoryFilter.Empty.IsEmpty);
        Assert.Equal(All, StoryFilter.Empty.Apply(All));
    }

    [Fact]
    public void IsEmpty_IgnoresBlankCriteria()
    {
        var filter = new StoryFilter { Text = "  ", Tags = [], IdPrefix = "/", ComponentType = null };

        Assert.True(filter.IsEmpty);
        Assert.Equal(All, filter.Apply(All));
    }

    [Fact]
    public void Matches_NullStory_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => StoryFilter.Empty.Matches(null!));
    }

    [Fact]
    public void Apply_NullStories_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => StoryFilter.Empty.Apply(null!));
    }

    [Theory]
    [InlineData("PRIMARY", "buttons/primary")]
    [InlineData("large", "buttons/large")]
    [InlineData("buttons/", "buttons/primary", "buttons/large")]
    public void Text_MatchesIdOrTitleIgnoringCase(string text, params string[] expectedIds)
    {
        var result = new StoryFilter { Text = text }.Apply(All).Select(s => s.Id);

        Assert.Equal(expectedIds, result);
    }

    [Fact]
    public void Text_MatchesTitle()
    {
        var result = new StoryFilter { Text = "basic card" }.Apply(All);

        Assert.Equal([Card], result);
    }

    [Fact]
    public void Tags_RequireAllGivenTagsCaseInsensitively()
    {
        Assert.Equal([Primary, Large], new StoryFilter { Tags = ["FORM"] }.Apply(All));
        Assert.Equal([Primary], new StoryFilter { Tags = ["form", "dark"] }.Apply(All));
        Assert.Empty(new StoryFilter { Tags = ["form", "missing"] }.Apply(All));
    }

    [Fact]
    public void IdPrefix_TrailingSlashIsNormalizedAway()
    {
        var filter = new StoryFilter { IdPrefix = "Buttons/" };

        Assert.Equal("Buttons", filter.IdPrefix);
        Assert.Equal([Primary, Large], filter.Apply(All));
    }

    [Fact]
    public void ComponentType_MatchesExactly()
    {
        Assert.Equal([Large], new StoryFilter { ComponentType = typeof(int) }.Apply(All));
        Assert.Empty(new StoryFilter { ComponentType = typeof(object) }.Apply(All));
    }

    [Fact]
    public void Criteria_AreCombinedWithAnd()
    {
        var filter = new StoryFilter { Text = "button", Tags = ["form"], ComponentType = typeof(string) };

        Assert.Equal([Primary], filter.Apply(All));
    }

    [Fact]
    public void Apply_PreservesOrder()
    {
        IStory[] reversed = [Card, Large, Primary];

        Assert.Equal([Large, Primary], new StoryFilter { Tags = ["form"] }.Apply(reversed));
    }
}
