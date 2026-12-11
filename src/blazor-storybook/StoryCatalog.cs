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
    private readonly List<StoryDiscoveryError> _discoveryErrors = [];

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

    /// <summary>
    /// Types skipped by the most recent <see cref="Discover(Assembly[])"/> call. Each call replaces the previous list;
    /// it is empty before the first call and after a call that skipped nothing.
    /// </summary>
    /// <remarks>Each access returns a point-in-time copy.</remarks>
    public IReadOnlyList<StoryDiscoveryError> DiscoveryErrors
    {
        get
        {
            lock (_lock)
            {
                return _discoveryErrors.ToArray();
            }
        }
    }

    /// <inheritdoc />
    public event EventHandler? Changed;

    /// <inheritdoc />
    /// <exception cref="ArgumentException"><paramref name="id"/> is <see langword="null"/>, empty, or white-space.</exception>
    public IStory? Find(string id)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);

        lock (_lock)
        {
            return _storiesById.TryGetValue(id, out IStory? story) ? story : null;
        }
    }

    /// <inheritdoc />
    /// <exception cref="ArgumentNullException"><paramref name="story"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><c>story.Id</c> is <see langword="null"/>, empty, or white-space, or <c>story.ComponentType</c> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">A story with the same id (case-insensitive) is already registered.</exception>
    public void Add(IStory story)
    {
        ArgumentNullException.ThrowIfNull(story);
        ArgumentException.ThrowIfNullOrWhiteSpace(story.Id, "story.Id");

        if (story.ComponentType is null)
        {
            throw new ArgumentException("story.ComponentType must not be null.", "story.ComponentType");
        }

        if (!AddCore(story, raise: true))
        {
            throw new InvalidOperationException($"A story with id '{story.Id}' is already registered.");
        }
    }

    /// <inheritdoc />
    /// <remarks>
    /// Stories whose id is already registered are skipped. <see cref="Changed"/> is raised once after the scan,
    /// and only when at least one story was added. A type whose constructor throws, whose <c>Id</c> is blank,
    /// or whose <c>ComponentType</c> is <see langword="null"/> is skipped and recorded in <see cref="DiscoveryErrors"/>
    /// instead of failing the whole scan.
    /// </remarks>
    /// <exception cref="ArgumentNullException"><paramref name="assemblies"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="assemblies"/> contains a <see langword="null"/> element.</exception>
    public int Discover(params Assembly[] assemblies)
    {
        ArgumentNullException.ThrowIfNull(assemblies);

        if (assemblies.Any(assembly => assembly is null))
        {
            throw new ArgumentException("Assemblies must not contain null elements.", nameof(assemblies));
        }

        Assembly[] targets = assemblies.Length > 0
            ? assemblies
            : _options.StoryAssemblies.Count > 0
                ? _options.StoryAssemblies.ToArray()
                : [Assembly.GetCallingAssembly()];

        lock (_lock)
        {
            _discoveryErrors.Clear();
        }

        int added = 0;

        foreach (Assembly assembly in targets)
        {
            foreach (Type type in GetLoadableTypes(assembly))
            {
                if (!IsStoryType(type))
                {
                    continue;
                }

                if (TryCreateStory(type) is not { } story)
                {
                    continue;
                }

                string? id;
                Type? componentType;

                try
                {
                    id = story.Id;
                    componentType = story.ComponentType;
                }
                catch (Exception ex)
                {
                    RecordDiscoveryError(type, $"Story type '{type.FullName}' threw while reading Id or ComponentType.", ex);
                    continue;
                }

                if (string.IsNullOrWhiteSpace(id))
                {
                    RecordDiscoveryError(type, $"Story type '{type.FullName}' returned an empty Id.", null);
                    continue;
                }

                if (componentType is null)
                {
                    RecordDiscoveryError(type, $"Story type '{type.FullName}' returned a null ComponentType.", null);
                    continue;
                }

                if (Find(id) is not null)
                {
                    continue;
                }

                if (AddCore(story, raise: false))
                {
                    added++;
                }
            }
        }

        if (added > 0)
        {
            OnChanged();
        }

        return added;
    }

    /// <summary>Raises <see cref="Changed"/>. Called by the hot-reload watcher.</summary>
    internal void OnChanged()
    {
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Registers a story under the lock. Returns <see langword="false"/> without modifying the catalog
    /// if a story with the same id is already registered.
    /// </summary>
    /// <param name="story">The story to register.</param>
    /// <param name="raise">Whether to raise <see cref="Changed"/> after a successful add.</param>
    private bool AddCore(IStory story, bool raise)
    {
        lock (_lock)
        {
            if (_storiesById.ContainsKey(story.Id))
            {
                return false;
            }

            _storiesById.Add(story.Id, story);
            _stories.Add(story);
        }

        // Raised outside the lock so handlers can safely call back into the catalog.
        if (raise)
        {
            OnChanged();
        }

        return true;
    }

    /// <summary>
    /// Creates an instance of a candidate story type. Returns <see langword="null"/> and records a
    /// <see cref="StoryDiscoveryError"/> if the constructor throws or the type cannot be constructed.
    /// </summary>
    /// <param name="type">The candidate type.</param>
    private IStory? TryCreateStory(Type type)
    {
        try
        {
            return Activator.CreateInstance(type) as IStory;
        }
        catch (TargetInvocationException ex)
        {
            RecordDiscoveryError(type, $"Story type '{type.FullName}' threw from its constructor.", ex.InnerException ?? ex);
        }
        catch (MemberAccessException ex)
        {
            // Also covers MissingMethodException.
            RecordDiscoveryError(type, $"Story type '{type.FullName}' could not be constructed.", ex);
        }

        return null;
    }

    /// <summary>Records a skipped candidate type for <see cref="DiscoveryErrors"/>.</summary>
    /// <param name="type">The skipped type.</param>
    /// <param name="message">Reason the type was skipped.</param>
    /// <param name="exception">The causing exception, or <see langword="null"/>.</param>
    private void RecordDiscoveryError(Type type, string message, Exception? exception)
    {
        lock (_lock)
        {
            _discoveryErrors.Add(new StoryDiscoveryError(type, message, exception));
        }
    }

    /// <summary>
    /// Returns the types of an assembly, dropping those that failed to load.
    /// </summary>
    private static IEnumerable<Type> GetLoadableTypes(Assembly assembly)
    {
        try
        {
            return assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException ex)
        {
            return ex.Types.Where(t => t is not null)!;
        }
    }

    /// <summary>
    /// Whether a type is a candidate story: a public or internal, non-abstract, non-generic class
    /// that implements <see cref="IStory"/> and has a public parameterless constructor.
    /// </summary>
    private static bool IsStoryType(Type type)
    {
        return type.IsClass
            && !type.IsAbstract
            && !type.IsGenericType
            && (type.IsPublic || type.IsNotPublic || type.IsNestedPublic || type.IsNestedAssembly)
            && typeof(IStory).IsAssignableFrom(type)
            && type.GetConstructor(Type.EmptyTypes) is not null;
    }
}
