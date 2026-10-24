namespace BlazorStorybook;

/// <summary>
/// Stores baselines and diff images as PNG files on the local file system.
/// </summary>
/// <remarks>
/// <para>
/// Paths are produced by <see cref="SnapshotPathResolver"/> from <see cref="StorybookOptions.BaselineDirectory"/>
/// and <see cref="StorybookOptions.DiffOutputDirectory"/>. Parent directories are created on write.
/// </para>
/// <para>
/// Writes are atomic: the bytes go to <c>{path}.tmp</c> first, which is then moved over the target. A reader
/// never observes a partially written file, and a failed write leaves any existing file untouched.
/// </para>
/// </remarks>
public sealed class FileBaselineStore : IBaselineStore
{
    private const string TempSuffix = ".tmp";

    private readonly SnapshotPathResolver _paths;

    /// <summary>
    /// Initializes a new <see cref="FileBaselineStore"/> using the directories configured in <paramref name="options"/>.
    /// </summary>
    /// <param name="options">The options providing the baseline and diff output directories.</param>
    /// <exception cref="ArgumentNullException"><paramref name="options"/> is <see langword="null"/>.</exception>
    public FileBaselineStore(StorybookOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        _paths = new SnapshotPathResolver(options);
    }

    /// <inheritdoc />
    public bool Exists(string storyId, Viewport viewport)
    {
        return File.Exists(_paths.GetBaselinePath(storyId, viewport));
    }

    /// <inheritdoc />
    public async Task<byte[]?> ReadAsync(string storyId, Viewport viewport, CancellationToken ct = default)
    {
        string path = _paths.GetBaselinePath(storyId, viewport);

        if (!File.Exists(path))
        {
            return null;
        }

        return await File.ReadAllBytesAsync(path, ct);
    }

    /// <inheritdoc />
    public Task WriteAsync(string storyId, Viewport viewport, ReadOnlyMemory<byte> png, CancellationToken ct = default)
    {
        return WriteAtomicAsync(_paths.GetBaselinePath(storyId, viewport), png, ct);
    }

    /// <inheritdoc />
    public async Task<string> WriteDiffAsync(string storyId, Viewport viewport, ReadOnlyMemory<byte> png, CancellationToken ct = default)
    {
        string path = _paths.GetDiffPath(storyId, viewport);

        await WriteAtomicAsync(path, png, ct);

        return path;
    }

    private static async Task WriteAtomicAsync(string path, ReadOnlyMemory<byte> png, CancellationToken ct)
    {
        string? directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        string tempPath = path + TempSuffix;

        try
        {
            await using (var stream = new FileStream(
                tempPath,
                FileMode.Create,
                FileAccess.Write,
                FileShare.None,
                bufferSize: 81920,
                FileOptions.Asynchronous | FileOptions.SequentialScan))
            {
                await stream.WriteAsync(png, ct);
                await stream.FlushAsync(ct);
            }

            File.Move(tempPath, path, overwrite: true);
        }
        catch
        {
            TryDelete(tempPath);
            throw;
        }
    }

    private static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (IOException)
        {
            // Best effort: the original failure is the one worth reporting.
        }
        catch (UnauthorizedAccessException)
        {
            // Best effort: the original failure is the one worth reporting.
        }
    }
}
