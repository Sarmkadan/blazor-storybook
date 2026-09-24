namespace BlazorStorybook;

/// <summary>
/// A single story: one named rendering state of a Blazor component.
/// </summary>
public interface IStory
{
    /// <summary>Unique identifier of the story, e.g. <c>buttons/primary</c>.</summary>
    string Id { get; }

    /// <summary>Human-readable title shown in the catalog sidebar.</summary>
    string Title { get; }

    /// <summary>The Blazor component type this story renders.</summary>
    Type ComponentType { get; }

    /// <summary>Parameters passed to the component when the story is rendered.</summary>
    IReadOnlyDictionary<string, object?> Parameters { get; }

    /// <summary>Optional free-form tags used for filtering (e.g. <c>form</c>, <c>dark</c>).</summary>
    IReadOnlyCollection<string> Tags { get; }
}
