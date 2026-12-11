using System.Collections.Concurrent;
using BlazorStorybook;

namespace BlazorStorybook.Tests;

public sealed class HotReloadWatcherIgnoreTests : IDisposable
{
    private static readonly TimeSpan Debounce = TimeSpan.FromMilliseconds(50);

    private readonly string _root = Path.Combine(Path.GetTempPath(), "bs-hotreload-ignore-" + Guid.NewGuid().ToString("N"));

    public HotReloadWatcherIgnoreTests()
    {
        Directory.CreateDirectory(_root);
    }

    public void Dispose()
    {
        Directory.Delete(_root, recursive: true);
    }

    [Fact]
    public async Task ChangeInObj_IsIgnored()
    {
        string objDir = Path.Combine(_root, "obj", "Debug");
        string srcDir = Path.Combine(_root, "src");
        Directory.CreateDirectory(objDir);
        Directory.CreateDirectory(srcDir);

        var options = new StorybookOptions();
        using var watcher = new HotReloadWatcher(new StoryCatalog(options), options, Debounce);
        ConcurrentQueue<string> reported = Collect(watcher);
        watcher.Start(_root);

        await File.WriteAllTextAsync(Path.Combine(objDir, "x.g.cs"), "// generated");
        await File.WriteAllTextAsync(Path.Combine(srcDir, "Real.razor"), "@page \"/real\"");

        Assert.True(await WaitUntil(() => reported.Any(p => p.EndsWith("Real.razor", StringComparison.Ordinal))));
        Assert.True(await WaitUntil(() => watcher.TriggerCount == 1));
        Assert.DoesNotContain(reported, p => p.Contains("x.g.cs", StringComparison.Ordinal));
        Assert.Equal(1, watcher.TriggerCount);
    }

    [Fact]
    public async Task ChangeInBin_IsIgnored()
    {
        string binDir = Path.Combine(_root, "bin");
        string srcDir = Path.Combine(_root, "src");
        Directory.CreateDirectory(binDir);
        Directory.CreateDirectory(srcDir);

        var options = new StorybookOptions();
        using var watcher = new HotReloadWatcher(new StoryCatalog(options), options, Debounce);
        ConcurrentQueue<string> reported = Collect(watcher);
        watcher.Start(_root);

        await File.WriteAllTextAsync(Path.Combine(binDir, "app.styles.css"), "body {}");
        await File.WriteAllTextAsync(Path.Combine(srcDir, "Real.razor"), "@page \"/real\"");

        Assert.True(await WaitUntil(() => reported.Any(p => p.EndsWith("Real.razor", StringComparison.Ordinal))));
        Assert.True(await WaitUntil(() => watcher.TriggerCount == 1));
        Assert.DoesNotContain(reported, p => p.Contains("app.styles.css", StringComparison.Ordinal));
    }

    [Fact]
    public async Task IgnoredName_IsCaseInsensitive()
    {
        string upperDir = Path.Combine(_root, "OBJ");
        string srcDir = Path.Combine(_root, "src");
        Directory.CreateDirectory(upperDir);
        Directory.CreateDirectory(srcDir);

        var options = new StorybookOptions();
        using var watcher = new HotReloadWatcher(new StoryCatalog(options), options, Debounce);
        ConcurrentQueue<string> reported = Collect(watcher);
        watcher.Start(_root);

        await File.WriteAllTextAsync(Path.Combine(upperDir, "y.cs"), "class Y {}");
        await File.WriteAllTextAsync(Path.Combine(srcDir, "Real.razor"), "@page \"/real\"");

        Assert.True(await WaitUntil(() => reported.Any(p => p.EndsWith("Real.razor", StringComparison.Ordinal))));
        Assert.True(await WaitUntil(() => watcher.TriggerCount == 1));
        Assert.DoesNotContain(reported, p => p.Contains("y.cs", StringComparison.Ordinal));
    }

    [Fact]
    public async Task FileNamedLikeIgnoredDirectory_IsReported()
    {
        string srcDir = Path.Combine(_root, "src");
        Directory.CreateDirectory(srcDir);
        string expected = Path.Combine(srcDir, "obj.cs");

        var options = new StorybookOptions();
        using var watcher = new HotReloadWatcher(new StoryCatalog(options), options, Debounce);
        ConcurrentQueue<string> reported = Collect(watcher);
        watcher.Start(_root);

        await File.WriteAllTextAsync(expected, "class Obj {}");

        Assert.True(await WaitUntil(() => reported.Any(p => p == expected)));
    }

