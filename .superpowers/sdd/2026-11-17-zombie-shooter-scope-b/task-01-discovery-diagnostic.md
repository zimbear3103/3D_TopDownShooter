# Task 01 PlayMode zero-case diagnostic

Date: 2026-11-17. Read-only diagnosis; no Unity execution, source/settings/package edits, log clearing, Editor launch/close, or additional test runs performed. Only this diagnostic artifact was written. Source remained frozen.

## Diagnosis

The installed Test Framework has a concrete static-cache lifecycle defect when Domain Reload is disabled. It explains the successful first PlayMode run after script/domain reload followed by repeated empty runs. This is strongly supported by package control flow and the observed log sequence; a controlled post-fix runtime run has not been performed by this diagnostic worker.

Installed package: `Library/PackageCache/com.unity.test-framework@7a3849e09bd0/package.json:4`, version **1.8.0**.

Baseline project settings: `ProjectSettings/EditorSettings.asset:29-30` has `m_EnterPlayModeOptionsEnabled: 1`, `m_EnterPlayModeOptions: 3` (DisableDomainReload | DisableSceneReload). The actual test launches also log both reloads disabled.

All package paths below are relative to `Library/PackageCache/com.unity.test-framework@7a3849e09bd0/`:

1. `UnityEngine.TestRunner/Utils/AssemblyProvider/PlayerTestAssemblyProvider.cs:12-19` caches assemblies in static `m_LoadedAssemblies`; its `SubsystemRegistration` reset **clears the list without assigning null**.
2. The same file at `:35-42` returns immediately from `LoadAssemblies()` whenever that list is non-null. Therefore a later play entry without Domain Reload clears the existing list, then the constructor skips repopulating it. Repeating the same run cannot recover it.
3. `UnityEngine.TestRunner/TestRunner/PlaymodeTestsController.cs:141-146` creates this provider, passes its user-assembly list into the runtime runner, and invokes RunStarted using the resulting tree.
4. `UnityEngine.TestRunner/NUnitExtensions/Runner/UnityTestAssemblyRunner.cs:75-88` repeats PlayMode flags over the received assembly count. An empty assembly list yields an empty platform array.
5. `UnityEngine.TestRunner/NUnitExtensions/UnityTestAssemblyBuilder.cs:74-77,113-127` constructs the project-root suite, adds assembly children only from that input, and sets root platform from merged flags. Empty input explains both **no assembly node** and root **platform=0**, exactly as in the latest zero-case XML.

## Evidence and known-working comparison

`ScopeBTestRunnerCapture.cs:48-51` specifies PlayMode plus `ZombieWar.PlayMode.Tests`; exact test names are optional. The asmdef at `Assets/Tests/PlayMode/ZombieWar.PlayMode.Tests.asmdef:2-13` matches that name, has TestAssemblies enabled, and is not Editor-only. `BaselineCombatTests.cs:161-162` still declares the exact Settings UnityTest. No filter spelling change is supported by this evidence.

| Artifact | Evidence |
| --- | --- |
| `.verification/scope-b/PlayMode-baseline-final4.xml:2` | 8 total, 8 passed; text line 1 discovered 8. |
| `.verification/scope-b/PlayMode-settings-home-final.xml:2,7,16` | 1 executed/passed, assembly tree 8 cases, exact `BaselineCombatTests.Settings_ContinueAndRestart_ResumeGameplay`. |
| `.verification/scope-b/PlayMode-malformed-player.xml:2,7,16` | 1 executed/passed, assembly tree 9 cases. |
| `.verification/scope-b/PlayMode-settings-fixture-final.xml:2-7` | 0 cases/executed, no assembly/fixture node, platform 0. |
| `.verification/scope-b/PlayMode-settings-fixture-retry.xml:2-7` | Same empty shape, despite verified exact fullname. |
| `.verification/scope-b/PlayMode-baseline-fixture-final.xml:2-7` | Same empty shape with null test-name filter. |

The text capture does not merely count selected test names: a working single-test run reports the complete runtime tree (8 or 9 cases), whereas these zero runs report an empty tree. The absence of a fixture means its setup/teardown body did not run. The new teardown finally at `ScopeBTestFixture.cs:58-98` cannot explain this pre-execution empty-assembly signature. Its correctness still needs an actual post-change baseline run.

The default `C:/Users/kiend/AppData/Local/Unity/Editor/Editor.log` is only a startup stub. It explicitly redirects subsequent output to **`F:/3D_TopDownShooter/Logs/Editor.log`**. The latter is the relevant log. Line positions below use PowerShell Get-Content line enumeration (rg positions differ by one because of an embedded line terminator earlier in this log):

