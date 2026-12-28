---
name: tohannic-quality
description: "Use for Tohannic when checking CMake tasks, CSharpier, Roslyn analyzers, .editorconfig, Python lint, pre-commit or quality CI."
---

# Repository quality checks

Use this for the active Tohannic project. Verify the checkout before editing, preserve existing work and check the current files against the [project map](../tohannic-refactor/references/project-map.md). Keep roadmap-only features out of routine refactors.

## Inspect what the repository enforces

Read `.editorconfig`, `.csharpiercc`, `Directory.Build.props`, `dotnet-tools.json`, `cmake/Tasks.cmake`, `cmake/quality/Project.CodeQuality.csproj` and `.github/workflows/quality.yml`. Use the pinned tools. Separate pre-existing failures from changes with a baseline. Check tool availability before restoring dependencies.

## Execute from repository root

```sh
cmake -DTASK=check-format -P cmake/Tasks.cmake
cmake -DTASK=lint -P cmake/Tasks.cmake
git diff --check
```

`cmake -DTASK=check -P cmake/Tasks.cmake` combines the first two tasks. Use `setup` only when an authorized local tool restore is needed. Inspect scope before formatting. Keep unrelated files intact and preserve public XML documentation and analyzer severity.

The standalone project covers `Modules/*/Domain`, `Application` and `Ports`. Check whether a generated Unity solution was detected. Missing solutions can leave engine-facing code, root-level adapters and Persistence infrastructure unchecked. Compile in Unity and run relevant tests independently.

When touching Python tools, inspect the locked environments and run the matching `python-lint` or `motion-check` task or tool-local checks when applicable. `tools/lint/python/no-inline-strings.yml` applies to Python. Use [C# literal review](../tohannic-literals/SKILL.md) for gameplay code.

## Evidence

Record command, working directory, status, scope omitted and remaining errors. Never edit generated project files, mute rules, weaken CI or run a repository-wide formatter to make a local change pass.