    [Fact]
    public async Task RootInsideDirectoryNamedObj_IsStillWatched()
    {
        string root = Path.Combine(_root, "obj", "app");
        Directory.CreateDirectory(root);

        var options = new StorybookOptions();
        using var watcher = new HotReloadWatcher(new StoryCatalog(options), options, Debounce);
        ConcurrentQueue<string> reported = Collect(watcher);
        watcher.Start(root);

        string expected = Path.Combine(root, "Page.razor");
        await File.WriteAllTextAsync(expected, "@page \"/page\"");

        Assert.True(await WaitUntil(() => reported.Any(p => p == expected)));
    }

    [Fact]
    public async Task CustomIgnoreList_IsHonoured()
    {
        string generatedDir = Path.Combine(_root, "generated");
        string srcDir = Path.Combine(_root, "src");
        Directory.CreateDirectory(generatedDir);
        Directory.CreateDirectory(srcDir);

        var options = new StorybookOptions();
        options.HotReloadIgnoredDirectories.Add("generated");
        using var watcher = new HotReloadWatcher(new StoryCatalog(options), options, Debounce);
        ConcurrentQueue<string> reported = Collect(watcher);
        watcher.Start(_root);

        await File.WriteAllTextAsync(Path.Combine(generatedDir, "a.cs"), "class A {}");
        await File.WriteAllTextAsync(Path.Combine(srcDir, "Real.razor"), "@page \"/real\"");

        Assert.True(await WaitUntil(() => reported.Any(p => p.EndsWith("Real.razor", StringComparison.Ordinal))));
        Assert.True(await WaitUntil(() => watcher.TriggerCount == 1));
        Assert.DoesNotContain(reported, p => p.Contains("a.cs", StringComparison.Ordinal));
    }

    [Fact]
    public async Task EmptyIgnoreList_ReportsEverything()
    {
        string objDir = Path.Combine(_root, "obj");
        Directory.CreateDirectory(objDir);
        string expected = Path.Combine(objDir, "z.cs");

        var options = new StorybookOptions();
        options.HotReloadIgnoredDirectories.Clear();
        using var watcher = new HotReloadWatcher(new StoryCatalog(options), options, Debounce);
        ConcurrentQueue<string> reported = Collect(watcher);
        watcher.Start(_root);

        await File.WriteAllTextAsync(expected, "class Z {}");

        Assert.True(await WaitUntil(() => reported.Any(p => p == expected)));
    }

    [Fact]
    public void Options_Defaults_ContainBinAndObj()
    {
        var options = new StorybookOptions();

        Assert.Contains("bin", options.HotReloadIgnoredDirectories);
        Assert.Contains("obj", options.HotReloadIgnoredDirectories);
    }

    /// <summary>Subscribes a queue to <see cref="HotReloadWatcher.FileChanged"/> so tests can inspect reported paths.</summary>
    /// <param name="watcher">The watcher to observe.</param>
    /// <returns>The queue that receives every reported path.</returns>
    private static ConcurrentQueue<string> Collect(HotReloadWatcher watcher)
    {
        var reported = new ConcurrentQueue<string>();
        watcher.FileChanged += (_, path) => reported.Enqueue(path);
        return reported;
    }

    /// <summary>Polls <paramref name="condition"/> every 25 ms until it holds or the timeout elapses.</summary>
    /// <param name="condition">The condition to wait for.</param>
    /// <param name="timeoutMs">Maximum time to wait, in milliseconds.</param>
    /// <returns><see langword="true"/> if the condition held before the timeout; otherwise <see langword="false"/>.</returns>
    private static async Task<bool> WaitUntil(Func<bool> condition, int timeoutMs = 5000)
    {
        var deadline = DateTime.UtcNow.AddMilliseconds(timeoutMs);
        while (DateTime.UtcNow < deadline)
        {
            if (condition())
            {
                return true;
            }

            await Task.Delay(25);
        }

        return condition();
    }
}
