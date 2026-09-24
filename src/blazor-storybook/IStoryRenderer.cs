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

/// <summary>Viewport dimensions in CSS pixels.</summary>
/// <param name="Width">Width in pixels.</param>
/// <param name="Height">Height in pixels.</param>
/// <param name="DeviceScaleFactor">Device pixel ratio; 1.0 by default.</param>
public readonly record struct Viewport(int Width, int Height, double DeviceScaleFactor = 1.0)
{
    /// <summary>A common desktop viewport (1280x720).</summary>
    public static Viewport Desktop => new(1280, 720);

    /// <summary>A common mobile viewport (375x812 at 2x).</summary>
    public static Viewport Mobile => new(375, 812, 2.0);
}
