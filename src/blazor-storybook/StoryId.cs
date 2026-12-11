using System.Text.RegularExpressions;

namespace BlazorStorybook;

/// <summary>
/// Helpers for <see cref="IStory.Id"/> values of the form <c>group/subgroup/name</c>.
/// </summary>
/// <remarks>
/// Ids are normalized to lower-case (invariant culture), with surrounding whitespace and slashes removed
/// and repeated slashes collapsed. A valid id has one or more segments, each matching
/// <c>^[a-z0-9][a-z0-9_-]*$</c>.
/// </remarks>
public static partial class StoryId
{
    /// <summary>
    /// Normalizes an id: trims whitespace, collapses repeated <c>/</c>, strips leading and trailing <c>/</c>,
    /// and lower-cases the result using the invariant culture.
    /// </summary>
    /// <param name="id">The id to normalize.</param>
    /// <returns>The normalized id. Empty when <paramref name="id"/> consists only of whitespace and slashes.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is null, empty or whitespace.</exception>
    public static string Normalize(string id)
    {
        RequireNonBlank(id);

        string collapsed = RepeatedSlashes().Replace(id.Trim(), "/");

        return collapsed.Trim('/').ToLowerInvariant();
    }

    /// <summary>
    /// Determines whether <paramref name="id"/> is a valid story id once normalized.
    /// </summary>
    /// <param name="id">The id to check. <see langword="null"/> is invalid.</param>
    /// <returns>
    /// <see langword="true"/> when the normalized id is non-empty and every segment matches
    /// <c>^[a-z0-9][a-z0-9_-]*$</c>; otherwise <see langword="false"/>.
    /// </returns>
    /// <remarks>
    /// Any non-ASCII character makes the id invalid, even when lower-casing would map it to an ASCII letter
    /// (for example U+212A KELVIN SIGN lower-cases to <c>k</c>). Only ASCII upper-case letters are accepted.
    /// </remarks>
    public static bool IsValid(string? id)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return false;
        }

        if (!System.Text.Ascii.IsValid(id.AsSpan().Trim()))
        {
            return false;
        }

        string normalized = Normalize(id);
        if (normalized.Length == 0)
        {
            return false;
        }

        foreach (string segment in normalized.Split('/'))
        {
            if (segment.Length == 0 || !SegmentPattern().IsMatch(segment))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Splits an id into its normalized segments.
    /// </summary>
    /// <param name="id">The id to split.</param>
    /// <returns>The segments in order, e.g. <c>["buttons", "primary", "large"]</c>. Empty when the normalized id is empty.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is null, empty or whitespace.</exception>
    public static IReadOnlyList<string> Segments(string id)
    {
        string normalized = Normalize(id);

        if (normalized.Length == 0)
        {
            return Array.Empty<string>();
        }

        return normalized.Split('/');
    }

    /// <summary>
    /// Returns the id of the group containing <paramref name="id"/>.
    /// </summary>
    /// <param name="id">The id whose parent to find.</param>
    /// <returns>
    /// The normalized id without its last segment, e.g. <c>buttons/primary</c> for <c>buttons/primary/large</c>;
    /// <see langword="null"/> for a top-level id.
    /// </returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is null, empty or whitespace.</exception>
    public static string? Parent(string id)
    {
        string normalized = Normalize(id);
        int lastSlash = normalized.LastIndexOf('/');

        return lastSlash < 0 ? null : normalized[..lastSlash];
    }

    /// <summary>
    /// Returns the last segment of an id.
    /// </summary>
    /// <param name="id">The id whose name to return.</param>
    /// <returns>
    /// The normalized last segment, e.g. <c>large</c> for <c>buttons/primary/large</c>.
    /// Empty when the normalized id is empty.
    /// </returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is null, empty or whitespace.</exception>
    public static string Name(string id)
    {
        string normalized = Normalize(id);
        int lastSlash = normalized.LastIndexOf('/');

        return normalized[(lastSlash + 1)..];
    }

    /// <summary>
    /// Builds a human-readable title from the name of an id: hyphens and underscores become spaces,
    /// runs of spaces are collapsed, and the first letter is upper-cased.
    /// </summary>
    /// <param name="id">The id to convert, e.g. <c>buttons/primary-large</c>.</param>
    /// <returns>The title for the id's name, e.g. <c>Primary large</c>. Empty when the name is empty.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is null, empty or whitespace.</exception>
    public static string ToDisplayTitle(string id)
    {
        string words = string.Join(
            ' ',
            Name(id).Split(['-', '_'], StringSplitOptions.RemoveEmptyEntries));

        return words.Length == 0
            ? words
            : char.ToUpperInvariant(words[0]) + words[1..];
    }

    private static void RequireNonBlank(string? id)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            throw new ArgumentException("Story id must not be null or whitespace.", nameof(id));
        }
    }

    [GeneratedRegex("^[a-z0-9][a-z0-9_-]*\\z")]
    private static partial Regex SegmentPattern();

    [GeneratedRegex("/{2,}")]
    private static partial Regex RepeatedSlashes();
}
