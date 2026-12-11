using BlazorStorybook;

namespace BlazorStorybook.Tests;

public sealed class StoryTests
{
    [Theory]
    [InlineData(" Buttons//Primary ", "buttons/primary")]
    [InlineData("/A/B/", "a/b")]
    [InlineData("x", "x")]
    public void Ctor_NormalizesId(string id, string expected)
    {
        var story = new Story(id, "Title", typeof(object));

        Assert.Equal(expected, story.Id);
    }

    [Theory]
    [InlineData("///")]
    [InlineData(" / ")]
    public void Ctor_OnlySlashes_Throws(string id)
    {
        var ex = Assert.Throws<ArgumentException>(() => new Story(id, "Title", typeof(object)));

        Assert.Equal("id", ex.ParamName);
    }

    [Theory]
    [InlineData("", "Title")]
    [InlineData("   ", "Title")]
    [InlineData("a/b", "")]
    [InlineData("a/b", "  ")]
    public void Ctor_BlankIdOrTitle_Throws(string id, string title)
    {
        Assert.Throws<ArgumentException>(() => new Story(id, title, typeof(object)));
    }

    [Fact]
    public void Ctor_NullComponentType_ThrowsArgumentNull()
    {
        Assert.Throws<ArgumentNullException>(() => new Story("a/b", "Title", null!));
    }

    [Fact]
    public void Ctor_CopiesParametersAndTags()
    {
        var parameters = new Dictionary<string, object?> { ["Label"] = "Save" };
        var tags = new List<string> { "form" };

        var story = new Story("a/b", "Title", typeof(object), parameters, tags);

        parameters["Label"] = "Changed";
        parameters["Other"] = 1;
        tags.Add("extra");

        Assert.Equal("Save", story.Parameters["Label"]);
        Assert.False(story.Parameters.ContainsKey("Other"));
        Assert.Single(story.Tags);
        Assert.DoesNotContain("extra", story.Tags);
    }

    [Fact]
    public void Tags_AreCaseInsensitiveAndDeduplicated()
    {
        var tags = new List<string> { "Form", "form" };

        var story = new Story("a/b", "Title", typeof(object), null, tags);

        Assert.Single(story.Tags);
        Assert.Contains("FORM", story.Tags);
    }

    [Fact]
    public void For_SetsComponentType()
    {
        var story = Story.For<string>("a/b", "T");

        Assert.Equal(typeof(string), story.ComponentType);
    }

    [Fact]
    public void NormalizedStory_IsFoundViaStoryUrlRoundTrip()
    {
        var options = new StorybookOptions { BasePath = "/storybook" };
        var catalog = new StoryCatalog(options);
        var story = new Story(" Buttons//Primary ", "P", typeof(object));
        catalog.Add(story);

        var url = new StoryUrl(options);

        Assert.True(url.TryParse(url.ForStory(story.Id), out string? id, out _));
        IStory? found = catalog.Find(id!);
        Assert.Same(story, found);
    }
}
