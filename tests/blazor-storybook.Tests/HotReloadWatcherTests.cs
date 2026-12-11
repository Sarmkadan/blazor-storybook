using System.Collections.Concurrent;
using BlazorStorybook;

namespace BlazorStorybook.Tests;

public sealed class HotReloadWatcherTests : IDisposable
{
    private static readonly TimeSpan Debounce = TimeSpan.FromMilliseconds(100);
    private static readonly TimeSpan QuietPeriod = Debounce * 4;

    private readonly string _root = Path.Combine(Path.GetTempPath(), "bs-hotreload-" + Guid.NewGuid().ToString("N"));
    private readonly List<HotReloadWatcher> _watchers = [];

    public HotReloadWatcherTests()
    {
        Directory.CreateDirectory(_root);
    }

    public void Dispose()
    {
        foreach (HotReloadWatcher watcher in _watchers)
        {
            watcher.Dispose();
        }

        Directory.Delete(_root, recursive: true);
    }

    [Fact]
    public void Ctor_NullCatalog_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new HotReloadWatcher(null!, new StorybookOptions()));
    }

    [Fact]
    public void Ctor_NullOptions_Throws()
    {
        var options = new StorybookOptions();
        Assert.Throws<ArgumentNullException>(() => new HotReloadWatcher(new StoryCatalog(options), null!));
    }

    [Fact]
    public void Ctor_NegativeDebounce_ThrowsArgumentOutOfRange()
    {
        var options = new StorybookOptions();
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() =>
            new HotReloadWatcher(new StoryCatalog(options), options, TimeSpan.FromMilliseconds(-1)));

        Assert.Equal("debounce", ex.ParamName);
        Assert.Contains("The debounce period must not be negative.", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Ctor_ZeroDebounce_IsAllowed()
    {
        var options = new StorybookOptions();
        Assert.Null(Record.Exception(() => new HotReloadWatcher(new StoryCatalog(options), options, TimeSpan.Zero)));
    }

    [Fact]
    public void Start_NullArray_Throws()
    {
        var (watcher, _) = CreateWatcher();

        Assert.Throws<ArgumentNullException>(() => watcher.Start((string[])null!));
    }

    [Fact]
    public void Start_NullElement_Throws()
    {
        var (watcher, _) = CreateWatcher();

        Assert.Throws<ArgumentNullException>(() => watcher.Start(_root, null!));
    }

    [Fact]
    public void Start_Twice_ThrowsInvalidOperation()
    {
        var (watcher, _) = CreateWatcher();
        watcher.Start(_root);

        var ex = Assert.Throws<InvalidOperationException>(() => watcher.Start(_root));
        Assert.Contains("already been started", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Start_AfterDispose_ThrowsInvalidOperation()
    {
        var (watcher, _) = CreateWatcher();
        watcher.Dispose();

        var ex = Assert.Throws<InvalidOperationException>(() => watcher.Start(_root));
        Assert.Contains("disposed", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Start_MissingDirectory_IsSkippedWithoutThrowing()
    {
        string missing = Path.Combine(_root, "missing");
        var (watcher, recorder) = CreateWatcher();

        Assert.Null(Record.Exception(() => watcher.Start(missing, _root)));

        string sentinel = Path.Combine(_root, "s.razor");
        await File.WriteAllTextAsync(sentinel, "@page \"/s\"");

        Assert.True(await WaitUntil(() => recorder.Paths.Contains(sentinel)));
    }

    [Fact]
    public async Task Start_HotReloadDisabled_WatchesNothingButSecondStartStillThrows()
    {
        var options = new StorybookOptions { HotReload = false };
        var (watcher, recorder) = CreateWatcher(options);
        watcher.Start(_root);

        await File.WriteAllTextAsync(Path.Combine(_root, "a.razor"), "@page \"/a\"");
        await Task.Delay(QuietPeriod);

        Assert.Equal(0, watcher.TriggerCount);
        Assert.Empty(recorder.Paths);
        Assert.Throws<InvalidOperationException>(() => watcher.Start(_root));
    }

    [Fact]
    public async Task RazorChange_RaisesFileChangedWithFullPath_AndNotifiesCatalogOnce()
    {
        var (watcher, recorder) = CreateWatcher();
        watcher.Start(_root);

        string file = Path.Combine(_root, "Story.razor");
        await File.WriteAllTextAsync(file, "@page \"/story\"");

        Assert.True(await WaitUntil(() => recorder.Paths.Contains(file)));
        Assert.True(await WaitUntil(() => watcher.TriggerCount == 1));
        await Task.Delay(QuietPeriod);

        Assert.Equal(file, Assert.Single(recorder.Paths.Distinct()));
        Assert.Equal(1, watcher.TriggerCount);
        Assert.Equal(1, recorder.CatalogChanges);
    }

    [Theory]
    [InlineData("b.cs")]
    [InlineData("c.css")]
    public async Task CsAndCssChanges_AreReported(string fileName)
    {
        var (watcher, recorder) = CreateWatcher();
        watcher.Start(_root);

        string file = Path.Combine(_root, fileName);
        await File.WriteAllTextAsync(file, "/* change */");

        Assert.True(await WaitUntil(() => recorder.Paths.Contains(file)));
        Assert.True(await WaitUntil(() => watcher.TriggerCount == 1));
    }

    [Fact]
    public async Task OtherExtension_IsIgnored()
    {
        var (watcher, recorder) = CreateWatcher();
        watcher.Start(_root);

        await File.WriteAllTextAsync(Path.Combine(_root, "notes.txt"), "not a story");
        string sentinel = Path.Combine(_root, "s.razor");
        await File.WriteAllTextAsync(sentinel, "@page \"/s\"");

        Assert.True(await WaitUntil(() => recorder.Paths.Contains(sentinel)));
        Assert.True(await WaitUntil(() => watcher.TriggerCount == 1));
        await Task.Delay(QuietPeriod);

        Assert.Equal(sentinel, Assert.Single(recorder.Paths.Distinct()));
        Assert.Equal(1, watcher.TriggerCount);
    }

    [Fact]
    public async Task Subdirectory_IsWatched()
    {
        string deep = Path.Combine(_root, "sub", "deep");
        Directory.CreateDirectory(deep);
        var (watcher, recorder) = CreateWatcher();
        watcher.Start(_root);

        string file = Path.Combine(deep, "d.razor");
        await File.WriteAllTextAsync(file, "@page \"/d\"");

        Assert.True(await WaitUntil(() => recorder.Paths.Contains(file)));
        Assert.True(await WaitUntil(() => watcher.TriggerCount == 1));
    }

    [Fact]
    public async Task BurstOfChanges_IsCoalescedIntoOneTrigger()
    {
        var (watcher, recorder) = CreateWatcher();
        watcher.Start(_root);

        for (int i = 0; i < 5; i++)
        {
            await File.WriteAllTextAsync(Path.Combine(_root, $"burst{i}.razor"), "@page \"/b\"");
            await Task.Delay(10);
        }

        Assert.True(await WaitUntil(() => watcher.TriggerCount >= 1));
        await Task.Delay(QuietPeriod);

        Assert.Equal(1, watcher.TriggerCount);
        Assert.Equal(1, recorder.CatalogChanges);
    }

    [Fact]
    public async Task TwoBurstsSeparatedByQuietPeriod_TriggerTwice()
    {
        var (watcher, recorder) = CreateWatcher();
        watcher.Start(_root);

        await File.WriteAllTextAsync(Path.Combine(_root, "first.razor"), "@page \"/first\"");
        Assert.True(await WaitUntil(() => watcher.TriggerCount == 1));
        await Task.Delay(QuietPeriod);

        await File.WriteAllTextAsync(Path.Combine(_root, "second.razor"), "@page \"/second\"");
        Assert.True(await WaitUntil(() => watcher.TriggerCount == 2));
        await Task.Delay(QuietPeriod);

        Assert.Equal(2, watcher.TriggerCount);
        Assert.Equal(2, recorder.CatalogChanges);
    }

    [Fact]
    public async Task Rename_IsReportedWithNewPath()
    {
        string oldFile = Path.Combine(_root, "old.razor");
        string newFile = Path.Combine(_root, "new.razor");
        await File.WriteAllTextAsync(oldFile, "@page \"/old\"");

        var (watcher, recorder) = CreateWatcher();
        watcher.Start(_root);

        File.Move(oldFile, newFile);

        Assert.True(await WaitUntil(() => recorder.Paths.Contains(newFile)));
        Assert.True(await WaitUntil(() => watcher.TriggerCount >= 1));
    }

    [Fact]
    public void Dispose_Twice_DoesNotThrow()
    {
        var (watcher, _) = CreateWatcher();
        watcher.Start(_root);

        watcher.Dispose();
        Assert.Null(Record.Exception(() => watcher.Dispose()));
    }

    [Fact]
    public async Task AfterDispose_ChangesAreNotReported()
    {
        var (watcher, recorder) = CreateWatcher();
        watcher.Start(_root);
        watcher.Dispose();

        int triggersBefore = watcher.TriggerCount;
        int pathsBefore = recorder.Paths.Count;
        int catalogBefore = recorder.CatalogChanges;

        await File.WriteAllTextAsync(Path.Combine(_root, "a.razor"), "@page \"/a\"");
        await Task.Delay(QuietPeriod);

        Assert.Equal(triggersBefore, watcher.TriggerCount);
        Assert.Equal(pathsBefore, recorder.Paths.Count);
        Assert.Equal(catalogBefore, recorder.CatalogChanges);
    }

    private (HotReloadWatcher Watcher, Recorder Recorder) CreateWatcher(StorybookOptions? options = null)
    {
        options ??= new StorybookOptions();
        var catalog = new StoryCatalog(options);
        var watcher = new HotReloadWatcher(catalog, options, Debounce);
        _watchers.Add(watcher);
        return (watcher, new Recorder(watcher, catalog));
    }

    private static async Task<bool> WaitUntil(Func<bool> condition, int timeoutMs = 5000)
    {
        DateTime deadline = DateTime.UtcNow.AddMilliseconds(timeoutMs);

        while (!condition())
        {
            if (DateTime.UtcNow >= deadline)
            {
                return false;
            }

            await Task.Delay(25);
        }

        return true;
    }

    /// <summary>Collects <see cref="HotReloadWatcher.FileChanged"/> paths and counts <see cref="StoryCatalog.Changed"/> raises.</summary>
    private sealed class Recorder
    {
        private int _catalogChanges;

        public Recorder(HotReloadWatcher watcher, StoryCatalog catalog)
        {
            watcher.FileChanged += (_, path) => Paths.Enqueue(path);
            catalog.Changed += (_, _) => Interlocked.Increment(ref _catalogChanges);
        }

        public ConcurrentQueue<string> Paths { get; } = new();

        public int CatalogChanges => Volatile.Read(ref _catalogChanges);
    }
}
