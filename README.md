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

## Installation

```bash
dotnet add package BlazorStorybook
```

Requires .NET 9.0 or later.

## Status

Early scaffold. Public API shape is defined; implementations throw `NotImplementedException`.

## License

MIT - see [LICENSE](LICENSE).
