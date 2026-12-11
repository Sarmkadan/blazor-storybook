namespace BlazorStorybook;

/// <summary>
/// Configuration for the component catalog, hot reload and visual regression testing.
/// </summary>
public sealed class StorybookOptions
{
    /// <summary>URL path under which the catalog UI is served. Default: <c>/storybook</c>.</summary>
    public string BasePath { get; set; } = "/storybook";

    /// <summary>Title shown in the catalog header. Default: <c>Storybook</c>.</summary>
    public string Title { get; set; } = "Storybook";

    /// <summary>Enables file watching and live re-rendering of stories. Default: <see langword="true"/>.</summary>
    public bool HotReload { get; set; } = true;

    /// <summary>Directory where approved screenshot baselines are stored, relative to the project root.</summary>
    public string BaselineDirectory { get; set; } = "__snapshots__";

    /// <summary>Directory where diff images for failed comparisons are written.</summary>
    public string DiffOutputDirectory { get; set; } = "__snapshots__/__diff__";

    /// <summary>
    /// Maximum allowed fraction of differing pixels (0..1) before a comparison is reported as failed.
    /// Default: 0.001 (0.1%).
    /// </summary>
    public double DiffThreshold { get; set; } = 0.001;

    /// <summary>Viewports every story is captured in during a regression run.</summary>
    public IList<Viewport> Viewports { get; } = new List<Viewport> { Viewport.Desktop };

    /// <summary>Assemblies to scan for stories. Empty means "the entry assembly".</summary>
    public IList<System.Reflection.Assembly> StoryAssemblies { get; } = new List<System.Reflection.Assembly>();

    /// <summary>
    /// Directory names whose file changes are not reported by hot reload. Compared case-insensitively. A name matches
    /// any directory segment below a watched root, so <c>obj</c> ignores <c>obj/Debug/x.g.cs</c> but not a root
    /// located inside an <c>obj</c> directory. Glob patterns are not supported. Changes made after
    /// <see cref="HotReloadWatcher.Start"/> is called have no effect. Empty means nothing is ignored.
    /// Default: <c>bin</c>, <c>obj</c>, <c>.git</c>, <c>.vs</c>, <c>.idea</c>, <c>node_modules</c>.
    /// </summary>
    public IList<string> HotReloadIgnoredDirectories { get; } = new List<string> { "bin", "obj", ".git", ".vs", ".idea", "node_modules" };
}
