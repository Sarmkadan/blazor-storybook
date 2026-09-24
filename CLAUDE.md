# blazor-storybook

Storybook-like component catalog for Blazor: story registry, static renderer, screenshot-based visual regression.

## Commands

```bash
dotnet build                 # build everything (warnings are errors)
dotnet test                  # run xUnit tests
dotnet pack src/blazor-storybook -c Release   # produce NuGet package
```

## Architecture

- `src/blazor-storybook/` - the library (assembly/package `BlazorStorybook`, namespace `BlazorStorybook`)
  - `IStory` - one named rendering state of a component
  - `IStoryCatalog` / `StoryCatalog` - registry + reflection-based discovery, raises `Changed` on hot reload
  - `IStoryRenderer` - render story to HTML or PNG screenshot; `Viewport` record struct
  - `IVisualRegressionRunner` - compare screenshots to baselines; `VisualDiffResult`, `VisualDiffStatus`
  - `StorybookOptions` - all configuration (paths, threshold, viewports, assemblies)
- `tests/blazor-storybook.Tests/` - xUnit tests

## Conventions

- File-scoped namespaces, 4-space indent, braces always required (see `.editorconfig`)
- `Nullable` enabled, `TreatWarningsAsErrors` on, `LangVersion latest` (see `Directory.Build.props`)
- Every public member has an XML doc comment; `GenerateDocumentationFile` is on, missing docs fail the build
- Prefer `record` / `record struct` for immutable data; `sealed` classes by default
- No implementations yet: stub bodies throw `NotImplementedException`
- Commits: conventional commits (`feat:`, `fix:`, `test:`, `docs:`)
