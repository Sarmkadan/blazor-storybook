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
/// Story id segments are split on <c>/</c> and <c>\</c>. The rules are fixed rather than taken from the
/// running platform, so the same id gives the same path everywhere: each segment is lower-cased with the
/// invariant culture; every control character, <c>DEL</c>, and each of <c>" &lt; &gt; | : * ? \ /</c> becomes
/// <c>_</c>; each trailing <c>.</c> or space becomes <c>_</c>; and a segment whose name before its first dot
/// is a Windows device name (<c>con</c>, <c>prn</c>, <c>aux</c>, <c>nul</c>, <c>com1</c>-<c>com9</c>,
/// <c>lpt1</c>-<c>lpt9</c>) is prefixed with <c>_</c>. Ids containing <c>..</c> or a <c>.</c> segment are rejected.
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

        string[] rawSegments = storyId.Split(['/', '\\'], StringSplitOptions.RemoveEmptyEntries);

        if (rawSegments.Contains("."))
        {
            throw new ArgumentException("Story id must not contain a '.' segment.", nameof(storyId));
        }

        string[] segments = rawSegments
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
        char[] chars = segment.ToLowerInvariant().ToCharArray();

        for (int i = 0; i < chars.Length; i++)
        {
            if (chars[i] < ' ' || chars[i] == '\u007F' || "\"<>|:*?\\/".Contains(chars[i]))
            {
                chars[i] = '_';
            }
        }

        // Windows silently strips trailing dots and spaces, so the whole trailing run is replaced.
        for (int i = chars.Length - 1; i >= 0 && (chars[i] == '.' || chars[i] == ' '); i--)
        {
            chars[i] = '_';
        }

        string name = new(chars);

        return IsReservedDeviceName(name) ? "_" + name : name;
    }

    private static bool IsReservedDeviceName(string name)
    {
        int dot = name.IndexOf('.');
        string stem = dot < 0 ? name : name[..dot];

        if (stem is "con" or "prn" or "aux" or "nul")
        {
            return true;
        }

        return stem.Length == 4
            && (stem.StartsWith("com", StringComparison.Ordinal) || stem.StartsWith("lpt", StringComparison.Ordinal))
            && stem[3] is >= '1' and <= '9';
    }
}
