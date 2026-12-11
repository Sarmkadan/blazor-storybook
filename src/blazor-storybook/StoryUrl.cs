using System.Globalization;

namespace BlazorStorybook;

/// <summary>
/// Builds and parses catalog URLs for stories and the catalog index under <see cref="StorybookOptions.BasePath"/>.
/// </summary>
/// <remarks>
/// <para>
/// A story URL has the form <c>{BasePath}/story/{id}</c>, e.g. <c>/storybook/story/buttons/primary</c>. Each segment
/// of the id is escaped with <see cref="Uri.EscapeDataString(string)"/> and unescaped again by <see cref="TryParse"/>.
/// A viewport is carried in the query as <c>w</c> and <c>h</c>, plus <c>dpr</c> when the device pixel ratio is not 1.0,
/// e.g. <c>?w=375&amp;h=812&amp;dpr=2</c>.
/// </para>
/// <para>
/// <see cref="StorybookOptions.BasePath"/> is normalized: surrounding whitespace and leading and trailing <c>/</c>
/// are removed, and a single leading <c>/</c> is added back. So <c>storybook/</c>, <c>/storybook</c> and
/// <c>/storybook/</c> are equivalent. An empty base path means the catalog is served at the root, <c>/</c>.
/// </para>
/// </remarks>
public sealed class StoryUrl
{
    /// <summary>
    /// The largest <c>w</c> or <c>h</c> value, in CSS pixels, that <see cref="TryParse"/> accepts from a URL.
    /// </summary>
    public const int MaxViewportDimension = 16384;

    /// <summary>
    /// The smallest <c>dpr</c> value that <see cref="TryParse"/> accepts from a URL.
    /// </summary>
    public const double MinDeviceScaleFactor = 0.1;

    /// <summary>
    /// The largest <c>dpr</c> value that <see cref="TryParse"/> accepts from a URL.
    /// </summary>
    public const double MaxDeviceScaleFactor = 8.0;

    private const string StorySegment = "/story/";

    private readonly string _indexPath;
    private readonly string _storyPrefix;

    /// <summary>
    /// Initializes a new <see cref="StoryUrl"/> for the base path configured in <paramref name="options"/>.
    /// </summary>
    /// <param name="options">The options providing <see cref="StorybookOptions.BasePath"/>. The value is captured at construction.</param>
    /// <exception cref="ArgumentNullException"><paramref name="options"/> is <see langword="null"/>.</exception>
    public StoryUrl(StorybookOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        string segments = (options.BasePath ?? string.Empty).Trim().Trim('/');

        _indexPath = "/" + segments;
        _storyPrefix = (segments.Length == 0 ? string.Empty : _indexPath) + StorySegment;
    }

    /// <summary>
    /// Builds the URL of a story, optionally with the viewport it should be shown in.
    /// </summary>
    /// <param name="storyId">The story id, e.g. <c>buttons/primary</c>. Normalized as by <see cref="StoryId.Normalize(string)"/>.</param>
    /// <param name="viewport">The viewport to encode in the query, or <see langword="null"/> to omit the query.</param>
    /// <returns>
    /// The story URL path, e.g. <c>/storybook/story/buttons/primary</c>, or <c>/storybook/story/buttons/primary?w=375&amp;h=812&amp;dpr=2</c>
    /// for a mobile viewport.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="storyId"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="storyId"/> is not a valid story id, or <paramref name="viewport"/> has non-positive dimensions.
    /// </exception>
    public string ForStory(string storyId, Viewport? viewport = null)
    {
        ArgumentNullException.ThrowIfNull(storyId);

        if (!StoryId.IsValid(storyId))
        {
            throw new ArgumentException($"'{storyId}' is not a valid story id.", nameof(storyId));
        }

        string path = _storyPrefix + string.Join('/', StoryId.Segments(storyId).Select(segment => Uri.EscapeDataString(segment)));

        if (viewport is not { } size)
        {
            return path;
        }

        if (!size.IsValid)
        {
            throw new ArgumentException("Viewport must have positive dimensions and a finite, positive device scale factor.", nameof(viewport));
        }

        string query = string.Create(CultureInfo.InvariantCulture, $"?w={size.Width}&h={size.Height}");

        if (size.DeviceScaleFactor != 1.0)
        {
            query += string.Create(CultureInfo.InvariantCulture, $"&dpr={size.DeviceScaleFactor}");
        }

        return path + query;
    }

