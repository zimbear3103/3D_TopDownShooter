# Repository Guidelines

## Project Structure & Module Organization

- `Assets/ZombieWar/Scripts/` groups C# code into `Core`, `Player`, `Enemies`, `Combat`, `Loot`, `UI`, `Audio`, `Effects`, and `Utilities`.
- Scenes live in `Assets/ZombieWar/Scenes/`; enabled build order is `LoadScene.unity`, then `GameplayZombie.unity`. Home UI lives in gameplay; `MainMenu.unity` is disabled.
- Tests live in `Assets/Tests/`; `Assets/ZombieWar/Scenes/Tests/ScopeBTest.unity` and cloned assets isolate prototypes.
- Prefabs, ScriptableObjects, input actions, animation, particles, and artwork live in sibling folders under `Assets/ZombieWar/`.
- `Packages/manifest.json` defines dependencies. `ProjectSettings/` stores Unity configuration.

## Build, Test, and Development Commands

Use Unity **6000.6.0f1** (`ProjectSettings/ProjectVersion.txt`). Set `$env:UNITY_EDITOR` to its `Unity.exe` path.

- Open locally: `& "$env:UNITY_EDITOR" -projectPath .`
- Run: open `LoadScene.unity` and enter Play Mode for startup validation, or open `GameplayZombie.unity` for the Home > Start flow.
- Build from **File > Build Profiles** using `Assets/Settings/Build Profiles/Windows.asset` and the enabled scene order.

## Coding Style & Naming Conventions

Use four-space indentation, braces on separate lines, and PascalCase for types, methods, and properties. Private fields use `m_camelCase`; public fields use `camelCase`. Inspector settings use `[SerializeField] private`. English comments; use `#region` sparingly. Keep solutions simple and avoid unrelated refactors. No repository formatter or linter configuration is present.

## Testing Guidelines

Unity Test Framework 1.8.0 runs input/serialization/capture tests in `Assets/Tests/EditMode/` and combat tests in `Assets/Tests/PlayMode/`, using `ScopeBTestFixture`. Reuse their assembly definitions; name tests `ClassNameTests.cs` and `Method_Condition_ExpectedResult`. No coverage threshold exists.

With Editor open, use **Window > General > Test Runner** or `ScopeBTestRunnerCapture.Run` with new `.txt`/`.xml` output paths. The capture protects dirty scenes and enables Domain Reload per PlayMode run, restoring settings afterward. Use batch mode only with Editor closed:

```powershell
& "$env:UNITY_EDITOR" -batchmode -projectPath . -runTests -testPlatform EditMode -assemblyNames ZombieWar.EditMode.Tests -testResults Logs/EditMode-results.xml -logFile Logs/EditMode.log
```

For runtime tests, change the platform to `PlayMode`, the assembly to `ZombieWar.PlayMode.Tests` and the output paths to fresh files. Prototype in the test scene, tune Inspector values and play through the affected flow before integration.

## Commit & Pull Request Guidelines

Use `feature/short-change-name` branches. The first two commits use short subjects such as `add src`. Write a descriptive subject in your own words. In a PR, describe the gameplay change, link related issues and list tests run. Include a Game view screenshot or clip for visual changes.

## Risks & Repository Hygiene

Move assets with their `.meta` files to preserve GUIDs. Preserve Inspector values when renaming serialized fields. Honor Git LFS rules and exclude generated caches and builds.
