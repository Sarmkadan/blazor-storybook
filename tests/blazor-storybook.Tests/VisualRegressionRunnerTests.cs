using BlazorStorybook;

namespace BlazorStorybook.Tests;

public sealed class VisualRegressionRunnerTests
{
    private const string StoryId = "buttons/primary";
    private const string OtherStoryId = "buttons/secondary";

    private static readonly byte[] Rendered = [0x89, 0x50, 0x4E, 0x47, 1, 2, 3];
    private static readonly byte[] Baseline = [0x89, 0x50, 0x4E, 0x47, 9, 9, 9];

    private static StorybookOptions CreateOptions(double diffThreshold = 0.001, params Viewport[] viewports)
    {
        var options = new StorybookOptions { DiffThreshold = diffThreshold };

        options.Viewports.Clear();

        foreach (var viewport in viewports.Length > 0 ? viewports : [Viewport.Desktop])
        {
            options.Viewports.Add(viewport);
        }

        return options;
    }

    private static StoryCatalog CreateCatalog(StorybookOptions options, params string[] storyIds)
    {
        var catalog = new StoryCatalog(options);

        foreach (var id in storyIds)
        {
            catalog.Add(new Story(id, id, typeof(object)));
        }

        return catalog;
    }

    private static VisualRegressionRunner CreateRunner(
        StorybookOptions options,
        IStoryCatalog catalog,
        FakeRenderer renderer,
        InMemoryBaselineStore store,
        FakeComparer comparer)
    {
        return new VisualRegressionRunner(catalog, renderer, store, comparer, options);
    }

    [Fact]
    public async Task RunAsync_NoBaseline_ReturnsNewBaselineAndStoresIt()
    {
        var options = CreateOptions();
        var catalog = CreateCatalog(options, StoryId);
        var renderer = new FakeRenderer();
        renderer.Set(StoryId, Rendered);
        var store = new InMemoryBaselineStore();
        var comparer = new FakeComparer(ratio: 0.5);
        var runner = CreateRunner(options, catalog, renderer, store, comparer);

        var results = await runner.RunAsync();

        var result = Assert.Single(results);
        Assert.Equal(StoryId, result.StoryId);
        Assert.Equal(Viewport.Desktop, result.Viewport);
        Assert.Equal(VisualDiffStatus.NewBaseline, result.Status);
        Assert.Equal(0.0, result.DiffRatio);
        Assert.Null(result.DiffImagePath);
        Assert.Equal(Rendered, store.Get(StoryId, Viewport.Desktop));
        Assert.Equal(0, comparer.Calls);
    }

    [Fact]
    public async Task RunAsync_RatioBelowThreshold_Passed()
    {
        var options = CreateOptions(diffThreshold: 0.001);
        var catalog = CreateCatalog(options, StoryId);
        var renderer = new FakeRenderer();
        renderer.Set(StoryId, Rendered);
        var store = new InMemoryBaselineStore();
        store.Seed(StoryId, Viewport.Desktop, Baseline);
        var comparer = new FakeComparer(ratio: 0.0005);
        var runner = CreateRunner(options, catalog, renderer, store, comparer);

        var results = await runner.RunAsync();

        var result = Assert.Single(results);
        Assert.Equal(VisualDiffStatus.Passed, result.Status);
        Assert.Equal(0.0005, result.DiffRatio);
        Assert.Null(result.DiffImagePath);
        Assert.Empty(store.DiffWrites);
        Assert.Equal(Baseline, store.Get(StoryId, Viewport.Desktop));
    }

