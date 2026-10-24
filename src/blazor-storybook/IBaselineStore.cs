namespace BlazorStorybook;

/// <summary>
/// Stores approved screenshot baselines and the diff images written for failed comparisons,
/// keyed by story id and viewport.
/// </summary>
public interface IBaselineStore
{
    /// <summary>Determines whether an approved baseline exists for a story in a viewport.</summary>
    /// <param name="storyId">The story id, e.g. <c>buttons/primary</c>.</param>
    /// <param name="viewport">The viewport the baseline was captured in.</param>
    /// <returns><see langword="true"/> when a baseline file exists; otherwise <see langword="false"/>.</returns>
    /// <exception cref="ArgumentException"><paramref name="storyId"/> or <paramref name="viewport"/> is not valid.</exception>
    bool Exists(string storyId, Viewport viewport);

    /// <summary>Reads the approved baseline for a story in a viewport.</summary>
    /// <param name="storyId">The story id, e.g. <c>buttons/primary</c>.</param>
    /// <param name="viewport">The viewport the baseline was captured in.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The PNG bytes of the baseline, or <see langword="null"/> when no baseline exists.</returns>
    /// <exception cref="ArgumentException"><paramref name="storyId"/> or <paramref name="viewport"/> is not valid.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="ct"/> was canceled.</exception>
    Task<byte[]?> ReadAsync(string storyId, Viewport viewport, CancellationToken ct = default);

    /// <summary>Writes or replaces the approved baseline for a story in a viewport.</summary>
    /// <param name="storyId">The story id, e.g. <c>buttons/primary</c>.</param>
    /// <param name="viewport">The viewport the screenshot was captured in.</param>
    /// <param name="png">PNG-encoded image bytes to store.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>A task that completes when the baseline has been written.</returns>
    /// <exception cref="ArgumentException"><paramref name="storyId"/> or <paramref name="viewport"/> is not valid.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="ct"/> was canceled.</exception>
    Task WriteAsync(string storyId, Viewport viewport, ReadOnlyMemory<byte> png, CancellationToken ct = default);

    /// <summary>Writes the diff image for a story in a viewport that failed comparison.</summary>
    /// <param name="storyId">The story id, e.g. <c>buttons/primary</c>.</param>
    /// <param name="viewport">The viewport the screenshot was captured in.</param>
    /// <param name="png">PNG-encoded diff image bytes to store.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The path the diff image was written to.</returns>
    /// <exception cref="ArgumentException"><paramref name="storyId"/> or <paramref name="viewport"/> is not valid.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="ct"/> was canceled.</exception>
    Task<string> WriteDiffAsync(string storyId, Viewport viewport, ReadOnlyMemory<byte> png, CancellationToken ct = default);
}
