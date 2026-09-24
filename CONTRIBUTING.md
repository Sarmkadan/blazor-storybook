# Contributing

## Build and test

```bash
dotnet build
dotnet test
```

Requires .NET SDK 9.0 or later. Warnings are treated as errors; missing XML docs on public members fail the build.

## Pull requests

1. Branch from `main`: `git checkout -b feat/short-description`
2. Keep changes focused; one concern per PR
3. Add or update tests in `tests/blazor-storybook.Tests`
4. Make sure `dotnet build` and `dotnet test` pass locally
5. Use conventional commit messages: `feat:`, `fix:`, `docs:`, `test:`, `refactor:`
6. Describe *what* and *why* in the PR body; link the issue if one exists

## Code style

Enforced by `.editorconfig` and `Directory.Build.props`: file-scoped namespaces, 4-space indent, braces always, nullable enabled. Run `dotnet format` before committing.
