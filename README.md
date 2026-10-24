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

Run a visual regression pass (e.g. from an xUnit test):

```csharp
IReadOnlyList<VisualDiffResult> results = await runner.RunAsync();
Assert.All(results, r => Assert.NotEqual(VisualDiffStatus.Failed, r.Status));
```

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
- **By discovery:** `catalog.Discover(assembly);` finds classes that implement `IStory`: non-abstract, non-generic, with a parameterless constructor, and public or internal. Stories built with `StoryBuilder` or `Story` are not found this way; register them with `Add`. Discovery skips ids that are already registered and returns the number of stories it added.

Id rules (`StoryId.IsValid` checks them):

- An id has one or more `/`-separated segments, e.g. `buttons/primary` or `buttons/form/primary`.
- Each segment starts with a lower-case letter or digit, followed by lower-case letters, digits, `-` or `_`.
- Ids are lower-cased and surrounding slashes are removed when a story is created. `StoryId.Normalize` does the same and also collapses repeated slashes.
- `StoryUrl` uses `StoryId.IsValid` to reject invalid ids. Registration itself only rejects empty ids.
- With `StoryBuilder`, the title can be omitted; it is then derived from the last id segment (`buttons/primary-large` becomes `Primary large`).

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
