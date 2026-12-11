using BlazorStorybook;

namespace BlazorStorybook.Tests;

public sealed class StoryFilterTests
{
    private static readonly FakeStory Primary = new("buttons/primary", "Primary button", typeof(string), "form", "dark");
    private static readonly FakeStory Large = new("buttons/large", "Large button", typeof(int), "form");
    private static readonly FakeStory Card = new("cards/basic", "Basic card", typeof(string));

    private static readonly IStory[] All = [Primary, Large, Card];

    [Fact]
    public void Empty_MatchesEverything()
    {
        Assert.True(StoryFilter.Empty.IsEmpty);
        Assert.Equal(All, StoryFilter.Empty.Apply(All));
        Assert.All(All, story => Assert.True(StoryFilter.Empty.Matches(story)));
    }

    [Fact]
    public void IsEmpty_IgnoresBlankCriteria()
    {
        var filter = new StoryFilter { Text = "  ", Tags = [], IdPrefix = "/", ComponentType = null };

        Assert.True(filter.IsEmpty);
        Assert.Equal(All, filter.Apply(All));
    }

    [Fact]
    public void IsEmpty_FalseWhenAnyCriterionSet()
    {
        Assert.False(new StoryFilter { Text = "x" }.IsEmpty);
        Assert.False(new StoryFilter { Tags = ["form"] }.IsEmpty);
        Assert.False(new StoryFilter { IdPrefix = "buttons" }.IsEmpty);
        Assert.False(new StoryFilter { ComponentType = typeof(string) }.IsEmpty);
    }

    [Fact]
    public void Matches_Null_ThrowsArgumentNullException()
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
    [InlineData("LARGE", "buttons/large")]
    [InlineData("buttons/", "buttons/primary", "buttons/large")]
    public void Text_MatchesIdOrTitle_CaseInsensitive(string text, params string[] expectedIds)
    {
        var result = new StoryFilter { Text = text }.Apply(All).Select(s => s.Id);

        Assert.Equal(expectedIds, result);
    }

    [Fact]
    public void Text_MatchesTitleOnlyAndIdOnly()
    {
        IStory byTitle = new FakeStory("a/one", "Hello there", typeof(string));
        IStory byId = new FakeStory("b/hello-id", "World", typeof(string));
        IStory[] stories = [byTitle, byId];

        Assert.Equal([byTitle, byId], new StoryFilter { Text = "HELLO" }.Apply(stories));
    }

    [Fact]
    public void Tags_RequireAllTags()
    {
        IStory formOnly = new FakeStory("forms/plain", "Plain", typeof(string), "form");

        Assert.False(new StoryFilter { Tags = ["form", "dark"] }.Matches(formOnly));
        Assert.Equal([Primary], new StoryFilter { Tags = ["form", "dark"] }.Apply(All));
        Assert.Equal([Primary, Large], new StoryFilter { Tags = ["FORM"] }.Apply(All));
        Assert.Empty(new StoryFilter { Tags = ["form", "missing"] }.Apply(All));
    }

    [Fact]
    public void IdPrefix_IgnoresTrailingSlashAndCase()
    {
        var filter = new StoryFilter { IdPrefix = "BUTTONS/" };

        Assert.Equal("BUTTONS", filter.IdPrefix);
        Assert.Equal([Primary, Large], filter.Apply(All));
        Assert.Equal([Primary, Large], new StoryFilter { IdPrefix = "buttons" }.Apply(All));
    }

    [Fact]
    public void IdPrefix_TrailingSlashIsNormalizedAway()
    {
        var filter = new StoryFilter { IdPrefix = "Buttons/" };

        Assert.Equal("Buttons", filter.IdPrefix);
    }

    [Fact]
    public void IdPrefix_MatchesWholeSegmentsOnly()
    {
        IStory primary = Story("buttons/primary");
        IStory legacy = Story("buttons-legacy/old");
        IStory set = Story("buttonset/a");
        IStory[] stories = [primary, legacy, set];

        Assert.Equal([primary], new StoryFilter { IdPrefix = "buttons" }.Apply(stories));
    }

    [Fact]
    public void IdPrefix_PartialSegment_DoesNotMatch()
    {
        IStory text = Story("forms/inputs/text");
        IStory inline = Story("forms/inline/x");
        IStory[] stories = [text, inline];

        Assert.Empty(new StoryFilter { IdPrefix = "but" }.Apply(stories));
        Assert.Empty(new StoryFilter { IdPrefix = "forms/in" }.Apply(stories));
    }

    [Fact]
    public void IdPrefix_EqualToStoryId_Matches()
    {
        IStory primary = Story("buttons/primary");
        IStory large = Story("buttons/primary-large");
        IStory[] stories = [primary, large];

        Assert.Equal([primary], new StoryFilter { IdPrefix = "buttons/primary" }.Apply(stories));
    }

    [Fact]
    public void IdPrefix_NestedGroup_Matches()
    {
        IStory text = Story("forms/inputs/text");
        IStory checkbox = Story("forms/inputs/checkbox");
        IStory button = Story("forms/button");
        IStory[] stories = [text, checkbox, button];

        Assert.Equal([text, checkbox], new StoryFilter { IdPrefix = "forms/inputs" }.Apply(stories));
    }

    [Fact]
    public void IdPrefix_IsCaseInsensitive()
    {
        IStory text = Story("forms/inputs/text");
        IStory[] stories = [text, Story("forms/button")];

        Assert.Equal([text], new StoryFilter { IdPrefix = "FORMS/Inputs" }.Apply(stories));
    }

    [Fact]
    public void IdPrefix_RepeatedSlashes_AreCollapsed()
    {
        IStory text = Story("forms/inputs/text");
        var filter = new StoryFilter { IdPrefix = "forms//inputs/" };

        Assert.Equal("forms/inputs", filter.IdPrefix);
        Assert.Equal([text], filter.Apply([text, Story("forms/button")]));
    }

    [Fact]
    public void IdPrefix_OnlySlashesOrWhitespace_MeansNoConstraint()
    {
        var filter = new StoryFilter { IdPrefix = " // " };

        Assert.True(filter.IsEmpty);
        Assert.Equal(All, filter.Apply(All));
    }

    [Fact]
    public void IdPrefix_WorksWithStoryTreeGroupPath()
    {
        IStory[] stories =
        [
            Story("buttons/primary"),
            Story("buttons/large"),
            Story("buttons-legacy/old"),
            Story("cards/basic"),
        ];

        StoryTreeNode group = StoryTree.Build(stories).Flatten().Single(node => node.Path == "buttons");
        IStory[] expected = group.Flatten().Where(node => node.Story is not null).Select(node => node.Story!)
            .OrderBy(story => story.Id, StringComparer.Ordinal).ToArray();
        IStory[] actual = new StoryFilter { IdPrefix = group.Path }.Apply(stories)
            .OrderBy(story => story.Id, StringComparer.Ordinal).ToArray();

        Assert.Equal(expected, actual);
    }

    private static IStory Story(string id) => new Story(id, id, typeof(object));

    [Fact]
    public void ComponentType_ExactMatchOnly()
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

    private sealed class FakeStory : IStory
    {
        public FakeStory(string id, string title, Type componentType, params string[] tags)
        {
            Id = id;
            Title = title;
            ComponentType = componentType;
            Tags = tags;
        }

        public string Id { get; }

        public string Title { get; }

        public Type ComponentType { get; }

        public IReadOnlyDictionary<string, object?> Parameters { get; } = new Dictionary<string, object?>();

        public IReadOnlyCollection<string> Tags { get; }
    }
}