    [Fact]
    public async Task RunAsync_RatioAboveThreshold_FailedWithDiffPath()
    {
        var options = CreateOptions(diffThreshold: 0.001);
        var catalog = CreateCatalog(options, StoryId);
        var renderer = new FakeRenderer();
        renderer.Set(StoryId, Rendered);
        var store = new InMemoryBaselineStore();
        store.Seed(StoryId, Viewport.Desktop, Baseline);
        var comparer = new FakeComparer(ratio: 0.25);
        var runner = CreateRunner(options, catalog, renderer, store, comparer);

        var results = await runner.RunAsync();

        var result = Assert.Single(results);
        Assert.Equal(VisualDiffStatus.Failed, result.Status);
        Assert.Equal(0.25, result.DiffRatio);
        Assert.NotNull(result.DiffImagePath);
        Assert.Equal(result.DiffImagePath, Assert.Single(store.DiffWrites).Path);
        Assert.Equal(FakeComparer.DiffPng, Assert.Single(store.DiffWrites).Png);
        Assert.Equal(Baseline, store.Get(StoryId, Viewport.Desktop));
    }

    [Fact]
    public async Task RunAsync_ProducesOneResultPerStoryPerViewport()
    {
        var options = CreateOptions(viewports: [Viewport.Desktop, Viewport.Mobile]);
        var catalog = CreateCatalog(options, StoryId, OtherStoryId);
        var renderer = new FakeRenderer();
        renderer.Set(StoryId, Rendered);
        renderer.Set(OtherStoryId, Rendered);
        var store = new InMemoryBaselineStore();
        var comparer = new FakeComparer(ratio: 0.0);
        var runner = CreateRunner(options, catalog, renderer, store, comparer);

        var results = await runner.RunAsync();

        Assert.Equal(4, results.Count);
        Assert.Equal(
            [
                (StoryId, Viewport.Desktop),
                (StoryId, Viewport.Mobile),
                (OtherStoryId, Viewport.Desktop),
                (OtherStoryId, Viewport.Mobile),
            ],
            results.Select(r => (r.StoryId, r.Viewport)));
    }

    [Fact]
    public async Task RunAsync_Cancelled_ThrowsOperationCanceledException()
    {
        var options = CreateOptions();
        var catalog = CreateCatalog(options, StoryId);
        var renderer = new FakeRenderer();
        renderer.Set(StoryId, Rendered);
        var store = new InMemoryBaselineStore();
        var comparer = new FakeComparer(ratio: 0.0);
        var runner = CreateRunner(options, catalog, renderer, store, comparer);
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await Assert.ThrowsAsync<OperationCanceledException>(() => runner.RunAsync(cts.Token));

        Assert.Equal(0, renderer.Captures);
    }

    [Fact]
    public async Task ApproveAsync_OverwritesBaseline()
    {
        var options = CreateOptions();
        var catalog = CreateCatalog(options, StoryId);
        var renderer = new FakeRenderer();
        renderer.Set(StoryId, Rendered);
        var store = new InMemoryBaselineStore();
        store.Seed(StoryId, Viewport.Desktop, Baseline);
        var comparer = new FakeComparer(ratio: 0.0);
        var runner = CreateRunner(options, catalog, renderer, store, comparer);

        await runner.ApproveAsync(StoryId);

        Assert.Equal(Rendered, store.Get(StoryId, Viewport.Desktop));
    }

    [Fact]
    public async Task ApproveAsync_UnknownStory_Throws()
    {
        var options = CreateOptions();
        var catalog = CreateCatalog(options, StoryId);
        var renderer = new FakeRenderer();
        var store = new InMemoryBaselineStore();
        var comparer = new FakeComparer(ratio: 0.0);
        var runner = CreateRunner(options, catalog, renderer, store, comparer);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => runner.ApproveAsync("missing/story"));

