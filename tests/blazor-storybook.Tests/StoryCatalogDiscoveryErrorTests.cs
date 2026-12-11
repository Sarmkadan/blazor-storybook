using System.Reflection;
using BlazorStorybook;

namespace BlazorStorybook.Tests;

public sealed class StoryCatalogDiscoveryErrorTests
{
    private static readonly Assembly TestAssembly = typeof(StoryCatalogDiscoveryErrorTests).Assembly;

    [Fact]
    public void Discover_BrokenTypes_DoesNotThrowAndStillAddsValidStories()
    {
        var catalog = new StoryCatalog(new StorybookOptions());

        catalog.Discover(TestAssembly);

        Assert.NotNull(catalog.Find("alpha/one"));
        Assert.NotNull(catalog.Find("beta/one"));
    }

    [Fact]
    public void Discover_RecordsOneErrorPerBrokenType()
    {
        var catalog = new StoryCatalog(new StorybookOptions());

        catalog.Discover(TestAssembly);

        IReadOnlyList<StoryDiscoveryError> errors = catalog.DiscoveryErrors;
        Assert.Equal(3, errors.Count);

        StoryDiscoveryError ctorError = Assert.Single(errors, e => e.StoryType == typeof(ThrowingCtorStory));
        Assert.IsType<InvalidOperationException>(ctorError.Exception);
        Assert.Equal("boom", ctorError.Exception!.Message);

        StoryDiscoveryError blankIdError = Assert.Single(errors, e => e.StoryType == typeof(BlankIdStory));
        Assert.Contains(typeof(BlankIdStory).FullName!, blankIdError.Message);

        Assert.Single(errors, e => e.StoryType == typeof(NullComponentStory));
    }

    [Fact]
    public void Discover_BrokenTypes_NotRegistered()
    {
        var catalog = new StoryCatalog(new StorybookOptions());

        catalog.Discover(TestAssembly);

        Assert.Null(catalog.Find("broken/null-component"));
    }

    [Fact]
    public void Discover_WithErrors_RaisesChangedOnce()
    {
        var catalog = new StoryCatalog(new StorybookOptions());
        int raised = 0;
        catalog.Changed += (_, _) => raised++;

        catalog.Discover(TestAssembly);

        Assert.Equal(1, raised);
    }

    [Fact]
    public void DiscoveryErrors_ResetOnNextCall()
    {
        var catalog = new StoryCatalog(new StorybookOptions());
        catalog.Discover(TestAssembly);
        Assert.NotEmpty(catalog.DiscoveryErrors);

        catalog.Discover(typeof(string).Assembly);

        Assert.Empty(catalog.DiscoveryErrors);
    }

    [Fact]
    public void DiscoveryErrors_IsSnapshot()
    {
        var catalog = new StoryCatalog(new StorybookOptions());
        catalog.Discover(TestAssembly);
        IReadOnlyList<StoryDiscoveryError> snapshot = catalog.DiscoveryErrors;

        catalog.Discover(typeof(string).Assembly);

        Assert.Equal(3, snapshot.Count);
        Assert.Empty(catalog.DiscoveryErrors);
    }
}

public sealed class ThrowingCtorStory : IStory
{
    public ThrowingCtorStory()
    {
        throw new InvalidOperationException("boom");
    }

    public string Id => "broken/throwing-ctor";
    public string Title => "Throwing";
    public Type ComponentType => typeof(object);
    public IReadOnlyDictionary<string, object?> Parameters { get; } = new Dictionary<string, object?>();
    public IReadOnlyCollection<string> Tags { get; } = [];
}

public sealed class BlankIdStory : IStory
{
    public string Id => " ";
    public string Title => "Blank";
    public Type ComponentType => typeof(object);
    public IReadOnlyDictionary<string, object?> Parameters { get; } = new Dictionary<string, object?>();
    public IReadOnlyCollection<string> Tags { get; } = [];
}

public sealed class NullComponentStory : IStory
{
    public string Id => "broken/null-component";
    public string Title => "Null component";
    public Type ComponentType => null!;
    public IReadOnlyDictionary<string, object?> Parameters { get; } = new Dictionary<string, object?>();
    public IReadOnlyCollection<string> Tags { get; } = [];
}
