namespace BlazorStorybook;

/// <summary>
/// Renders a story to static HTML outside of a browser, used for snapshots and visual regression.
/// </summary>
public interface IStoryRenderer
{
    /// <summary>Renders the story to an HTML fragment.</summary>
    /// <param name="story">The story to render.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The rendered HTML markup.</returns>
    Task<string> RenderHtmlAsync(IStory story, CancellationToken cancellationToken = default);

    /// <summary>Renders the story and captures a raster screenshot via a headless browser.</summary>
    /// <param name="story">The story to render.</param>
    /// <param name="viewport">Viewport size for the capture.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>PNG-encoded image bytes.</returns>
    Task<byte[]> CaptureScreenshotAsync(IStory story, Viewport viewport, CancellationToken cancellationToken = default);
}

/// <summary>
/// Viewport dimensions in CSS pixels.
/// <para>
/// <c>default(Viewport)</c> is invalid because <see cref="Width"/> and <see cref="Height"/>
/// are zero. Always construct with explicit positive dimensions.
/// </para>
/// </summary>
public readonly record struct Viewport
{
    /// <summary>Width in pixels.</summary>
    public int Width { get; }

    /// <summary>Height in pixels.</summary>
    public int Height { get; }

    /// <summary>Device pixel ratio; 1.0 by default.</summary>
    public double DeviceScaleFactor { get; }

    /// <summary>
    /// Initializes a new <see cref="Viewport"/> with the specified dimensions.
    /// </summary>
    /// <param name="Width">Width in pixels. Must be greater than zero.</param>
    /// <param name="Height">Height in pixels. Must be greater than zero.</param>
    /// <param name="DeviceScaleFactor">Device pixel ratio; 1.0 by default. Must be greater than zero and finite.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="Width"/> or <paramref name="Height"/> is less than or equal to zero,
    /// or when <paramref name="DeviceScaleFactor"/> is less than or equal to zero, NaN, or infinite.
    /// </exception>
    public Viewport(int Width, int Height, double DeviceScaleFactor = 1.0)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(Width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(Height);

        if (DeviceScaleFactor <= 0 || !double.IsFinite(DeviceScaleFactor))
        {
            throw new ArgumentOutOfRangeException(nameof(DeviceScaleFactor), DeviceScaleFactor,
                "DeviceScaleFactor must be greater than zero and finite.");
        }

        this.Width = Width;
        this.Height = Height;
        this.DeviceScaleFactor = DeviceScaleFactor;
    }

    /// <summary>
    /// Returns <see langword="true"/> when this instance was constructed with valid positive dimensions;
    /// <see langword="false"/> for <c>default(Viewport)</c>.
    /// </summary>
    public bool IsValid => Width > 0 && Height > 0 && DeviceScaleFactor > 0 && double.IsFinite(DeviceScaleFactor);

    /// <summary>A common desktop viewport (1280x720).</summary>
    public static Viewport Desktop => new(1280, 720);

    /// <summary>A common mobile viewport (375x812 at 2x).</summary>
    public static Viewport Mobile => new(375, 812, 2.0);
}
