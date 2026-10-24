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
    public void Build_CreatesGroupNodesForIntermediateSegments()
    {
        var root = BuildSample();

        Assert.Collection(
            root.Children,
            child => Assert.Equal("forms", child.Name),
            child => Assert.Equal("layout", child.Name),
            child => Assert.Equal("about", child.Name));
        Assert.All(root.Children.Take(2), group => Assert.NotEmpty(group.Children));
    }

    [Fact]
    public void Build_GroupsSortedBeforeLeaves_ThenAlphabetical()
    {
        var forms = Find(BuildSample(), "forms");

        Assert.Collection(
            forms.Children,
            child =>
            {
                Assert.Equal("inputs", child.Name);
                Assert.NotEmpty(child.Children);
            },
            child =>
            {
                Assert.Equal("button", child.Name);
                Assert.Empty(child.Children);
            });
    }

    [Fact]
    public void Build_LeafNodeCarriesStory()
    {
        var text = new FakeStory("forms/inputs/text");
        var about = new FakeStory("about");
        var root = StoryTree.Build([text, about]);

        Assert.Same(about, Find(root, "about").Story);
        Assert.Same(text, Find(root, "forms/inputs/text").Story);
    }

    [Fact]
    public void Build_GroupNodeHasNullStory()
    {
        var root = BuildSample();

        Assert.Null(Find(root, "forms").Story);
        Assert.Null(Find(root, "forms/inputs").Story);
        Assert.Null(Find(root, "layout").Story);
    }

    [Fact]
    public void Build_StoryIdEqualToGroupPath_AttachesToGroupNode()
    {
        var forms = new FakeStory("forms");
        var root = StoryTree.Build(
        [
            new FakeStory("forms/inputs/text"),
            new FakeStory("forms/button"),
            forms,
        ]);

        var group = Find(root, "forms");
        Assert.Same(forms, group.Story);
        Assert.Equal(2, group.Children.Count);
    }

    [Fact]
    public void Flatten_ReturnsPreOrder()
    {
        var root = BuildSample();

        Assert.Equal(
            [
                "",
                "forms",
                "forms/inputs",
                "forms/inputs/checkbox",
                "forms/inputs/text",
                "forms/button",
                "layout",
                "layout/grid",
                "about",
            ],
            root.Flatten().Select(node => node.Path));
    }

    [Fact]
    public void Build_NullCatalog_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => StoryTree.Build((IStoryCatalog)null!));
    }

    private static StoryTreeNode BuildSample() => StoryTree.Build(
    [
        new FakeStory("forms/inputs/text"),
        new FakeStory("forms/inputs/checkbox"),
        new FakeStory("forms/button"),
        new FakeStory("layout/grid"),
        new FakeStory("about"),
    ]);

    private static StoryTreeNode Find(StoryTreeNode root, string path) =>
        root.Flatten().Single(node => node.Path == path);

    private sealed record FakeStory(string Id) : IStory
    {
        public string Title => Id;

        public Type ComponentType => typeof(object);

        public IReadOnlyDictionary<string, object?> Parameters { get; } = new Dictionary<string, object?>();

        public IReadOnlyCollection<string> Tags { get; } = Array.Empty<string>();
    }
}
