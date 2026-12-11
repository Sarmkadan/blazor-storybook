using System.Collections.Concurrent;
using BlazorStorybook;

namespace BlazorStorybook.Tests;

public sealed class HotReloadWatcherErrorTests : IDisposable
{
    private static readonly TimeSpan Debounce = TimeSpan.FromMilliseconds(50);

    private readonly string _directory = Path.Combine(Path.GetTempPath(), "bs-hotreload-err-" + Guid.NewGuid().ToString("N"));
    private int _notifications;

    public HotReloadWatcherErrorTests()
    {
        Directory.CreateDirectory(_directory);
    }

    public void Dispose()
    {
        Directory.Delete(_directory, recursive: true);
    }

    [Fact]
    public async Task ChangedSubscriberThrows_ProcessSurvivesAndErrorIsRaised()
    {
        var expected = new InvalidOperationException("subscriber failed");
        var catalog = new StoryCatalog(new StorybookOptions());
        catalog.Changed += (_, _) => throw expected;

        var errors = new ConcurrentQueue<Exception>();
        using var watcher = new HotReloadWatcher(catalog, new StorybookOptions(), Debounce);
        watcher.Error += (_, ex) => errors.Enqueue(ex);
        watcher.Start(_directory);

        await File.WriteAllTextAsync(Path.Combine(_directory, "a.razor"), "@page \"/a\"");

        Assert.True(await WaitUntil(() => !errors.IsEmpty));
        Assert.True(errors.TryDequeue(out Exception? raised));
        Assert.Same(expected, raised);
        Assert.Equal(1, watcher.ErrorCount);
        Assert.Equal(1, watcher.TriggerCount);
    }

    [Fact]
    public async Task ChangedSubscriberThrows_WithoutErrorSubscriber_IsSwallowed()
    {
        var catalog = new StoryCatalog(new StorybookOptions());
        catalog.Changed += (_, _) => throw new InvalidOperationException("subscriber failed");

        using var watcher = new HotReloadWatcher(catalog, new StorybookOptions(), Debounce);
        watcher.Start(_directory);

        await File.WriteAllTextAsync(Path.Combine(_directory, "a.razor"), "@page \"/a\"");

        Assert.True(await WaitUntil(() => watcher.ErrorCount == 1));
    }

    [Fact]
    public async Task ErrorHandlerThrows_IsSwallowed()
    {
        var catalog = new StoryCatalog(new StorybookOptions());
        catalog.Changed += (_, _) => throw new InvalidOperationException("subscriber failed");

        int errorHandlerCalls = 0;
        using var watcher = new HotReloadWatcher(catalog, new StorybookOptions(), Debounce);
        watcher.Error += (_, _) =>
        {
            Interlocked.Increment(ref errorHandlerCalls);
            throw new InvalidOperationException("error handler failed");
        };
        watcher.Start(_directory);

        await File.WriteAllTextAsync(Path.Combine(_directory, "a.razor"), "@page \"/a\"");

        Assert.True(await WaitUntil(() => Volatile.Read(ref errorHandlerCalls) == 1));
        Assert.True(await WaitUntil(() => watcher.ErrorCount == 1));
        Assert.Equal(1, watcher.TriggerCount);
    }

    [Fact]
    public async Task AfterFailure_NextChangeStillNotifies()
    {
        var catalog = new StoryCatalog(new StorybookOptions());
        catalog.Changed += (_, _) =>
        {
            if (Interlocked.Increment(ref _notifications) == 1)
            {
                throw new InvalidOperationException("first notification fails");
            }
        };

        using var watcher = new HotReloadWatcher(catalog, new StorybookOptions(), Debounce);
        watcher.Start(_directory);

        await File.WriteAllTextAsync(Path.Combine(_directory, "a.razor"), "@page \"/a\"");
        Assert.True(await WaitUntil(() => watcher.ErrorCount == 1));

        await File.WriteAllTextAsync(Path.Combine(_directory, "b.razor"), "@page \"/b\"");
        Assert.True(await WaitUntil(() => Volatile.Read(ref _notifications) == 2));
        Assert.Equal(2, Volatile.Read(ref _notifications));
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
