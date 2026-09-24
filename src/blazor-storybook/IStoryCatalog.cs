namespace BlazorStorybook;

/// <summary>
/// Registry of all discovered stories, grouped hierarchically by their <see cref="IStory.Id"/> path segments.
/// </summary>
public interface IStoryCatalog
{
    /// <summary>All registered stories in catalog order.</summary>
    IReadOnlyList<IStory> Stories { get; }

    /// <summary>Returns the story with the given id, or <see langword="null"/> if none is registered.</summary>
    /// <param name="id">The story id (case-insensitive).</param>
    IStory? Find(string id);

    /// <summary>Registers a story. Throws if a story with the same id already exists.</summary>
    /// <param name="story">The story to register.</param>
    void Add(IStory story);

    /// <summary>
    /// Scans the given assemblies for story definitions and registers everything found.
    /// </summary>
    /// <param name="assemblies">Assemblies to scan. When empty, the calling assembly is used.</param>
    /// <returns>Number of stories discovered.</returns>
    int Discover(params System.Reflection.Assembly[] assemblies);

    /// <summary>Raised when the set of stories changes (e.g. after a hot-reload cycle).</summary>
    event EventHandler? Changed;
}
