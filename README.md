# blazor-storybook

Storybook-like component catalog for Blazor with hot reload and visual regression testing.

## Features

- **Component catalog** - every component state ("story") gets a URL and a sidebar entry
- **Hot reload** - edit a `.razor` file, the story re-renders without a restart
- **Static rendering** - render any story to HTML without a browser (fast unit-level checks)
- **Visual regression** - capture screenshots per story/viewport, diff against approved baselines
- **Discovery by reflection** - stories are plain C# classes, no external config files
- **Zero JS toolchain** - pure .NET, works with Blazor Server, WebAssembly and Auto

## Quick start

Define a story:

```csharp
using BlazorStorybook;

public sealed class PrimaryButtonStory : IStory
{
    public string Id => "buttons/primary";
    public string Title => "Primary button";
    public Type ComponentType => typeof(MyButton);
    public IReadOnlyDictionary<string, object?> Parameters { get; } = new Dictionary<string, object?>
    {
        ["Text"] = "Save",
        ["Variant"] = ButtonVariant.Primary,
    };
    public IReadOnlyCollection<string> Tags { get; } = ["form"];
}
```

Register the catalog:

```csharp
var options = new StorybookOptions
{
    BasePath = "/storybook",
    HotReload = true,
    DiffThreshold = 0.002,
};
options.Viewports.Add(Viewport.Mobile);

IStoryCatalog catalog = new StoryCatalog(options);
catalog.Discover(typeof(PrimaryButtonStory).Assembly);
```

