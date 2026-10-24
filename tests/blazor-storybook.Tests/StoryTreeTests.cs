using BlazorStorybook;

namespace BlazorStorybook.Tests;

public sealed class StoryTreeTests
{
    private static IStory Story(string id) => new FakeStory(id);

    [Fact]
    public void Build_NullCatalog_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => StoryTree.Build((IStoryCatalog)null!));
    }

    [Fact]
    public void Build_NullStories_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => StoryTree.Build((IEnumerable<IStory>)null!));
    }

    [Fact]
    public void Build_EmptyInput_ReturnsRootWithoutChildren()
    {
        var root = StoryTree.Build(Array.Empty<IStory>());

        Assert.Equal("", root.Name);
        Assert.Equal("", root.Path);
        Assert.Null(root.Story);
        Assert.Empty(root.Children);
    }

    [Fact]
    public void Build_SplitsIdsIntoGroupsAndLeaves()
    {
        var root = StoryTree.Build([Story("buttons/primary/large"), Story("buttons/secondary")]);

        var buttons = Assert.Single(root.Children);
        Assert.Equal("buttons", buttons.Name);
        Assert.Equal("buttons", buttons.Path);
        Assert.Null(buttons.Story);

        Assert.Collection(
            buttons.Children,
            primary =>
            {
                Assert.Equal("primary", primary.Name);
                Assert.Equal("buttons/primary", primary.Path);
                Assert.Null(primary.Story);
                var large = Assert.Single(primary.Children);
                Assert.Equal("buttons/primary/large", large.Path);
                Assert.NotNull(large.Story);
            },
            secondary =>
            {
                Assert.Equal("buttons/secondary", secondary.Path);
                Assert.NotNull(secondary.Story);
                Assert.Empty(secondary.Children);
            });
    }

    [Fact]
    public void Build_StoryIdEqualToGroupPath_AttachesStoryToGroup()
    {
        var buttons = Story("buttons");
        var root = StoryTree.Build([Story("buttons/primary"), buttons]);

        var group = Assert.Single(root.Children);
        Assert.Same(buttons, group.Story);
        Assert.Single(group.Children);
    }

    [Fact]
    public void Build_SortsGroupsBeforeLeavesThenIgnoreCaseAlphabetically()
    {
        var root = StoryTree.Build(
        [
            Story("zeta"),
            Story("Beta/one"),
            Story("alpha"),
            Story("gamma/one"),
            Story("Delta"),
        ]);

        Assert.Equal(
            ["Beta", "gamma", "alpha", "Delta", "zeta"],
            root.Children.Select(child => child.Name));
    }

    [Fact]
    public void Build_DuplicateId_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => StoryTree.Build([Story("buttons/primary"), Story("buttons/primary")]));
    }

    [Fact]
    public void Build_IdWithoutSegments_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => StoryTree.Build([Story("/")]));
    }

    [Fact]
    public void Flatten_ReturnsPreOrder()
    {
        var root = StoryTree.Build([Story("a/b"), Story("a/c"), Story("d")]);

        Assert.Equal(
            ["", "a", "a/b", "a/c", "d"],
            root.Flatten().Select(node => node.Path));
    }

    private sealed record FakeStory(string Id) : IStory
    {
        public string Title => Id;

        public Type ComponentType => typeof(object);

        public IReadOnlyDictionary<string, object?> Parameters { get; } = new Dictionary<string, object?>();

        public IReadOnlyCollection<string> Tags { get; } = Array.Empty<string>();
    }
}
