using BlazorStorybook;

namespace BlazorStorybook.Tests;

public sealed class StoryBuilderTests
{
    [Theory]
    [InlineData("buttons/primary-large", "Primary large")]
    [InlineData("buttons/primary--large", "Primary large")]
    [InlineData("Buttons/Primary_Large", "Primary large")]
    [InlineData("card", "Card")]
    public void Build_DerivesTitleFromLastSegment(string id, string expected)
    {
        IStory story = StoryBuilder.For<object>(id).Build();

        Assert.Equal(expected, story.Title);
    }

    [Fact]
    public void Build_SeparatorOnlySegment_FallsBackToId()
    {
        IStory story = StoryBuilder.For<object>("buttons/---").Build();

        Assert.Equal("buttons/---", story.Title);
    }

    [Fact]
    public void Build_ExplicitTitle_Wins()
    {
        IStory story = StoryBuilder.For<object>("buttons/primary-large")
            .WithTitle("Big Primary")
            .Build();

        Assert.Equal("Big Primary", story.Title);
    }

    [Fact]
    public void Build_BlankExplicitTitle_IsDerived()
    {
        IStory story = StoryBuilder.For<object>("buttons/primary-large")
            .WithTitle("  ")
            .Build();

        Assert.Equal("Primary large", story.Title);
    }

    [Theory]
    [InlineData("")]
    [InlineData("//")]
    public void Build_EmptyOrSlashOnlyId_ThrowsInvalidOperation(string id)
    {
        StoryBuilder builder = StoryBuilder.For<object>(id);

        Assert.Throws<InvalidOperationException>(() => builder.Build());
    }

    [Fact]
    public void For_NullId_ThrowsArgumentNull()
    {
        Assert.Throws<ArgumentNullException>(() => StoryBuilder.For<object>(null!));
    }

    [Fact]
    public void WithParameter_LastValueWins()
    {
        IStory story = StoryBuilder.For<object>("buttons/primary")
            .WithParameter("label", "first")
            .WithParameter("label", "second")
            .Build();

        Assert.Equal("second", story.Parameters["label"]);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void WithParameter_BlankName_Throws(string name)
    {
        StoryBuilder builder = StoryBuilder.For<object>("buttons/primary");

        Assert.Throws<ArgumentException>(() => builder.WithParameter(name, 1));
    }

    [Fact]
    public void WithParameters_CopiesAll()
    {
        KeyValuePair<string, object?>[] parameters =
        [
            new("label", "Save"),
            new("disabled", true),
        ];

        IStory story = StoryBuilder.For<object>("buttons/primary")
            .WithParameters(parameters)
            .Build();

        Assert.Equal(2, story.Parameters.Count);
        Assert.Equal("Save", story.Parameters["label"]);
        Assert.Equal(true, story.Parameters["disabled"]);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void WithTag_Blank_ThrowsArgumentException(string tag)
    {
        StoryBuilder builder = StoryBuilder.For<object>("buttons/primary");

        Assert.Throws<ArgumentException>(() => builder.WithTag(tag));
    }

    [Fact]
    public void WithTag_Null_ThrowsArgumentNull()
    {
        StoryBuilder builder = StoryBuilder.For<object>("buttons/primary");

        Assert.Throws<ArgumentNullException>(() => builder.WithTag(null!));
    }

    [Fact]
    public void WithTags_DuplicatesIgnoringCase_AreCollapsed()
    {
        IStory story = StoryBuilder.For<object>("buttons/primary")
            .WithTags("Form", "form")
            .Build();

        Assert.Single(story.Tags);
    }

    [Fact]
    public void Build_TwiceReturnsIndependentStories()
    {
        StoryBuilder builder = StoryBuilder.For<object>("buttons/primary")
            .WithParameter("label", "Save");

        IStory first = builder.Build();
        builder.WithParameter("disabled", true);
        IStory second = builder.Build();

        Assert.Single(first.Parameters);
        Assert.False(first.Parameters.ContainsKey("disabled"));
        Assert.Equal(2, second.Parameters.Count);
    }
}
