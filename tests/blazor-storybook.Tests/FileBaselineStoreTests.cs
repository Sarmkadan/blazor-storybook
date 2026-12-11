using BlazorStorybook;

namespace BlazorStorybook.Tests;

public sealed class FileBaselineStoreTests : IDisposable
{
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3];

    private readonly string _root = Path.Combine(Path.GetTempPath(), "bs-baseline-" + Guid.NewGuid().ToString("N"));
    private readonly FileBaselineStore _store;

    public FileBaselineStoreTests()
    {
        _store = new FileBaselineStore(new StorybookOptions
        {
            BaselineDirectory = Path.Combine(_root, "baselines"),
            DiffOutputDirectory = Path.Combine(_root, "diffs"),
        });
    }

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    [Fact]
    public void Constructor_NullOptions_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new FileBaselineStore(null!));
    }

    [Fact]
    public void Exists_NoBaseline_ReturnsFalse()
    {
        Assert.False(_store.Exists("buttons/primary", Viewport.Desktop));
    }

    [Fact]
    public async Task ReadAsync_NoBaseline_ReturnsNull()
    {
        byte[]? bytes = await _store.ReadAsync("buttons/primary", Viewport.Desktop);

        Assert.Null(bytes);
    }

    [Fact]
    public async Task WriteAsync_ThenReadAsync_RoundTripsBytes()
    {
        await _store.WriteAsync("buttons/primary", Viewport.Desktop, Png);

        Assert.True(_store.Exists("buttons/primary", Viewport.Desktop));
        Assert.Equal(Png, await _store.ReadAsync("buttons/primary", Viewport.Desktop));
    }

    [Fact]
    public async Task WriteAsync_CreatesNestedDirectoriesAndUsesResolverPath()
    {
        await _store.WriteAsync("buttons/primary", Viewport.Desktop, Png);

        string expected = Path.Combine(_root, "baselines", "buttons", "primary.1280x720@1x.png");
        Assert.True(File.Exists(expected));
    }

    [Fact]
    public async Task WriteAsync_Existing_ReplacesContentAndLeavesNoTempFile()
    {
        await _store.WriteAsync("buttons/primary", Viewport.Desktop, Png);
        byte[] updated = [9, 8, 7];

        await _store.WriteAsync("buttons/primary", Viewport.Desktop, updated);

        Assert.Equal(updated, await _store.ReadAsync("buttons/primary", Viewport.Desktop));
        string path = Path.Combine(_root, "baselines", "buttons", "primary.1280x720@1x.png");
        Assert.False(File.Exists(path + ".tmp"));
    }

    [Fact]
    public async Task WriteAsync_DifferentViewports_AreStoredSeparately()
    {
        await _store.WriteAsync("cards/info", Viewport.Desktop, Png);

        Assert.False(_store.Exists("cards/info", Viewport.Mobile));
        Assert.Null(await _store.ReadAsync("cards/info", Viewport.Mobile));
    }

    [Fact]
    public async Task WriteDiffAsync_WritesUnderDiffDirectoryAndReturnsPath()
    {
        string path = await _store.WriteDiffAsync("buttons/primary", Viewport.Mobile, Png);

        string expected = Path.Combine(_root, "diffs", "buttons", "primary.375x812@2x.png");
        Assert.Equal(expected, path);
        Assert.Equal(Png, await File.ReadAllBytesAsync(path));
    }

    [Fact]
    public async Task WriteDiffAsync_DoesNotCreateBaseline()
    {
        await _store.WriteDiffAsync("buttons/primary", Viewport.Desktop, Png);

        Assert.False(_store.Exists("buttons/primary", Viewport.Desktop));
    }

    [Fact]
    public async Task WriteAsync_CanceledToken_Throws()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => _store.WriteAsync("buttons/primary", Viewport.Desktop, Png, cts.Token));

        Assert.False(_store.Exists("buttons/primary", Viewport.Desktop));
    }

    [Fact]
    public async Task WriteAsync_ConcurrentWritersSameStory_AllSucceedAndFileIsOneCompletePayload()
    {
        const int writers = 32;
        const int size = 64 * 1024;
        byte[][] payloads = Enumerable.Range(0, writers)
            .Select(i => Enumerable.Repeat((byte)i, size).ToArray())
            .ToArray();

        Task[] tasks = payloads
            .Select(p => Task.Run(() => _store.WriteAsync("buttons/primary", Viewport.Desktop, p)))
            .ToArray();
        await Task.WhenAll(tasks);

        byte[]? bytes = await _store.ReadAsync("buttons/primary", Viewport.Desktop);
        Assert.NotNull(bytes);
        Assert.Equal(size, bytes.Length);
        byte first = bytes[0];
        Assert.InRange(first, (byte)0, (byte)(writers - 1));
        Assert.All(bytes, b => Assert.Equal(first, b));
    }

    [Fact]
    public async Task WriteAsync_ConcurrentWriters_LeaveNoTempFiles()
    {
        Task[] tasks = Enumerable.Range(0, 32)
            .Select(i => Task.Run(() => _store.WriteAsync("buttons/primary", Viewport.Desktop, Enumerable.Repeat((byte)i, 4096).ToArray())))
            .ToArray();
        await Task.WhenAll(tasks);

        Assert.Empty(Directory.EnumerateFiles(_root, "*.tmp", SearchOption.AllDirectories));
    }

    [Fact]
    public async Task WriteAsync_Cancelled_LeavesNoTempFileAndKeepsExistingBaseline()
    {
        byte[] existing = [4, 5, 6];
        await _store.WriteAsync("buttons/primary", Viewport.Desktop, existing);

        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => _store.WriteAsync("buttons/primary", Viewport.Desktop, Png, cts.Token));

        Assert.Equal(existing, await _store.ReadAsync("buttons/primary", Viewport.Desktop));
        Assert.Empty(Directory.EnumerateFiles(_root, "*.tmp", SearchOption.AllDirectories));
    }

    [Fact]
    public async Task WriteAsync_StaleLegacyTempFile_DoesNotBreakWrite()
    {
        string baseline = Path.Combine(_root, "baselines", "buttons", "primary.1280x720@1x.png");
        Directory.CreateDirectory(Path.GetDirectoryName(baseline)!);
        await File.WriteAllBytesAsync(baseline + ".tmp", [0xFF, 0xFE, 0xFD]);

        await _store.WriteAsync("buttons/primary", Viewport.Desktop, Png);

        Assert.Equal(Png, await _store.ReadAsync("buttons/primary", Viewport.Desktop));
    }

    [Fact]
    public async Task WriteDiffAsync_ConcurrentWriters_AllSucceed()
    {
        const int writers = 16;
        const int size = 64 * 1024;

        Task<string>[] tasks = Enumerable.Range(0, writers)
            .Select(i => Task.Run(() => _store.WriteDiffAsync("buttons/primary", Viewport.Desktop, Enumerable.Repeat((byte)i, size).ToArray())))
            .ToArray();
        string[] paths = await Task.WhenAll(tasks);

        Assert.All(paths, p => Assert.Equal(paths[0], p));
        byte[] bytes = await File.ReadAllBytesAsync(paths[0]);
        Assert.Equal(size, bytes.Length);
        byte first = bytes[0];
        Assert.InRange(first, (byte)0, (byte)(writers - 1));
        Assert.All(bytes, b => Assert.Equal(first, b));
    }

    [Fact]
    public void Exists_InvalidStoryId_Throws()
    {
        Assert.Throws<ArgumentException>(() => _store.Exists("../escape", Viewport.Desktop));
    }
}
