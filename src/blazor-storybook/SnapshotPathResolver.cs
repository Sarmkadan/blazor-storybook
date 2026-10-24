using System.Globalization;

namespace BlazorStorybook;

/// <summary>
/// Maps a story and viewport to the file paths of its screenshot baseline and diff image.
/// </summary>
/// <remarks>
/// <para>
/// Paths follow the pattern <c>{root}/{group}/{subgroup}/{name}.{width}x{height}@{scale}x.png</c>,
/// e.g. <c>__snapshots__/buttons/primary.1280x720@1x.png</c>. Every story id segment except the last
/// becomes a sub-directory; the last segment becomes the file name.
/// </para>
/// <para>
/// Story id segments are split on <c>/</c> and <c>\</c> so that the layout is the same on every platform,
/// and each segment has every <see cref="Path.GetInvalidFileNameChars"/> character replaced by <c>_</c>.
/// Ids containing <c>..</c> are rejected.
/// </para>
/// </remarks>
public sealed class SnapshotPathResolver
{
    private readonly string _baselineDirectory;
    private readonly string _diffOutputDirectory;

    /// <summary>
    /// Initializes a new <see cref="SnapshotPathResolver"/> from the directories configured in <paramref name="options"/>.
    /// </summary>
    /// <param name="options">The options providing <see cref="StorybookOptions.BaselineDirectory"/> and
    /// <see cref="StorybookOptions.DiffOutputDirectory"/>. The directory values are captured at construction.</param>
    /// <exception cref="ArgumentNullException"><paramref name="options"/> is <see langword="null"/>.</exception>
    public SnapshotPathResolver(StorybookOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        _baselineDirectory = options.BaselineDirectory;
        _diffOutputDirectory = options.DiffOutputDirectory;
    }

    /// <summary>
    /// Gets the path of the approved baseline screenshot for a story in a viewport.
    /// </summary>
    /// <param name="storyId">The story id, e.g. <c>buttons/primary</c>.</param>
    /// <param name="viewport">The viewport the screenshot was captured in.</param>
    /// <returns>
    /// The path under <see cref="StorybookOptions.BaselineDirectory"/>, e.g.
    /// <c>__snapshots__/buttons/primary.1280x720@1x.png</c>.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="storyId"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="storyId"/> is empty or whitespace, contains <c>..</c>, or <paramref name="viewport"/> is not valid.
    /// </exception>
    public string GetBaselinePath(string storyId, Viewport viewport)
    {
        return BuildPath(_baselineDirectory, storyId, viewport);
    }

    /// <summary>
    /// Gets the path of the diff image written when a story in a viewport fails comparison.
    /// </summary>
    /// <param name="storyId">The story id, e.g. <c>buttons/primary</c>.</param>
    /// <param name="viewport">The viewport the screenshot was captured in.</param>
    /// <returns>
    /// The path under <see cref="StorybookOptions.DiffOutputDirectory"/>, e.g.
    /// <c>__snapshots__/__diff__/buttons/primary.1280x720@1x.png</c>.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="storyId"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="storyId"/> is empty or whitespace, contains <c>..</c>, or <paramref name="viewport"/> is not valid.
    /// </exception>
    public string GetDiffPath(string storyId, Viewport viewport)
    {
        return BuildPath(_diffOutputDirectory, storyId, viewport);
    }

    /// <summary>
    /// Gets the viewport part of a snapshot file name: <c>{width}x{height}@{scale}x</c>.
    /// </summary>
    /// <param name="viewport">The viewport to describe.</param>
    /// <returns>
    /// The suffix, e.g. <c>1280x720@1x</c> or <c>375x812@2x</c>. The device scale factor is formatted
    /// with the invariant culture and without a trailing <c>.0</c>.
    /// </returns>
    /// <exception cref="ArgumentException"><paramref name="viewport"/> is not valid (for example <c>default(Viewport)</c>).</exception>
    public string GetViewportSuffix(Viewport viewport)
    {
        if (!viewport.IsValid)
        {
            throw new ArgumentException("Viewport must have positive dimensions and a finite device scale factor.", nameof(viewport));
        }

        string scale = viewport.DeviceScaleFactor.ToString("R", CultureInfo.InvariantCulture);

        return $"{viewport.Width.ToString(CultureInfo.InvariantCulture)}x{viewport.Height.ToString(CultureInfo.InvariantCulture)}@{scale}x";
    }

    private string BuildPath(string root, string storyId, Viewport viewport)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(storyId);

        if (storyId.Contains("..", StringComparison.Ordinal))
        {
            throw new ArgumentException("Story id must not contain '..'.", nameof(storyId));
        }

        string[] segments = storyId
            .Split(['/', '\\'], StringSplitOptions.RemoveEmptyEntries)
            .Select(SanitizeSegment)
            .ToArray();

        if (segments.Length == 0)
        {
            throw new ArgumentException("Story id must contain at least one segment.", nameof(storyId));
        }

        string fileName = $"{segments[^1]}.{GetViewportSuffix(viewport)}.png";

        string[] parts = [root, .. segments[..^1], fileName];

        return Path.Combine(parts);
    }

    private static string SanitizeSegment(string segment)
    {
        // Each invalid file name character becomes a single underscore.
        return string.Join('_', segment.Split(Path.GetInvalidFileNameChars()));
    }
}
