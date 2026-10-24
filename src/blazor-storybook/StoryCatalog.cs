using System.Reflection;

namespace BlazorStorybook;

/// <summary>
/// Default in-memory <see cref="IStoryCatalog"/> implementation that discovers stories via reflection.
/// </summary>
public sealed class StoryCatalog : IStoryCatalog
{
    private readonly StorybookOptions _options;
    private readonly object _lock = new();
    private readonly List<IStory> _stories = [];
    private readonly Dictionary<string, IStory> _storiesById = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Creates a catalog using the given options.</summary>
    /// <param name="options">Catalog configuration.</param>
    public StoryCatalog(StorybookOptions options)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
    }

    /// <inheritdoc />
    /// <remarks>Each access returns a point-in-time copy, so callers can enumerate it while stories are added concurrently.</remarks>
    public IReadOnlyList<IStory> Stories
    {
        get
        {
            lock (_lock)
            {
                return _stories.ToArray();
            }
        }
    }

    /// <inheritdoc />
    public event EventHandler? Changed;

    /// <inheritdoc />
    public IStory? Find(string id)
    {
        ArgumentNullException.ThrowIfNull(id);

        lock (_lock)
        {
            return _storiesById.TryGetValue(id, out IStory? story) ? story : null;
        }
    }

    /// <inheritdoc />
    /// <exception cref="InvalidOperationException">A story with the same id (case-insensitive) is already registered.</exception>
    public void Add(IStory story)
    {
        ArgumentNullException.ThrowIfNull(story);

        lock (_lock)
        {
            if (_storiesById.ContainsKey(story.Id))
            {
                throw new InvalidOperationException($"A story with id '{story.Id}' is already registered.");
            }

            _storiesById.Add(story.Id, story);
            _stories.Add(story);
        }

        // Raised outside the lock so handlers can safely call back into the catalog.
        OnChanged();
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
