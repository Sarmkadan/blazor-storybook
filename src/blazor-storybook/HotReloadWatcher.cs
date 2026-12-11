namespace BlazorStorybook;

/// <summary>
/// Watches story source directories and asks a <see cref="StoryCatalog"/> to refresh when files change.
/// </summary>
/// <remarks>
/// <para>
/// Changes are coalesced: every file event restarts a debounce timer, and <see cref="StoryCatalog"/> is notified
/// once after the watched directories have been quiet for the debounce period.
/// </para>
/// <para>
/// Nothing is watched when <see cref="StorybookOptions.HotReload"/> is <see langword="false"/>.
/// </para>
/// <para>
/// The catalog is notified on a thread-pool timer thread. An exception thrown by a <see cref="StoryCatalog.Changed"/>
/// subscriber is caught instead of terminating the process: it is counted in <see cref="ErrorCount"/> and passed to
/// <see cref="Error"/>, and an exception thrown by an <see cref="Error"/> handler is discarded.
/// </para>
/// </remarks>
public sealed class HotReloadWatcher : IDisposable
{
    /// <summary>File patterns watched inside every directory.</summary>
    private static readonly string[] Filters = ["*.razor", "*.cs", "*.css"];

    /// <summary>Default quiet period before a burst of changes is reported.</summary>
    private static readonly TimeSpan DefaultDebounce = TimeSpan.FromMilliseconds(300);

    private readonly StoryCatalog _catalog;
    private readonly StorybookOptions _options;
    private readonly TimeSpan _debounce;
    private readonly object _lock = new();
    private readonly List<FileSystemWatcher> _watchers = [];
    private readonly System.Threading.Timer _timer;

    /// <summary>Snapshot of <see cref="StorybookOptions.HotReloadIgnoredDirectories"/> taken by <see cref="Start"/>.</summary>
    private HashSet<string> _ignoredDirectories = new(StringComparer.OrdinalIgnoreCase);
    private int _triggerCount;
    private int _errorCount;
    private bool _started;
    private bool _disposed;

    /// <summary>
    /// Initializes a new <see cref="HotReloadWatcher"/>. Nothing is watched until <see cref="Start"/> is called.
    /// </summary>
    /// <param name="catalog">The catalog whose <see cref="StoryCatalog.OnChanged"/> is invoked after each burst of changes.</param>
    /// <param name="options">The options; <see cref="StorybookOptions.HotReload"/> decides whether watching happens at all.</param>
    /// <param name="debounce">Quiet period that must pass without file events before the catalog is notified. Default: 300 ms.</param>
    /// <exception cref="ArgumentNullException"><paramref name="catalog"/> or <paramref name="options"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="debounce"/> is negative.</exception>
    public HotReloadWatcher(StoryCatalog catalog, StorybookOptions options, TimeSpan? debounce = null)
    {
        _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _debounce = debounce ?? DefaultDebounce;

        if (_debounce < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(debounce), "The debounce period must not be negative.");
        }

