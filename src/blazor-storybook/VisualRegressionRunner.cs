namespace BlazorStorybook;

/// <summary>
/// Captures every story in every configured viewport and compares the screenshots to their approved baselines.
/// </summary>
/// <remarks>
/// <para>
/// A story/viewport pair without a baseline is captured and stored as the new baseline, reported as
/// <see cref="VisualDiffStatus.NewBaseline"/>. Otherwise the screenshot is compared with the baseline:
/// a diff ratio at or below <see cref="StorybookOptions.DiffThreshold"/> passes, anything above fails and
/// the diff image is written through <see cref="IBaselineStore.WriteDiffAsync"/>.
/// </para>
/// <para>
/// Cancellation is checked before every capture, so a run stops between screenshots rather than mid-capture.
/// </para>
/// </remarks>
public sealed class VisualRegressionRunner : IVisualRegressionRunner
{
    private readonly IStoryCatalog _catalog;
    private readonly IStoryRenderer _renderer;
    private readonly IBaselineStore _store;
    private readonly IImageComparer _comparer;
    private readonly StorybookOptions _options;

    /// <summary>
    /// Initializes a new <see cref="VisualRegressionRunner"/>.
    /// </summary>
    /// <param name="catalog">The catalog providing the stories to check.</param>
    /// <param name="renderer">The renderer used to capture screenshots.</param>
    /// <param name="store">The store holding baselines and diff images.</param>
    /// <param name="comparer">The comparer used to measure differences between PNG images.</param>
    /// <param name="options">The options providing viewports and the diff threshold.</param>
    /// <exception cref="ArgumentNullException">Any argument is <see langword="null"/>.</exception>
    public VisualRegressionRunner(
        IStoryCatalog catalog,
        IStoryRenderer renderer,
        IBaselineStore store,
        IImageComparer comparer,
        StorybookOptions options)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(renderer);
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(comparer);
        ArgumentNullException.ThrowIfNull(options);

        _catalog = catalog;
        _renderer = renderer;
        _store = store;
        _comparer = comparer;
        _options = options;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<VisualDiffResult>> RunAsync(CancellationToken cancellationToken = default)
    {
        var results = new List<VisualDiffResult>();

        foreach (var story in _catalog.Stories)
        {
            foreach (var viewport in _options.Viewports)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var actual = await _renderer.CaptureScreenshotAsync(story, viewport, cancellationToken);

                var baseline = await _store.ReadAsync(story.Id, viewport, cancellationToken);

                if (baseline is null)
                {
                    await _store.WriteAsync(story.Id, viewport, actual, cancellationToken);

                    results.Add(new VisualDiffResult(story.Id, viewport, VisualDiffStatus.NewBaseline, 0.0, null));
                    continue;
                }

                var ratio = _comparer.CompareRatio(baseline, actual, out var diffPng);

                if (ratio <= _options.DiffThreshold)
                {
                    results.Add(new VisualDiffResult(story.Id, viewport, VisualDiffStatus.Passed, ratio, null));
                    continue;
                }

                string? diffPath = null;

                if (diffPng is not null)
                {
                    diffPath = await _store.WriteDiffAsync(story.Id, viewport, diffPng, cancellationToken);
                }

                results.Add(new VisualDiffResult(story.Id, viewport, VisualDiffStatus.Failed, ratio, diffPath));
            }
        }

        return results;
    }

    /// <summary>
    /// Replaces the stored baseline for the given story with the current rendering in every configured viewport.
    /// </summary>
    /// <remarks>
    /// <para>
    /// All viewports are captured before any baseline is written. If a capture fails, returns an empty image,
    /// or the token is cancelled, no baseline is touched, so a story's baselines are never left half-approved.
    /// </para>
    /// <para>
    /// Once every capture has succeeded, the baselines are written in viewport order with
    /// <see cref="CancellationToken.None"/>, so a cancellation arriving during the write phase cannot split the set.
    /// </para>
    /// </remarks>
    /// <param name="storyId">The story to approve.</param>
    /// <param name="cancellationToken">Cancellation token, checked before each capture.</param>
    /// <exception cref="ArgumentNullException"><paramref name="storyId"/> is <see langword="null"/>.</exception>
    /// <exception cref="KeyNotFoundException">No story with the given id is registered.</exception>
    /// <exception cref="InvalidOperationException">The renderer returned a null or empty screenshot.</exception>
    public async Task ApproveAsync(string storyId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(storyId);

        var story = _catalog.Find(storyId)
            ?? throw new KeyNotFoundException($"No story with id '{storyId}' is registered.");

        var captures = new List<(Viewport Viewport, byte[] Png)>();

        foreach (var viewport in _options.Viewports)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var screenshot = await _renderer.CaptureScreenshotAsync(story, viewport, cancellationToken);

            if (screenshot is null || screenshot.Length == 0)
            {
                throw new InvalidOperationException(
                    $"Renderer returned an empty screenshot for story '{story.Id}' at {viewport.Width}x{viewport.Height}.");
            }

            captures.Add((viewport, screenshot));
        }

        foreach (var (viewport, png) in captures)
        {
            await _store.WriteAsync(story.Id, viewport, png, CancellationToken.None);
        }
    }
}