Visual regression testing (running a pass from an xUnit test, baselines, tuning) is covered in [Visual regression testing](#visual-regression-testing).

## Defining stories with StoryBuilder

A story can also be created without a class. Use the fluent builder:

```csharp
IStory story = StoryBuilder.For<MyButton>("buttons/primary")
    .WithTitle("Primary button")
    .WithParameter("Text", "Save")
    .WithTag("form")
    .Build();
```

Or the `Story` record, which takes the id, title, component type, parameters and tags directly:

```csharp
var parameters = new Dictionary<string, object?>
{
    ["Text"] = "Delete",
};
string[] tags = ["form"];

IStory story = new Story("buttons/danger", "Danger button", typeof(MyButton), parameters, tags);
```

`parameters` and `tags` are optional (`null` means none). `Story` copies both collections on construction.

Registering a story:

- **Explicitly:** `catalog.Add(story);` registers one story. It throws `InvalidOperationException` if the id is already registered.
- **By discovery:** `catalog.Discover(assembly);` finds classes that implement `IStory`: non-abstract, non-generic, with a parameterless constructor, and public or internal. Stories built with `StoryBuilder` or `Story` are not found this way; register them with `Add`. Discovery skips ids that are already registered and returns the number of stories it added. Types that throw from their constructor, report a blank `Id`, or report a null `ComponentType` are skipped and listed in `catalog.DiscoveryErrors` from the latest call.

Id rules (`StoryId.IsValid` checks them):

- An id has one or more `/`-separated segments, e.g. `buttons/primary` or `buttons/form/primary`.
- Each segment starts with a lower-case letter or digit, followed by lower-case letters, digits, `-` or `_`.
- Ids are lower-cased and surrounding slashes are removed when a story is created. `StoryId.Normalize` does the same and also collapses repeated slashes.
- `StoryUrl` uses `StoryId.IsValid` to reject invalid ids. Registration itself only rejects empty ids.
- With `StoryBuilder`, the title can be omitted; it is then derived from the last id segment (`buttons/primary-large` becomes `Primary large`).

## Visual regression testing

`VisualRegressionRunner` captures every story in every configured viewport, compares each screenshot with its approved baseline, and returns one `VisualDiffResult` per story/viewport pair.

### Wiring

The runner takes four collaborators and the options:

| Parameter | Role | Provided by |
|---|---|---|
| `IStoryCatalog` | Supplies the stories to check | `StoryCatalog` |
| `IStoryRenderer` | Captures a PNG screenshot in `CaptureScreenshotAsync` | Your browser-backed implementation. *Planned:* a built-in one. `StaticStoryRenderer` throws `NotSupportedException` here. |
| `IBaselineStore` | Reads and writes baselines and diff images | `FileBaselineStore` |
| `IImageComparer` | Returns the fraction of differing pixels for two PNGs | Your implementation. *Planned:* a built-in PNG comparer. `PixelDiffer` works on decoded `RawImage` pixels and does not implement this interface. |
| `StorybookOptions` | Viewports, diff threshold, directories | You |

The complete wiring is in the [xUnit example](#xunit-example) below.

### Baseline layout

`SnapshotPathResolver` builds the paths from `StorybookOptions.BaselineDirectory` (default `__snapshots__`) and `StorybookOptions.DiffOutputDirectory` (default `__snapshots__/__diff__`):

- A baseline is `{BaselineDirectory}/{group}/{name}.{width}x{height}@{scale}x.png`. Every id segment except the last becomes a folder.
- A diff image uses the same relative path under `{DiffOutputDirectory}`.

For the story `buttons/primary` with the default viewports:

```
__snapshots__/
├── buttons/
│   ├── primary.1280x720@1x.png    # baseline, Viewport.Desktop
│   └── primary.375x812@2x.png     # baseline, Viewport.Mobile
└── __diff__/
    └── buttons/
        └── primary.1280x720@1x.png  # diff from the last failed comparison
```

A story `buttons/form/primary` is stored as `__snapshots__/buttons/form/primary.1280x720@1x.png`.

Commit the baselines. Diff images are output, so you may want to ignore `__snapshots__/__diff__` in `.gitignore`.

Relative directories are resolved against the process working directory. Under `dotnet test` that is the test output folder, so use absolute paths if the baselines must live in the source tree.

### Results: `VisualDiffStatus` and `DiffRatio`

Each `VisualDiffResult` has a `Status`, a `DiffRatio` and a `DiffImagePath`:

- **`Passed`**: `DiffRatio` is less than or equal to `DiffThreshold`. `DiffImagePath` is `null`.
- **`Failed`**: `DiffRatio` is greater than `DiffThreshold`. If the comparer returned a diff image, it is written through `IBaselineStore.WriteDiffAsync` and `DiffImagePath` is its path. Otherwise `DiffImagePath` is `null`.
- **`NewBaseline`**: no baseline existed, so the screenshot was stored as the baseline. This is not a failure. `DiffRatio` is always `0`.

`DiffRatio` is the fraction of differing pixels, in the range 0..1 (`0.01` means 1%). It is `0` for `NewBaseline`.

### Tuning: `DiffThreshold` and `Viewports`

- **`DiffThreshold`** is a fraction, not a percentage. The default is `0.001` (0.1%) and the comparison is inclusive. At 1280×720 (921,600 pixels), `0.001` tolerates about 921 differing pixels. Raise it for a specific noisy story (for example, text anti-aliasing) rather than for the whole suite.
- **`Viewports`** lists the sizes every story is captured in. The default is `Viewport.Desktop` only. Each `Viewport` is `new Viewport(width, height, deviceScaleFactor = 1.0)`. `Viewport.Desktop` is 1280×720 at 1x and `Viewport.Mobile` is 375×812 at 2x. Every entry adds one capture per story and one baseline file per story, so run time and the number of files grow with it.
- `StorybookOptionsValidator.GetErrors(options)` returns the problems in a configuration, such as a threshold outside 0..1, an empty `Viewports` list or a non-positive viewport size.

```csharp
options.Viewports.Add(new Viewport(768, 1024));
```

### Approving a changed story

After you review the diff image and decide the change is intended, replace the baseline with the current rendering:

```csharp
await runner.ApproveAsync("buttons/primary");
```

`ApproveAsync` captures the story in every configured viewport and, only if every capture succeeds, overwrites all of its baselines. It throws `KeyNotFoundException` if the id is not registered. It does not delete diff images from earlier failed runs.

### xUnit example

This test runs every story in the catalog and asserts that none of them fails. It uses the `PrimaryButtonStory` from [Quick start](#quick-start). `MyBrowserStoryRenderer` and `MyPngImageComparer` are placeholders for your own code, because the library ships neither a browser-backed renderer nor a PNG comparer.

```csharp
using BlazorStorybook;
using Xunit;

public sealed class VisualRegressionTests
{
    [Fact]
    public async Task NoStoryFailsVisualRegression()
    {
        var options = new StorybookOptions
        {
            DiffThreshold = 0.001,
        };
        options.Viewports.Add(Viewport.Mobile); // Desktop (1280x720) is already the default

        var catalog = new StoryCatalog(options);
        catalog.Discover(typeof(PrimaryButtonStory).Assembly);

        var runner = new VisualRegressionRunner(
            catalog,
            new MyBrowserStoryRenderer(),   // your IStoryRenderer; returns PNG bytes
            new FileBaselineStore(options),
            new MyPngImageComparer(),       // your IImageComparer; returns the 0..1 ratio
            options);

        IReadOnlyList<VisualDiffResult> results = await runner.RunAsync();

        Assert.DoesNotContain(results, r => r.Status == VisualDiffStatus.Failed);
    }
}
```

The first run creates every baseline and reports `NewBaseline`, so it passes. Commit the generated `__snapshots__` folder before the next run.

## Installation

```bash
dotnet add package BlazorStorybook
```

Requires .NET 9.0 or later.

## Status

Implemented and covered by the xUnit suite (`dotnet test`):

- Story model: `IStory`, `Story`, `StoryBuilder`, `StoryId`
- Catalog: `StoryCatalog` with `Add`, `Find`, `Discover` and the `Changed` event
- Hot reload: `HotReloadWatcher`
- Static HTML rendering: `StaticStoryRenderer.RenderHtmlAsync`
- Visual regression: `VisualRegressionRunner`, `PixelDiffer`, `FileBaselineStore`

Not yet implemented:

- Screenshot capture in the library. `StaticStoryRenderer.CaptureScreenshotAsync` throws `NotSupportedException`, so visual regression needs your own browser-backed `IStoryRenderer`.

## License

MIT - see [LICENSE](LICENSE).
