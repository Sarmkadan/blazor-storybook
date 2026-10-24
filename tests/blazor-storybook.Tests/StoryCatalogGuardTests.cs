using System.Reflection;
using BlazorStorybook;

namespace BlazorStorybook.Tests;

public sealed class StoryCatalogGuardTests
{
    private static StoryCatalog CreateCatalog() => new(new StorybookOptions());

    [Fact]
    public void Find_NullId_ThrowsArgumentNullException()
    {
        var catalog = CreateCatalog();

        Assert.Throws<ArgumentNullException>(() => catalog.Find(null!));
    }

    [Fact]
    public void Find_WhiteSpaceId_ThrowsArgumentException()
    {
        var catalog = CreateCatalog();

        var ex = Assert.Throws<ArgumentException>(() => catalog.Find("   "));
        Assert.Equal("id", ex.ParamName);
    }

    [Fact]
    public void Add_NullStory_ThrowsArgumentNullException()
    {
        var catalog = CreateCatalog();

        var ex = Assert.Throws<ArgumentNullException>(() => catalog.Add(null!));
        Assert.Equal("story", ex.ParamName);
    }

    [Fact]
    public void Add_WhiteSpaceStoryId_ThrowsArgumentExceptionNamingId()
    {
        var catalog = CreateCatalog();

        var ex = Assert.Throws<ArgumentException>(() => catalog.Add(new GuardStory(" ", typeof(object))));
        Assert.Equal("story.Id", ex.ParamName);
        Assert.Contains("story.Id", ex.Message);
        Assert.Empty(catalog.Stories);
    }

    [Fact]
    public void Add_NullStoryId_ThrowsArgumentExceptionNamingId()
    {
        var catalog = CreateCatalog();

        var ex = Assert.Throws<ArgumentNullException>(() => catalog.Add(new GuardStory(null!, typeof(object))));
        Assert.Equal("story.Id", ex.ParamName);
        Assert.Empty(catalog.Stories);
    }

    [Fact]
    public void Add_NullComponentType_ThrowsArgumentExceptionNamingComponentType()
    {
        var catalog = CreateCatalog();

        var ex = Assert.Throws<ArgumentException>(() => catalog.Add(new GuardStory("a", null!)));
        Assert.Equal("story.ComponentType", ex.ParamName);
        Assert.Contains("ComponentType", ex.Message);
        Assert.Empty(catalog.Stories);
    }

    [Fact]
    public void Discover_NullAssemblyArray_ThrowsArgumentNullException()
    {
        var catalog = CreateCatalog();
        Assembly[] assemblies = null!;

        var ex = Assert.Throws<ArgumentNullException>(() => catalog.Discover(assemblies));
        Assert.Equal("assemblies", ex.ParamName);
    }

    [Fact]
    public void Discover_NullElement_ThrowsArgumentException()
    {
        var catalog = CreateCatalog();
        Assembly[] assemblies = [typeof(StoryCatalogGuardTests).Assembly, null!];

        var ex = Assert.Throws<ArgumentException>(() => catalog.Discover(assemblies));
        Assert.Equal("assemblies", ex.ParamName);
        Assert.Empty(catalog.Stories);
    }

    private sealed record GuardStory(string Id, Type ComponentType) : IStory
    {
        public string Title => Id;
        public IReadOnlyDictionary<string, object?> Parameters { get; } = new Dictionary<string, object?>();
        public IReadOnlyCollection<string> Tags { get; } = [];
    }
}
