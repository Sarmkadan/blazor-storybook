using System.Reflection;
using BlazorStorybook;

namespace BlazorStorybook.Tests;

public sealed class StoryCatalogDiscoveryTests
{
    private static readonly Assembly TestAssembly = typeof(StoryCatalogDiscoveryTests).Assembly;

    [Fact]
    public void Discover_ExplicitAssembly_ReturnsCountOfConcreteStories()
    {
        var catalog = new StoryCatalog(new StorybookOptions());
        // StoryCatalogTests.DiscoverableStory lives in this assembly too; registering its id first makes Discover skip it.
        catalog.Add(new Story("discovered/one", "One", typeof(object)));

        int added = catalog.Discover(TestAssembly);

        Assert.Equal(2, added);
        Assert.NotNull(catalog.Find("alpha/one"));
        Assert.NotNull(catalog.Find("beta/one"));
        Assert.Null(catalog.Find("ctorless/one"));
    }

    [Fact]
    public void Discover_UsesOptionsStoryAssemblies_WhenNoArgs()
    {
        var options = new StorybookOptions();
        options.StoryAssemblies.Add(TestAssembly);
        var catalog = new StoryCatalog(options);

        int added = catalog.Discover();

        Assert.True(added >= 2);
        Assert.Equal(added, catalog.Stories.Count);
        Assert.NotNull(catalog.Find("alpha/one"));
        Assert.NotNull(catalog.Find("beta/one"));
    }

    [Fact]
    public void Discover_Twice_DoesNotDuplicate()
    {
        var catalog = new StoryCatalog(new StorybookOptions());
        catalog.Discover(TestAssembly);
        int countAfterFirst = catalog.Stories.Count;

        int second = catalog.Discover(TestAssembly);

        Assert.Equal(0, second);
        Assert.Equal(countAfterFirst, catalog.Stories.Count);
    }

    [Fact]
    public void Discover_RaisesChangedExactlyOnce()
    {
        var catalog = new StoryCatalog(new StorybookOptions());
        int raised = 0;
        catalog.Changed += (_, _) => raised++;

        catalog.Discover(TestAssembly);

        Assert.Equal(1, raised);
    }
}

public sealed class AlphaStory : IStory
{
    public string Id => "alpha/one";
    public string Title => "Alpha";
    public Type ComponentType => typeof(object);
    public IReadOnlyDictionary<string, object?> Parameters { get; } = new Dictionary<string, object?>();
    public IReadOnlyCollection<string> Tags { get; } = [];
}

public sealed class BetaStory : IStory
{
    public string Id => "beta/one";
    public string Title => "Beta";
    public Type ComponentType => typeof(object);
    public IReadOnlyDictionary<string, object?> Parameters { get; } = new Dictionary<string, object?>();
    public IReadOnlyCollection<string> Tags { get; } = [];
}

public abstract class AbstractStory : IStory
{
    public string Id => "abstract/one";
    public string Title => "Abstract";
    public Type ComponentType => typeof(object);
    public IReadOnlyDictionary<string, object?> Parameters { get; } = new Dictionary<string, object?>();
    public IReadOnlyCollection<string> Tags { get; } = [];
}

public sealed class CtorlessStory : IStory
{
    public CtorlessStory(string id)
    {
        Id = id;
    }

    public string Id { get; }
    public string Title => "Ctorless";
    public Type ComponentType => typeof(object);
    public IReadOnlyDictionary<string, object?> Parameters { get; } = new Dictionary<string, object?>();
    public IReadOnlyCollection<string> Tags { get; } = [];
}

/// <summary>Same id as <see cref="AlphaStory"/>, so discovery must keep only one of them.</summary>
public sealed class DuplicateAlphaStory : IStory
{
    public string Id => "alpha/one";
    public string Title => "Duplicate";
    public Type ComponentType => typeof(object);
    public IReadOnlyDictionary<string, object?> Parameters { get; } = new Dictionary<string, object?>();
    public IReadOnlyCollection<string> Tags { get; } = [];
}
