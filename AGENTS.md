# Repository Guidelines

## Project Structure & Module Organization

- `Assets/ZombieWar/Scripts/` contains C# code grouped into `Core`, `Player`, `Enemies`, `Combat`, `UI`, `Audio`, `Effects`, and `Utilities`.
- Scenes live in `Assets/ZombieWar/Scenes/`; enabled build order is `LoadScene.unity`, then `GameplayZombie.unity`. Home UI lives in gameplay; `MainMenu.unity` is disabled.
- Tests live in `Assets/Tests/`; `Assets/ZombieWar/Scenes/Tests/ScopeBTest.unity` and cloned assets isolate prototypes.
- Prefabs, ScriptableObjects, input actions, animation, particles, and artwork live in sibling folders under `Assets/ZombieWar/`.
- `Packages/manifest.json` defines dependencies; `ProjectSettings/` stores Unity configuration. Generated `.sln`/`.csproj` files are not source configuration.

## Build, Test, and Development Commands

Use Unity **6000.6.0f1** (`ProjectSettings/ProjectVersion.txt`). Set `$env:UNITY_EDITOR` to its `Unity.exe` path.

- Open locally: `& "$env:UNITY_EDITOR" -projectPath .`
- Run: open `LoadScene.unity` and enter Play Mode for startup validation, or open `GameplayZombie.unity` for the Home > Start flow.
- Build: **File > Build Profiles**; confirm `Assets/Settings/Build Profiles/Windows.asset` and preserve enabled scene order. No custom build command or CI exists.

## Coding Style & Naming Conventions

Use four-space indentation, braces on separate lines, and PascalCase for types, methods, and properties. Private fields use `m_camelCase`; public fields use `camelCase`. Inspector settings use `[SerializeField] private`. English comments; use `#region` sparingly. Keep solutions simple and avoid unrelated refactors. No repository formatter or linter configuration is present.

## Testing Guidelines

Unity Test Framework 1.8.0 runs input/serialization/capture tests in `Assets/Tests/EditMode/` and combat tests in `Assets/Tests/PlayMode/`, using `ScopeBTestFixture`. Reuse their assembly definitions; name tests `ClassNameTests.cs` and `Method_Condition_ExpectedResult`. No coverage threshold exists.

With Editor open, use **Window > General > Test Runner** or `ScopeBTestRunnerCapture.Run` with new `.txt`/`.xml` output paths. The capture protects dirty scenes and enables Domain Reload per PlayMode run, restoring settings afterward. Use batch mode only with Editor closed:

```powershell
& "$env:UNITY_EDITOR" -batchmode -projectPath . -runTests -testPlatform EditMode -assemblyNames ZombieWar.EditMode.Tests -testResults Logs/EditMode-results.xml -logFile Logs/EditMode.log
```

Use `PlayMode` for runtime tests. Prototype in a test scene, tune Inspector values, and visually verify affected flows before integration. Report static checks separately from Play Mode evidence.

## Commit & Pull Request Guidelines

This checkout lacks Git metadata, so historical conventions cannot be verified. Use `feature/short-change-name` branches and descriptive commit messages; no fixed prefix is required. PRs should explain behavior changes, validation, related issues, and include screenshots or clips for visual changes.

## Risks & Repository Hygiene

Preserve asset `.meta` files and serialized values when renaming fields. Honor Git LFS rules. Exclude generated caches and builds. `/AGENTS.md` is currently ignored by `.gitignore`, which affects sharing this guide through Git.
