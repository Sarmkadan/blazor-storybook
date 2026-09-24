using System.Reflection;

namespace BlazorStorybook;

/// <summary>
/// Default in-memory <see cref="IStoryCatalog"/> implementation that discovers stories via reflection.
/// </summary>
public sealed class StoryCatalog : IStoryCatalog
{
    private readonly StorybookOptions _options;

    /// <summary>Creates a catalog using the given options.</summary>
    /// <param name="options">Catalog configuration.</param>
    public StoryCatalog(StorybookOptions options)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
    }

    /// <inheritdoc />
    public IReadOnlyList<IStory> Stories => throw new NotImplementedException();

    /// <inheritdoc />
    public event EventHandler? Changed;

    /// <inheritdoc />
    public IStory? Find(string id)
    {
        throw new NotImplementedException();
    }

    /// <inheritdoc />
    public void Add(IStory story)
    {
        throw new NotImplementedException();
    }

    /// <inheritdoc />
    public int Discover(params Assembly[] assemblies)
    {
        Assembly[] targets = assemblies.Length > 0
            ? assemblies
            : _options.StoryAssemblies.Count > 0
                ? _options.StoryAssemblies.ToArray()
                : [Assembly.GetCallingAssembly()];

        _ = targets;
        throw new NotImplementedException();
    }

    /// <summary>Raises <see cref="Changed"/>. Called by the hot-reload watcher.</summary>
    internal void OnChanged()
    {
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
