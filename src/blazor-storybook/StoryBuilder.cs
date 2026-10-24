namespace BlazorStorybook;

/// <summary>
/// Fluent builder for <see cref="IStory"/> instances that render a Blazor component.
/// </summary>
/// <remarks>
/// When no title is set, the title is derived from the last segment of the id:
/// <c>buttons/primary-large</c> becomes <c>Primary large</c>.
/// The builder is mutable and can be reused; each call to <see cref="Build"/> returns a new story.
/// </remarks>
public sealed class StoryBuilder
{
    private readonly string _id;
    private readonly Type _componentType;
    private readonly Dictionary<string, object?> _parameters = new(StringComparer.Ordinal);
    private readonly List<string> _tags = [];
    private string? _title;

    private StoryBuilder(string id, Type componentType)
    {
        _id = id;
        _componentType = componentType;
    }

    /// <summary>
    /// Starts building a story that renders <typeparamref name="TComponent"/>.
    /// </summary>
    /// <typeparam name="TComponent">The Blazor component type this story renders.</typeparam>
    /// <param name="id">Unique identifier of the story, e.g. <c>buttons/primary</c>.</param>
    /// <returns>A new builder for <typeparamref name="TComponent"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="id"/> is <see langword="null"/>.</exception>
    public static StoryBuilder For<TComponent>(string id)
        where TComponent : class
    {
        ArgumentNullException.ThrowIfNull(id);

        return new StoryBuilder(id, typeof(TComponent));
    }

    /// <summary>
    /// Sets the human-readable title shown in the catalog sidebar.
    /// </summary>
    /// <param name="title">The title. Null or whitespace means the title is derived from the id.</param>
    /// <returns>This builder, for chaining.</returns>
    public StoryBuilder WithTitle(string title)
    {
        _title = title;
        return this;
    }

    /// <summary>
    /// Sets a parameter passed to the component. Calling this again with the same name overwrites the earlier value.
    /// </summary>
    /// <param name="name">The parameter name. Must not be null or whitespace.</param>
    /// <param name="value">The parameter value; may be <see langword="null"/>.</param>
    /// <returns>This builder, for chaining.</returns>
    /// <exception cref="ArgumentException"><paramref name="name"/> is null, empty or whitespace.</exception>
    public StoryBuilder WithParameter(string name, object? value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        _parameters[name] = value;
        return this;
    }

    /// <summary>
    /// Sets several parameters. Later entries overwrite earlier ones with the same name.
    /// </summary>
    /// <param name="parameters">The parameters to set.</param>
    /// <returns>This builder, for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">A parameter name is null, empty or whitespace.</exception>
    public StoryBuilder WithParameters(IEnumerable<KeyValuePair<string, object?>> parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);

        foreach (KeyValuePair<string, object?> parameter in parameters)
        {
            WithParameter(parameter.Key, parameter.Value);
        }

        return this;
    }

    /// <summary>
    /// Adds a tag used for filtering in the catalog.
    /// </summary>
    /// <param name="tag">The tag, e.g. <c>form</c>.</param>
    /// <returns>This builder, for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="tag"/> is <see langword="null"/>.</exception>
    public StoryBuilder WithTag(string tag)
    {
        ArgumentNullException.ThrowIfNull(tag);

        _tags.Add(tag);
        return this;
    }

    /// <summary>
    /// Adds several tags used for filtering in the catalog.
    /// </summary>
    /// <param name="tags">The tags to add.</param>
    /// <returns>This builder, for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="tags"/> or one of its elements is <see langword="null"/>.</exception>
    public StoryBuilder WithTags(params string[] tags)
    {
        ArgumentNullException.ThrowIfNull(tags);

        foreach (string tag in tags)
        {
            WithTag(tag);
        }

        return this;
    }

    /// <summary>
    /// Builds the story from the current state of the builder.
    /// </summary>
    /// <returns>A new <see cref="IStory"/>.</returns>
    /// <exception cref="InvalidOperationException">The id is null, empty, whitespace or only slashes.</exception>
    public IStory Build()
    {
        string trimmedId = _id.Trim('/');
        if (string.IsNullOrWhiteSpace(trimmedId))
        {
            throw new InvalidOperationException("Story id must not be empty to build a story.");
        }

        string title = string.IsNullOrWhiteSpace(_title)
            ? DeriveTitle(trimmedId)
            : _title;

        return new Story(trimmedId, title, _componentType, _parameters, _tags);
    }

    private static string DeriveTitle(string id)
    {
        int lastSlash = id.LastIndexOf('/');
        string segment = lastSlash < 0 ? id : id[(lastSlash + 1)..];

        string words = segment.Replace('-', ' ').Replace('_', ' ').Trim();
        if (words.Length == 0)
        {
            return id;
        }

        return char.ToUpperInvariant(words[0]) + words[1..];
    }
}
