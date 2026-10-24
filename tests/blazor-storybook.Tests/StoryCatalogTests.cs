using BlazorStorybook;

namespace BlazorStorybook.Tests;

public sealed class StoryCatalogTests
{
    private static StoryCatalog CreateCatalog() => new(new StorybookOptions());

    private static IStory Story(string id) => new FakeStory(id);

    [Fact]
    public void Add_ThenStories_ContainsStoryInInsertionOrder()
    {
        var catalog = CreateCatalog();
        var first = Story("buttons/primary");
        var second = Story("buttons/secondary");

        catalog.Add(first);
        catalog.Add(second);

        Assert.Equal([first, second], catalog.Stories);
    }

    [Fact]
    public void Add_DuplicateId_ThrowsInvalidOperationException()
    {
        var catalog = CreateCatalog();
        catalog.Add(Story("buttons/primary"));

        var ex = Assert.Throws<InvalidOperationException>(() => catalog.Add(Story("buttons/primary")));
        Assert.Contains("buttons/primary", ex.Message);
        Assert.Single(catalog.Stories);
    }

    [Fact]
    public void Add_DuplicateIdDifferentCase_Throws()
    {
        var catalog = CreateCatalog();
        catalog.Add(Story("Buttons/Primary"));

        Assert.Throws<InvalidOperationException>(() => catalog.Add(Story("buttons/primary")));
    }

    [Fact]
    public void Add_RaisesChangedOnce()
    {
        var catalog = CreateCatalog();
        int raised = 0;
        catalog.Changed += (_, _) => raised++;

        catalog.Add(Story("a"));

        Assert.Equal(1, raised);
    }

    [Fact]
    public void Add_Duplicate_DoesNotRaiseChanged()
    {
        var catalog = CreateCatalog();
        catalog.Add(Story("a"));
        int raised = 0;
        catalog.Changed += (_, _) => raised++;

        Assert.Throws<InvalidOperationException>(() => catalog.Add(Story("A")));

        Assert.Equal(0, raised);
    }

    [Fact]
    public void Find_IsCaseInsensitive()
    {
        var catalog = CreateCatalog();
        var story = Story("buttons/primary");
        catalog.Add(story);

        Assert.Same(story, catalog.Find("buttons/Primary"));
    }

    [Fact]
    public void Find_UnknownId_ReturnsNull()
    {
        var catalog = CreateCatalog();

        Assert.Null(catalog.Find("missing"));
    }

    [Fact]
    public void Stories_IsSnapshot_NotAffectedByLaterAdds()
    {
        var catalog = CreateCatalog();
        catalog.Add(Story("a"));

        IReadOnlyList<IStory> snapshot = catalog.Stories;
        catalog.Add(Story("b"));

        Assert.Single(snapshot);
        Assert.Equal(2, catalog.Stories.Count);
    }

    [Fact]
    public void Discover_RegistersParameterlessStories_AndRaisesChangedOnce()
    {
        var catalog = CreateCatalog();
        int raised = 0;
        catalog.Changed += (_, _) => raised++;

        int added = catalog.Discover(typeof(StoryCatalogTests).Assembly);

        Assert.Equal(added, catalog.Stories.Count);
        Assert.NotNull(catalog.Find("discovered/one"));
        Assert.Equal(1, raised);
    }

    [Fact]
    public void Discover_SkipsAlreadyRegisteredIds_WithoutThrowing()
    {
        var catalog = CreateCatalog();
        catalog.Discover(typeof(StoryCatalogTests).Assembly);
        int raised = 0;
        catalog.Changed += (_, _) => raised++;

        int added = catalog.Discover(typeof(StoryCatalogTests).Assembly);

        Assert.Equal(0, added);
        Assert.Equal(0, raised);
    }

    public sealed class DiscoverableStory : IStory
    {
        public string Id => "discovered/one";
        public string Title => Id;
        public Type ComponentType => typeof(object);
        public IReadOnlyDictionary<string, object?> Parameters { get; } = new Dictionary<string, object?>();
        public IReadOnlyCollection<string> Tags { get; } = [];
    }

    private sealed record FakeStory(string Id) : IStory
    {
        public string Title => Id;
        public Type ComponentType => typeof(object);
        public IReadOnlyDictionary<string, object?> Parameters { get; } = new Dictionary<string, object?>();
        public IReadOnlyCollection<string> Tags { get; } = [];
    }
}