    /// <summary>
    /// Builds the URL of the catalog index.
    /// </summary>
    /// <returns>The normalized base path, e.g. <c>/storybook</c>, or <c>/</c> when the catalog is served at the root.</returns>
    public string ForIndex() => _indexPath;

    /// <summary>
    /// Parses a story URL produced by <see cref="ForStory"/> back into its story id and viewport.
    /// </summary>
    /// <param name="pathAndQuery">The URL path, optionally with a query and fragment, e.g. <c>/storybook/story/buttons/primary?w=375&amp;h=812&amp;dpr=2</c>.
    /// A trailing <c>/</c> on the path is tolerated, and a missing query means no viewport.</param>
    /// <param name="storyId">When this method returns <see langword="true"/>, the normalized story id; otherwise <see langword="null"/>.</param>
    /// <param name="viewport">
    /// When this method returns <see langword="true"/>, the viewport from the query, or <see langword="null"/> when the query has no viewport;
    /// otherwise <see langword="null"/>.
    /// </param>
    /// <returns>
    /// <see langword="true"/> when <paramref name="pathAndQuery"/> is a story URL under <see cref="StorybookOptions.BasePath"/>
    /// with a valid id and, if present, a valid viewport; otherwise <see langword="false"/>. The index URL is not a story URL and returns <see langword="false"/>.
    /// </returns>
    /// <remarks>
    /// Viewports from the query are bounded so that a URL cannot request an unbounded screenshot: <c>w</c> and <c>h</c> must be
    /// integers from 1 to <see cref="MaxViewportDimension"/>, and <c>dpr</c> must be from <see cref="MinDeviceScaleFactor"/>
    /// to <see cref="MaxDeviceScaleFactor"/> inclusive. Out-of-range values make the method return <see langword="false"/>.
    /// These limits apply only to parsing; <see cref="ForStory"/> and <see cref="Viewport"/> do not enforce them.
    /// </remarks>
    public bool TryParse(string pathAndQuery, out string? storyId, out Viewport? viewport)
    {
        storyId = null;
        viewport = null;

        if (string.IsNullOrEmpty(pathAndQuery))
        {
            return false;
        }

        string[] withoutFragment = pathAndQuery.Split('#', 2);
        string[] pathAndQueryParts = withoutFragment[0].Split('?', 2);
        string path = pathAndQueryParts[0].TrimEnd('/');

        if (!path.StartsWith(_storyPrefix, StringComparison.Ordinal))
        {
            return false;
        }

        string encodedId = path[_storyPrefix.Length..];
        string decodedId = Uri.UnescapeDataString(encodedId);

        if (!StoryId.IsValid(decodedId))
        {
            return false;
        }

        string? query = pathAndQueryParts.Length == 2 ? pathAndQueryParts[1] : null;

        if (!TryParseViewport(query, out Viewport? parsedViewport))
        {
            return false;
        }

        storyId = StoryId.Normalize(decodedId);
        viewport = parsedViewport;

        return true;
    }

    private static bool TryParseViewport(string? query, out Viewport? viewport)
    {
        viewport = null;

        string? width = null;
        string? height = null;
        string? scale = null;

        foreach (string pair in (query ?? string.Empty).Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            string[] keyValue = pair.Split('=', 2);
            string value = keyValue.Length == 2 ? keyValue[1] : string.Empty;

            switch (keyValue[0])
            {
                case "w":
                    width ??= value;
                    break;
                case "h":
                    height ??= value;
                    break;
                case "dpr":
                    scale ??= value;
                    break;
            }
        }

        if (width is null && height is null)
        {
            return scale is null;
        }

        if (width is null || height is null)
        {
            return false;
        }

        if (!int.TryParse(width, NumberStyles.None, CultureInfo.InvariantCulture, out int w) || w <= 0 || w > MaxViewportDimension)
        {
            return false;
        }

        if (!int.TryParse(height, NumberStyles.None, CultureInfo.InvariantCulture, out int h) || h <= 0 || h > MaxViewportDimension)
        {
            return false;
        }

        double dpr = 1.0;

        if (scale is not null
            && (!double.TryParse(scale, NumberStyles.Float, CultureInfo.InvariantCulture, out dpr)
                || dpr < MinDeviceScaleFactor
                || dpr > MaxDeviceScaleFactor))
        {
            return false;
        }

        viewport = new Viewport(w, h, dpr);

        return true;
    }
}