        Assert.Equal(0, renderer.Captures);
        Assert.Null(store.Get("missing/story", Viewport.Desktop));
    }

    [Fact]
    public async Task ApproveAsync_SecondViewportCaptureFails_LeavesAllBaselinesUntouched()
    {
        var options = CreateOptions(viewports: [Viewport.Desktop, Viewport.Mobile]);
        var catalog = CreateCatalog(options, StoryId);
        var renderer = new FakeRenderer
        {
            OnCapture = (_, viewport) => viewport == Viewport.Mobile
                ? throw new TimeoutException("Browser timed out.")
                : Rendered,
        };
        renderer.Set(StoryId, Rendered);
        var store = new InMemoryBaselineStore();
        store.Seed(StoryId, Viewport.Desktop, Baseline);
        store.Seed(StoryId, Viewport.Mobile, Baseline);
        var comparer = new FakeComparer(ratio: 0.0);
        var runner = CreateRunner(options, catalog, renderer, store, comparer);

        await Assert.ThrowsAsync<TimeoutException>(() => runner.ApproveAsync(StoryId));

        Assert.Equal(Baseline, store.Get(StoryId, Viewport.Desktop));
        Assert.Equal(Baseline, store.Get(StoryId, Viewport.Mobile));
    }

    [Fact]
    public async Task ApproveAsync_CancelledBetweenCaptures_LeavesAllBaselinesUntouched()
    {
        var options = CreateOptions(viewports: [Viewport.Desktop, Viewport.Mobile]);
        var catalog = CreateCatalog(options, StoryId);
        using var cts = new CancellationTokenSource();
        var renderer = new FakeRenderer
        {
            OnCapture = (_, viewport) =>
            {
                if (viewport == Viewport.Desktop)
                {
                    cts.Cancel();
                }

                return Rendered;
            },
        };
        renderer.Set(StoryId, Rendered);
        var store = new InMemoryBaselineStore();
        store.Seed(StoryId, Viewport.Desktop, Baseline);
        store.Seed(StoryId, Viewport.Mobile, Baseline);
        var comparer = new FakeComparer(ratio: 0.0);
        var runner = CreateRunner(options, catalog, renderer, store, comparer);

        await Assert.ThrowsAsync<OperationCanceledException>(() => runner.ApproveAsync(StoryId, cts.Token));

        Assert.Equal(Baseline, store.Get(StoryId, Viewport.Desktop));
        Assert.Equal(Baseline, store.Get(StoryId, Viewport.Mobile));
    }

    [Fact]
    public async Task ApproveAsync_EmptyScreenshot_ThrowsAndWritesNothing()
    {
        var options = CreateOptions(viewports: [Viewport.Desktop, Viewport.Mobile]);
        var catalog = CreateCatalog(options, StoryId);
        var renderer = new FakeRenderer
        {
            OnCapture = (_, viewport) => viewport == Viewport.Mobile ? Array.Empty<byte>() : Rendered,
        };
        renderer.Set(StoryId, Rendered);
        var store = new InMemoryBaselineStore();
        store.Seed(StoryId, Viewport.Desktop, Baseline);
        store.Seed(StoryId, Viewport.Mobile, Baseline);
        var comparer = new FakeComparer(ratio: 0.0);
        var runner = CreateRunner(options, catalog, renderer, store, comparer);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => runner.ApproveAsync(StoryId));

        Assert.Equal(
            $"Renderer returned an empty screenshot for story '{StoryId}' at {Viewport.Mobile.Width}x{Viewport.Mobile.Height}.",
            exception.Message);
        Assert.Equal(Baseline, store.Get(StoryId, Viewport.Desktop));
        Assert.Equal(Baseline, store.Get(StoryId, Viewport.Mobile));
    }

    [Fact]
    public async Task ApproveAsync_AllCapturesSucceed_WritesEveryViewport()
    {
        var options = CreateOptions(viewports: [Viewport.Desktop, Viewport.Mobile]);
        var catalog = CreateCatalog(options, StoryId);
        var renderer = new FakeRenderer();
        renderer.Set(StoryId, Rendered);
        var store = new InMemoryBaselineStore();
        store.Seed(StoryId, Viewport.Desktop, Baseline);
        store.Seed(StoryId, Viewport.Mobile, Baseline);
        var comparer = new FakeComparer(ratio: 0.0);
        var runner = CreateRunner(options, catalog, renderer, store, comparer);

        await runner.ApproveAsync(StoryId);

        Assert.Equal(Rendered, store.Get(StoryId, Viewport.Desktop));
        Assert.Equal(Rendered, store.Get(StoryId, Viewport.Mobile));
    }

    [Fact]
    public async Task ApproveAsync_NullId_ThrowsArgumentNull()
    {
        var options = CreateOptions();
        var catalog = CreateCatalog(options, StoryId);
        var renderer = new FakeRenderer();
        var store = new InMemoryBaselineStore();
        var comparer = new FakeComparer(ratio: 0.0);
        var runner = CreateRunner(options, catalog, renderer, store, comparer);

        await Assert.ThrowsAsync<ArgumentNullException>(() => runner.ApproveAsync(null!));

        Assert.Equal(0, renderer.Captures);
    }

    /// <summary>Returns a configured PNG per story id, regardless of viewport, unless <see cref="OnCapture"/> is set.</summary>
    private sealed class FakeRenderer : IStoryRenderer
    {
        private readonly Dictionary<string, byte[]> _captures = new(StringComparer.OrdinalIgnoreCase);

        public int Captures { get; private set; }

        /// <summary>Optional hook that replaces the configured PNG for each capture.</summary>
        public Func<IStory, Viewport, byte[]>? OnCapture { get; init; }

        public void Set(string storyId, byte[] png)
        {
            _captures[storyId] = png;
        }

        public Task<string> RenderHtmlAsync(IStory story, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException("HTML rendering is not used by the visual regression runner.");
        }

        public Task<byte[]> CaptureScreenshotAsync(IStory story, Viewport viewport, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            Captures++;

            if (OnCapture is not null)
            {
                return Task.FromResult(OnCapture(story, viewport));
            }

            if (!_captures.TryGetValue(story.Id, out var png))
            {
                throw new KeyNotFoundException($"No screenshot configured for story '{story.Id}'.");
            }

            return Task.FromResult(png);
        }
    }

    /// <summary>Dictionary-backed baseline store keyed by story id and viewport.</summary>
    private sealed class InMemoryBaselineStore : IBaselineStore
    {
        private readonly Dictionary<(string StoryId, Viewport Viewport), byte[]> _baselines = [];
        private readonly List<DiffWrite> _diffWrites = [];

        public IReadOnlyList<DiffWrite> DiffWrites => _diffWrites;

        public void Seed(string storyId, Viewport viewport, byte[] png)
        {
            _baselines[(storyId, viewport)] = png;
        }

        public byte[]? Get(string storyId, Viewport viewport)
        {
            return _baselines.TryGetValue((storyId, viewport), out var png) ? png : null;
        }

        public bool Exists(string storyId, Viewport viewport)
        {
            return _baselines.ContainsKey((storyId, viewport));
        }

        public Task<byte[]?> ReadAsync(string storyId, Viewport viewport, CancellationToken ct = default)
        {
            return Task.FromResult(Get(storyId, viewport));
        }

        public Task WriteAsync(string storyId, Viewport viewport, ReadOnlyMemory<byte> png, CancellationToken ct = default)
        {
            _baselines[(storyId, viewport)] = png.ToArray();
            return Task.CompletedTask;
        }

        public Task<string> WriteDiffAsync(string storyId, Viewport viewport, ReadOnlyMemory<byte> png, CancellationToken ct = default)
        {
            string path = $"diffs/{storyId}@{viewport.Width}x{viewport.Height}.png";
            _diffWrites.Add(new DiffWrite(path, png.ToArray()));
            return Task.FromResult(path);
        }

        public sealed record DiffWrite(string Path, byte[] Png);
    }

    /// <summary>Reports a fixed difference ratio and always produces the same diff image.</summary>
    private sealed class FakeComparer : IImageComparer
    {
        public static readonly byte[] DiffPng = [0x89, 0x50, 0x4E, 0x47, 4, 5, 6];

        private readonly double _ratio;

        public FakeComparer(double ratio)
        {
            _ratio = ratio;
        }

        public int Calls { get; private set; }

        public double CompareRatio(ReadOnlySpan<byte> expectedPng, ReadOnlySpan<byte> actualPng, out byte[]? diffPng)
        {
            Calls++;
            diffPng = DiffPng;
            return _ratio;
        }
    }
}
