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
public sealed record VisualDiffResult
{
    /// <summary>Id of the compared story.</summary>
    public string StoryId { get; }

    /// <summary>Viewport used for the capture.</summary>
    public Viewport Viewport { get; }

    /// <summary>Comparison verdict.</summary>
    public VisualDiffStatus Status { get; }

    /// <summary>Fraction of differing pixels in the range 0..1; 0 when no baseline exists.</summary>
    public double DiffRatio { get; }

    /// <summary>Path to a generated diff image, if one was written.</summary>
    public string? DiffImagePath { get; }

    /// <summary>
    /// Initializes a new <see cref="VisualDiffResult"/> and validates its values.
    /// </summary>
    /// <param name="StoryId">Id of the compared story. Must not be null or whitespace.</param>
    /// <param name="Viewport">Viewport used for the capture.</param>
    /// <param name="Status">Comparison verdict. Must be a defined <see cref="VisualDiffStatus"/> value.</param>
    /// <param name="DiffRatio">Fraction of differing pixels. Must be within 0..1 inclusive and not NaN.
    /// Must be 0 when <paramref name="Status"/> is <see cref="VisualDiffStatus.NewBaseline"/>.</param>
    /// <param name="DiffImagePath">Path to a generated diff image, if one was written.</param>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="StoryId"/> is null, empty, or whitespace,
    /// or when <paramref name="Status"/> is <see cref="VisualDiffStatus.NewBaseline"/> and <paramref name="DiffRatio"/> is not 0.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="DiffRatio"/> is NaN or outside 0..1,
    /// or when <paramref name="Status"/> is not a defined <see cref="VisualDiffStatus"/> value.
    /// </exception>
    public VisualDiffResult(
        string StoryId,
        Viewport Viewport,
        VisualDiffStatus Status,
        double DiffRatio,
        string? DiffImagePath)
    {
        if (string.IsNullOrWhiteSpace(StoryId))
        {
            throw new ArgumentException("StoryId must not be null or whitespace.", nameof(StoryId));
        }

        if (double.IsNaN(DiffRatio) || DiffRatio < 0 || DiffRatio > 1)
        {
            throw new ArgumentOutOfRangeException(nameof(DiffRatio), DiffRatio,
                "DiffRatio must be within 0..1 inclusive and not NaN.");
        }

        if (!Enum.IsDefined(Status))
        {
            throw new ArgumentOutOfRangeException(nameof(Status), Status,
                "Status must be a defined VisualDiffStatus value.");
        }

        if (Status == VisualDiffStatus.NewBaseline && DiffRatio != 0)
        {
            throw new ArgumentException("DiffRatio must be 0 when Status is NewBaseline.", nameof(DiffRatio));
        }

        this.StoryId = StoryId;
        this.Viewport = Viewport;
        this.Status = Status;
        this.DiffRatio = DiffRatio;
        this.DiffImagePath = DiffImagePath;
    }

    /// <summary>Deconstructs the result into its components, in declaration order.</summary>
    /// <param name="StoryId">Id of the compared story.</param>
    /// <param name="Viewport">Viewport used for the capture.</param>
    /// <param name="Status">Comparison verdict.</param>
    /// <param name="DiffRatio">Fraction of differing pixels.</param>
    /// <param name="DiffImagePath">Path to a generated diff image, if one was written.</param>
    public void Deconstruct(
        out string StoryId,
        out Viewport Viewport,
        out VisualDiffStatus Status,
        out double DiffRatio,
        out string? DiffImagePath)
    {
        StoryId = this.StoryId;
        Viewport = this.Viewport;
        Status = this.Status;
        DiffRatio = this.DiffRatio;
        DiffImagePath = this.DiffImagePath;
    }
}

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
