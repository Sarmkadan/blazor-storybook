namespace BlazorStorybook;

/// <summary>
/// Immutable filter used by the sidebar search to narrow the stories of an <see cref="IStoryCatalog"/>.
/// </summary>
/// <remarks>
/// All criteria are optional; a story matches only if it satisfies every criterion that is set.
/// A criterion that is <see langword="null"/>, empty or whitespace is ignored.
/// </remarks>
public sealed record StoryFilter
{
    private string? _idPrefix;

    /// <summary>
    /// Gets a filter without criteria. It matches every story.
    /// </summary>
    public static StoryFilter Empty { get; } = new();

    /// <summary>
    /// Gets the text to search for. A story matches when its <see cref="IStory.Id"/> or
    /// <see cref="IStory.Title"/> contains this text, compared with <see cref="StringComparison.OrdinalIgnoreCase"/>.
    /// </summary>
    public string? Text { get; init; }

    /// <summary>
    /// Gets the tags a story must have. A story matches only when it has all of them,
    /// compared case-insensitively. <see langword="null"/> or an empty collection means no tag constraint.
    /// </summary>
    public IReadOnlyCollection<string>? Tags { get; init; }

    /// <summary>
    /// Gets the group path a story must belong to, compared case-insensitively by whole path segments.
    /// <c>buttons</c> matches <c>buttons</c> and <c>buttons/primary</c> but not <c>buttons-legacy/old</c>,
    /// and a partial segment such as <c>but</c> matches nothing. Use <see cref="Text"/> for free-text matching.
    /// </summary>
    /// <remarks>
    /// Surrounding whitespace, leading and trailing <c>/</c> characters and repeated <c>/</c> separators are removed
    /// on assignment, so <c>buttons/</c> is stored as <c>buttons</c> and <c>forms//inputs</c> as <c>forms/inputs</c>.
    /// The stored casing is kept. A prefix that is empty after normalization means no constraint.
    /// </remarks>
    public string? IdPrefix
    {
        get => _idPrefix;
        init
        {
            string? trimmed = value?.Trim().Trim('/');
            _idPrefix = trimmed is null
                ? null
                : string.Join('/', trimmed.Split('/', StringSplitOptions.RemoveEmptyEntries));
        }
    }

    /// <summary>
    /// Gets the Blazor component type a story must render. A story matches only on an exact type match.
    /// </summary>
    public Type? ComponentType { get; init; }

    /// <summary>
    /// Gets a value indicating whether this filter has no active criteria, in which case it matches every story.
    /// </summary>
    public bool IsEmpty =>
        string.IsNullOrWhiteSpace(Text)
        && (Tags is null || Tags.Count == 0)
        && string.IsNullOrEmpty(IdPrefix)
        && ComponentType is null;

    /// <summary>
    /// Determines whether a story satisfies every active criterion of this filter.
    /// </summary>
    /// <param name="story">The story to check.</param>
    /// <returns><see langword="true"/> when the story matches; otherwise <see langword="false"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="story"/> is <see langword="null"/>.</exception>
    public bool Matches(IStory story)
    {
        ArgumentNullException.ThrowIfNull(story);

        if (!string.IsNullOrWhiteSpace(Text)
            && !story.Id.Contains(Text, StringComparison.OrdinalIgnoreCase)
            && !story.Title.Contains(Text, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (Tags is { Count: > 0 } && !Tags.All(tag => story.Tags.Contains(tag, StringComparer.OrdinalIgnoreCase)))
        {
            return false;
        }

        if (!string.IsNullOrEmpty(IdPrefix))
        {
            ReadOnlySpan<char> id = story.Id.AsSpan().Trim('/');
            ReadOnlySpan<char> prefix = IdPrefix.AsSpan();
            bool withinGroup = id.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
                && (id.Length == prefix.Length || id[prefix.Length] == '/');

            if (!withinGroup)
            {
                return false;
            }
        }

        return ComponentType is null || story.ComponentType == ComponentType;
    }

    /// <summary>
    /// Returns the stories that match this filter, preserving their order.
    /// </summary>
    /// <param name="stories">The stories to filter, typically <see cref="IStoryCatalog.Stories"/>.</param>
    /// <returns>A lazily evaluated sequence of the matching stories.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="stories"/> is <see langword="null"/>.</exception>
    /// <remarks>
    /// The sequence is evaluated lazily, so the source is not enumerated until the result is.
    /// </remarks>
    public IEnumerable<IStory> Apply(IEnumerable<IStory> stories)
    {
        ArgumentNullException.ThrowIfNull(stories);

        return stories.Where(Matches);
    }
}