- `Logs/Editor.log:30342-30359`: PlayMode test assembly recompiles successfully and MonoManager reload begins; `:30375-30377` confirms successful assembly reload.
- `:30986-30988`: next PlayMode entry has Reload Domain/Scene disabled; `:31112` saves successful `PlayMode-malformed-player.xml`.
- `:31203-31207`, `:31281-31285`, `:31358-31362`: following three launches retain disabled Domain Reload and save the three empty XML files. **No assembly/domain reload occurs between that valid run and these empty runs.**
- Earlier recurrence: `:22004` domain reload -> successful baseline-final2 saved `:23455`; next no-reload entry `:23609` -> empty final3 saved `:23613`; new domain reload `:23736` -> successful final4 saved `:25321`. The shape existed before the latest teardown change.

## Capture/API/cache alternatives checked

- Capture registration/output is operating: `ScopeBTestRunnerCapture.cs:14-15,57-66` receives RunStarted, suite result, and RunFinished and saves matching XML. These are actual empty runtime-tree results, not missing callbacks or incomplete files.
- The API itself does not retain discovery state in this instance: `UnityEditor.TestRunner/Api/TestRunnerApi.cs:51-85` schedules a new job for Execute. Recreating the capture API is not an evidence-backed fix.
- Editor test-list cache is distinct: `TestRunner/Utils/TestListCache.cs:57-62` clears on script reload; `Api/TestRunnerApi.cs:169-187` uses that cache for RetrieveTestList. The runtime failure path above instead uses PlayerTestAssemblyProvider. Clearing UI/discovery caches is not justified.
- Runtime name/assembly filters run against an already loaded tree. `RuntimeTestRunnerFilter.cs` builds those filters; `PlaymodeTestsController.cs:144-149` loads and reports the tree before invoking the filtered run. A wrong exact name would not explain an empty runtime tree with platform 0, and removing testNames already produced the same result.

## One minimally invasive proposed fix/probe

Implement a **per-PlayMode-test-run Domain Reload override in the existing capture helper**, preserving scene-reload policy and restoring the exact original settings. Do not edit package source or permanently change project settings.

- After all existing idle/dirty-scene/output guards pass, save both original `EditorSettings.enterPlayModeOptionsEnabled` and the entire integer `EditorSettings.enterPlayModeOptions` into uniquely scoped SessionState keys. Baseline values here are enabled=true/options=3; restoration must use saved values rather than hardcode them.
- For this PlayMode run only, remove `EnterPlayModeOptions.DisableDomainReload` from the options. Leave the enabled value and other flags intact. Here that changes effective options 3 -> 2, enabling Domain Reload while preserving DisableSceneReload.
- SessionState is required because the override deliberately causes domain reload. Ordinary static fields are insufficient. Keep the existing InitializeOnLoad callback registration/output SessionState behavior.
- Execute one complete PlayMode assembly run against the frozen fixture (9 currently declared UnityTests), using a new evidence path. A zero result remains invalid. If it fails or remains empty, stop and inspect that evidence; do not repeat-run in a loop.
- Restore the exact original enabled flag/options only **after returning to Edit Mode**; handle synchronous Execute failure immediately when still idle, and carry pending restoration across reload/cancellation. Preserve the saved state until restoration succeeds. Make the restore path idempotent.

**RunFinished timing matters:** `TestRun/Tasks/PlayModeRunTask.cs:29-40` invokes/wires RunFinished while still in Play Mode. `TestRun/TaskList.cs:80-85` executes PlayModeRunTask before ExitPlayModeTask. Therefore RunFinished should save results and mark restoration pending, not restore the options synchronously. Use an InitializeOnLoad-installed EditMode transition/update handler that waits for `!EditorApplication.isPlayingOrWillChangePlaymode` (and not compiling/updating) to restore; avoid changing policy during the pending exit transition. `RestoreProjectSettingsTask.cs:15-22` restores only console pause/runInBackground, so UTF does not restore this override for the helper.

Expected discriminating result: with fresh domain state on play entry, provider cache starts null, assemblies are loaded, runtime tree is nonempty and root platform is PlayMode. This should remove the discovery blocker; individual test assertions may still fail and must be reported normally. Acceptance includes exact settings restoration and an idle/clean Editor, alongside nonzero XML results.

## Risks and limits

- The controlled fix/probe was **not implemented or run** here. The diagnosis is source/log-backed; runtime confirmation belongs to the original worker.
- Enabling Domain Reload adds startup time and resets gameplay statics for that validation run. It does not establish disabled-Domain-Reload gameplay correctness.
- Domain reload resets static restoration state, and RunFinished precedes play exit; careless restoration can leak settings or alter exit semantics. SessionState plus post-exit restoration is necessary.
- Existing valid passes retain their original code/coverage boundaries. The three latest zero results provide no fixture validation and must not be labeled passes.

## Addendum: native persistence after deferred restoration

