namespace BlazorStorybook;

/// <summary>
/// Compares freshly captured story screenshots against approved baselines.
/// </summary>
public interface IVisualRegressionRunner
{
    /// <summary>
    /// Captures every story in the catalog and compares it to its stored baseline.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>One result per story/viewport pair.</returns>
    Task<IReadOnlyList<VisualDiffResult>> RunAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Replaces the stored baseline for the given story with the current rendering.
    /// </summary>
    /// <param name="storyId">The story to approve.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task ApproveAsync(string storyId, CancellationToken cancellationToken = default);
}

/// <summary>Outcome of a single baseline comparison.</summary>
/// <param name="StoryId">Id of the compared story.</param>
/// <param name="Viewport">Viewport used for the capture.</param>
/// <param name="Status">Comparison verdict.</param>
/// <param name="DiffRatio">Fraction of differing pixels in the range 0..1; 0 when no baseline exists.</param>
/// <param name="DiffImagePath">Path to a generated diff image, if one was written.</param>
public sealed record VisualDiffResult(
    string StoryId,
    Viewport Viewport,
    VisualDiffStatus Status,
    double DiffRatio,
    string? DiffImagePath);

/// <summary>Verdict of a visual comparison.</summary>
public enum VisualDiffStatus
{
    /// <summary>Rendering matches the baseline within the configured threshold.</summary>
    Passed,

    /// <summary>Rendering differs from the baseline beyond the configured threshold.</summary>
    Failed,

    /// <summary>No baseline exists yet; a new one was (or should be) created.</summary>
    NewBaseline,
}