        _timer = new System.Threading.Timer(OnDebounceElapsed, null, Timeout.Infinite, Timeout.Infinite);
    }

    /// <summary>
    /// Raised for every file event (changed, created, deleted or renamed) in a watched directory, except events for files
    /// inside a directory named in <see cref="StorybookOptions.HotReloadIgnoredDirectories"/>. Those events neither
    /// raise this event nor restart the debounce timer. The argument is the full path of the affected file.
    /// Raised immediately, without debouncing.
    /// </summary>
    public event EventHandler<string>? FileChanged;

    /// <summary>
    /// Number of times <see cref="StoryCatalog"/> has been notified after a debounced burst of changes.
    /// </summary>
    public int TriggerCount => Volatile.Read(ref _triggerCount);

    /// <summary>
    /// Raised on the timer thread when notifying <see cref="StoryCatalog"/> fails. The argument is the exception
    /// thrown by a <see cref="StoryCatalog.Changed"/> subscriber. Exceptions thrown by this handler are discarded.
    /// </summary>
    public event EventHandler<Exception>? Error;

    /// <summary>
    /// Number of failed catalog notifications caught by the watcher. Counted whether or not <see cref="Error"/> has a subscriber.
    /// </summary>
    public int ErrorCount => Volatile.Read(ref _errorCount);

    /// <summary>
    /// Starts watching the given directories. Directories that do not exist are skipped.
    /// Subdirectories are included, except those named in <see cref="StorybookOptions.HotReloadIgnoredDirectories"/>,
    /// and only <c>*.razor</c>, <c>*.cs</c> and <c>*.css</c> files are reported.
    /// </summary>
    /// <remarks>
    /// When <see cref="StorybookOptions.HotReload"/> is <see langword="false"/> this method does nothing
    /// except record that it was called, so a second call still throws.
    /// The ignored directory list is copied here: later changes to it do not affect this watcher.
    /// </remarks>
    /// <param name="directories">Directories to watch.</param>
    /// <exception cref="ArgumentNullException"><paramref name="directories"/> or one of its elements is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The watcher was already started or has been disposed.</exception>
    public void Start(params string[] directories)
    {
        ArgumentNullException.ThrowIfNull(directories);

        foreach (string directory in directories)
        {
            ArgumentNullException.ThrowIfNull(directory, nameof(directories));
        }

        lock (_lock)
        {
            if (_disposed)
            {
                throw new InvalidOperationException("The hot reload watcher has been disposed.");
            }

            if (_started)
            {
                throw new InvalidOperationException("The hot reload watcher has already been started.");
            }

            _started = true;

            if (!_options.HotReload)
            {
                return;
            }

            _ignoredDirectories = new HashSet<string>(_options.HotReloadIgnoredDirectories, StringComparer.OrdinalIgnoreCase);

            try
            {
                foreach (string directory in directories.Where(Directory.Exists))
                {
                    foreach (string filter in Filters)
                    {
                        _watchers.Add(CreateWatcher(directory, filter));
                    }
                }
            }
            catch
            {
                // Don't leave a half-started watcher behind: release anything already created.
                StopWatchers();
                throw;
            }
        }
    }

    /// <summary>
    /// Stops all watchers and the debounce timer. Safe to call more than once.
    /// </summary>
    public void Dispose()
    {
        lock (_lock)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _timer.Dispose();
            StopWatchers();
        }
    }

    /// <summary>
    /// Creates a watcher for one directory and one filter, subscribed to all change kinds, and starts it.
    /// </summary>
    /// <param name="directory">The directory to watch, including subdirectories.</param>
    /// <param name="filter">The file name pattern to report.</param>
    /// <returns>The started watcher.</returns>
    private FileSystemWatcher CreateWatcher(string directory, string filter)
    {
        var watcher = new FileSystemWatcher(directory, filter)
        {
            IncludeSubdirectories = true,
        };

        watcher.Changed += OnFileSystemEvent;
        watcher.Created += OnFileSystemEvent;
        watcher.Deleted += OnFileSystemEvent;
        watcher.Renamed += OnRenamed;
        watcher.EnableRaisingEvents = true;

        return watcher;
    }

    /// <summary>Handles changed, created and deleted events.</summary>
    /// <param name="sender">The watcher that raised the event.</param>
    /// <param name="e">The event arguments.</param>
    private void OnFileSystemEvent(object sender, FileSystemEventArgs e)
    {
        OnFileEvent(((FileSystemWatcher)sender).Path, e.FullPath);
    }

    /// <summary>Handles rename events, reporting the new path.</summary>
    /// <param name="sender">The watcher that raised the event.</param>
    /// <param name="e">The event arguments.</param>
    private void OnRenamed(object sender, RenamedEventArgs e)
    {
        OnFileEvent(((FileSystemWatcher)sender).Path, e.FullPath);
    }

    /// <summary>
    /// Restarts the debounce timer and raises <see cref="FileChanged"/>. Files inside an ignored directory below
    /// <paramref name="root"/> are dropped without effect. Events arriving after disposal are ignored.
    /// </summary>
    /// <param name="root">The watched directory that raised the event.</param>
    /// <param name="path">The full path of the affected file.</param>
    private void OnFileEvent(string root, string path)
    {
        // Only segments between the root and the file name count, so a root that itself lies under "obj" still works.
        string relative = Path.GetRelativePath(root, path);
        string[] segments = relative.Split([Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar], StringSplitOptions.RemoveEmptyEntries);

        if (segments.SkipLast(1).Any(segment => _ignoredDirectories.Contains(segment)))
        {
            return;
        }

        lock (_lock)
        {
            if (_disposed)
            {
                return;
            }

            _timer.Change(_debounce, Timeout.InfiniteTimeSpan);
        }

        // Raised outside the lock so handlers can safely call back into the watcher.
        FileChanged?.Invoke(this, path);
    }

    /// <summary>
    /// Timer callback: notifies the catalog once the quiet period has elapsed.
    /// </summary>
    /// <param name="state">Unused.</param>
    private void OnDebounceElapsed(object? state)
    {
        lock (_lock)
        {
            if (_disposed)
            {
                return;
            }

            Interlocked.Increment(ref _triggerCount);
        }

        try
        {
            // Raised outside the lock so catalog handlers can safely call back into the watcher.
            _catalog.OnChanged();
        }
        catch (Exception ex)
        {
            Interlocked.Increment(ref _errorCount);

            try
            {
                Error?.Invoke(this, ex);
            }
            catch (Exception)
            {
                // A faulty error handler must not take down the process.
            }
        }
    }

    /// <summary>
    /// Disposes every watcher and clears the list. Must be called while holding <see cref="_lock"/>.
    /// </summary>
    private void StopWatchers()
    {
        foreach (FileSystemWatcher watcher in _watchers)
        {
            watcher.Dispose();
        }

        _watchers.Clear();
    }
}
