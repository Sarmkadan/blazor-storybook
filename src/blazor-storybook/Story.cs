namespace BlazorStorybook;

/// <summary>
/// Default immutable <see cref="IStory"/> implementation.
/// </summary>
/// <remarks>
/// The id is normalized with <see cref="StoryId.Normalize(string)"/>: surrounding whitespace is trimmed, repeated slashes are collapsed,
/// surrounding slashes are removed, and the result is lower-cased (invariant culture).
/// Parameters and tags are copied on construction, so later changes to the source collections do not affect the story.
/// </remarks>
public sealed record Story : IStory
{
    private readonly Dictionary<string, object?> _parameters;
    private readonly HashSet<string> _tags;

    /// <summary>
    /// Creates a story.
    /// </summary>
    /// <param name="id">Unique identifier of the story. Normalized with <see cref="StoryId.Normalize(string)"/>: whitespace and surrounding slashes are trimmed, repeated slashes are collapsed, and the result is lower-cased.</param>
    /// <param name="title">Human-readable title shown in the catalog sidebar.</param>
    /// <param name="componentType">The Blazor component type this story renders.</param>
    /// <param name="parameters">Parameters passed to the component; <see langword="null"/> means none.</param>
    /// <param name="tags">Optional tags used for filtering; <see langword="null"/> means none.</param>
    /// <exception cref="ArgumentException"><paramref name="id"/> or <paramref name="title"/> is null, empty or whitespace, or <paramref name="id"/> is only slashes.</exception>
    /// <exception cref="ArgumentNullException"><paramref name="componentType"/> is <see langword="null"/>.</exception>
    public Story(
        string id,
        string title,
        Type componentType,
        IReadOnlyDictionary<string, object?>? parameters = null,
        IReadOnlyCollection<string>? tags = null)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            throw new ArgumentException("Story id must not be null or whitespace.", nameof(id));
        }

        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("Story title must not be null or whitespace.", nameof(title));
        }

        ArgumentNullException.ThrowIfNull(componentType);

        string normalizedId = StoryId.Normalize(id);
        if (normalizedId.Length == 0)
        {
            throw new ArgumentException("Story id must contain more than slashes.", nameof(id));
        }

        Id = normalizedId;
        Title = title;
        ComponentType = componentType;

        _parameters = parameters is null
            ? new Dictionary<string, object?>(StringComparer.Ordinal)
            : new Dictionary<string, object?>(parameters, StringComparer.Ordinal);

        _tags = tags is null
            ? new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            : new HashSet<string>(tags, StringComparer.OrdinalIgnoreCase);
    }

    /// <inheritdoc />
    public string Id { get; }

    /// <inheritdoc />
    public string Title { get; }

    /// <inheritdoc />
    public Type ComponentType { get; }

    /// <inheritdoc />
    public IReadOnlyDictionary<string, object?> Parameters => _parameters;

    /// <inheritdoc />
    public IReadOnlyCollection<string> Tags => _tags;

    /// <summary>
    /// Creates a story that renders <typeparamref name="TComponent"/>, without parameters or tags.
    /// </summary>
    /// <typeparam name="TComponent">The Blazor component type this story renders.</typeparam>
    /// <param name="id">Unique identifier of the story.</param>
    /// <param name="title">Human-readable title shown in the catalog sidebar.</param>
    /// <returns>A new <see cref="Story"/> for <typeparamref name="TComponent"/>.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> or <paramref name="title"/> is null, empty or whitespace.</exception>
    public static Story For<TComponent>(string id, string title)
        where TComponent : class
    {
        return new Story(id, title, typeof(TComponent));
    }
}