Read-only follow-up: root reports the scoped run now executed 9/9 and recorded in-memory flags 3 -> 2 -> 3. A filesystem read during this follow-up still showed `ProjectSettings/EditorSettings.asset:29-30` enabled=1/options=2. This confirms that in-memory restoration alone is insufficient evidence of on-disk restoration; this worker did not change settings or run tests.

**Correction: the earlier recommendation to serialize the live persistent EditorSettings object with `InternalEditorUtility.SaveToSerializedFileAndForget` is withdrawn.** Root reports native runtime rejected that object because it is already persistent. The attempted target was an isolated preview under `.verification`, so that rejection did not write ProjectSettings. The examples below establish availability of the untracked serializer, but not compatibility with this built-in persistent object. Treating nonpersistent settings-singleton examples as equivalent was incorrect.

Evidence for this route:

- Installed local example `Library/PackageCache/com.unity.render-pipelines.universal@8457e85b8184/Editor/DefaultScene/UniversalProjectSettings.cs:69-81` uses this native serializer to save its settings singleton. `Library/PackageCache/com.unity.2d.sprite@947350d67f82/Editor/ProjectSettings/SpriteFrameModuleSettings/SpriteFrameModuleSettingsAsset.cs:54-57` explicitly uses it for an asset under ProjectSettings. The method name is also present in the installed Unity 6000.6.0f1 `UnityEditor.CoreModule.dll`.
- Unity's own [AssetSettingsProvider reference source](https://github.com/Unity-Technologies/UnityCsReference/blob/master/Editor/Mono/Settings/Providers/AssetSettingsProvider.cs) loads settings objects using `AssetDatabase.LoadAllAssetsAtPath`; [EditorSettingsInspector reference source](https://github.com/Unity-Technologies/UnityCsReference/blob/master/Editor/Mono/Inspector/EditorSettingsInspector.cs) creates that provider for `ProjectSettings/EditorSettings.asset` (lines 1193-1198 in the inspected master source). This supports obtaining the current settings object through that path, rather than constructing a new EditorSettings instance or loading an unrelated copy.
- Unity's [InternalEditorUtility native binding](https://github.com/Unity-Technologies/UnityCsReference/blob/master/Editor/Mono/InternalEditorUtility.bindings.cs) exposes the public serializer wrapper at inspected source lines 504-512 and forwards it to native `SaveToSerializedFileUntracked`; text serialization is an explicit parameter. The [EditorSettings binding](https://github.com/Unity-Technologies/UnityCsReference/blob/master/Editor/Mono/EditorSettings.bindings.cs) identifies EditorSettings as a native UnityEngine.Object and routes static properties to its native singleton. These upstream sources are reference evidence, not a claim that their master revision exactly matches the installed Editor.

These sources do **not** support retrying the rejected live-object serialization route. No successful disk-save claim is made by this diagnostic worker.

### Persistent-asset save API boundary

- Installed `C:/Program Files/Unity/Hub/Editor/6000.6.0f1/Editor/Data/Managed/UnityEngine/UnityEditor.CoreModule.xml:4652-4669` documents SaveAssetIfDirty as saving the supplied dirty asset and SaveAssets as saving all unsaved asset changes; `:24732-24736` documents SetDirty as marking its target dirty. This documentation does not explicitly guarantee built-in EditorSettings persistence.
- [Unity AssetDatabase binding](https://github.com/Unity-Technologies/UnityCsReference/blob/master/Modules/AssetDatabase/Editor/ScriptBindings/AssetDatabase.bindings.cs), inspected master lines 594-610, exposes native SaveAssets and SaveAssetIfDirty(GUID). The Object overload calls the GUID overload only if TryGetGUIDAndLocalFileIdentifier succeeds, otherwise it returns without saving. The [EditorUtility binding](https://github.com/Unity-Technologies/UnityCsReference/blob/master/Editor/Mono/EditorUtility.bindings.cs), inspected lines 75-76, forwards SetDirty to native SetDirtyObjectOrScene. Native implementations are unavailable in this C# reference; these bindings alone cannot prove built-in save behavior.
- Root subsequently reports the worker confirmed **SaveAssetIfDirty is a no-op for this already-dirty built-in object**. Do not propose it again. Global SaveAssets was deliberately avoided because unrelated settings/assets may already be dirty, and its scope includes all unsaved assets.
- Root reports native LoadSerializedFileAndForget returns a detached nonpersistent EditorSettings carrying disk flags2 while the live singleton remains3. The original worker is validating that detached route using an isolated preview and comparison of all other content. This diagnostic worker did not invoke that API or validate its result and makes no recommendation to write the real settings file before the worker's preview succeeds.

Research stopped at root's instruction. No additional Unity calls, source/settings mutations, or test runs were performed by this diagnostic worker. Runtime evidence from the original worker takes precedence over generic package/reference examples.
