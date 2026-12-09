# Task requirements
Plan: docs/superpowers/plans/2026-11-17-zombie-shooter-scope-b.md
Spec: docs/superpowers/specs/2026-11-17-zombie-shooter-scope-b-design.md
## Binding Global Constraints

- Win khi sống đủ **180 gameplay seconds**, Lose khi player chết. Boss chết không tự Win; hết timer mà boss còn sống vẫn Win nếu player sống.
- Score = **kill count**, mỗi enemy chết được ghi đúng một lần; boss cũng một kill. Nhặt ammo/gun không cộng điểm.
- Giữ move/aim, auto-fire khi aim, reload, đổi súng, grenade và public signatures hiện có, gồm `OnMove`, `OnAim`, `Move`, `Facing`, `onReloadGun`, `OnThrowBomb`.
- Súng chưa sở hữu thì **không được drop ammo và không được nhặt ammo của loại đó**. Holstered owned guns vẫn eligible.
- Ammo chance **25%**, packet **12 Pistol / 12 Rifle / 3 Shotgun**, reserve cap **24/60/12** theo asset hiện tại; ammo TTL **30 gameplay seconds**.
- Không EXP, dash, upgrade1/3, hai selectable characters, support skills hoặc online leaderboard trong scope này.
- Không sửa shared ScriptableObject trong runtime. Gun trùng kind giữ behavior equip instance cũ, không đổi thành bonus ammo.
- Giữ GUID, class/namespace và serialized field names; private `m_camelCase`, public `camelCase`, Inspector `[SerializeField] private`, comment English, four spaces/Allman braces.
- Code thử trong scene test -> chỉnh thông số -> chạy thử/test bằng mắt -> mới promote vào scene/level chính. Khi gửi code cho người dùng, gửi full file.
- Không xóa asset hoặc overwrite dirty work. Git branch nếu có checkout hợp lệ: `feature/zombie-shooter-scope-b`; không tự `git init` cho snapshot hiện tại.

### Task 1: Baseline compile, test assemblies và scene test

**Files:** Create production asmdef/AssemblyInfo ở bảng trên; `Assets/Tests/EditMode/ZombieWar.EditMode.Tests.asmdef`, `Assets/Tests/PlayMode/ZombieWar.PlayMode.Tests.asmdef`, `Assets/Tests/PlayMode/ScopeBTestFixture.cs`, `BaselineCombatTests.cs`; clone scene/map/test assets vào các path đã chốt. Modify có phạm vi: input asset, `ProjectSettings/TagManager.asset`, Player/Settings/Home/InGame prefabs nếu baseline check chứng minh cần sửa; không sửa generated `.sln/.csproj`.

**Interfaces:** Production assembly tên `ZombieWar.PlayerCore`, root namespace rỗng, mọi platform, autoReferenced true; references đúng **Unity.InputSystem, Unity.Cinemachine, Unity.AI.Navigation, Unity.Animation.Rigging, Unity.TextMeshPro, UnityEngine.UI**. Giữ Effects asmref cùng tên để resolve. Hai test assemblies tên đúng filename, references production, `optionalUnityReferences=[TestAssemblies]`, autoReferenced false; EditMode chỉ Editor, PlayMode không giới hạn platform. Thêm direct package references khi test dùng package API. Friend assemblies khớp hai tên này.

- [ ] Ghi `.verification/scope-b/baseline.md`: source manifest, Editor version, Console hiện tại, scene/build settings, các `.meta` GUID và dirty/Git state. Không xóa log hoặc asset để làm baseline trông sạch.
- [ ] Restore named assembly với sáu references trên; giữ68 script ở đúng chỗ. Giữ UnityEditor drawer trong `Utils.cs` dưới `UNITY_EDITOR`. Reimport/compile, kiểm tra không missing scripts.
- [ ] Rebind/reserialize persistent calls bị ảnh hưởng bằng Unity serialization: Player OnMove/OnAim và sáu ToggleSwitchButton calls còn ghi Assembly-CSharp. Giữ target/method/arguments, không replace YAML hàng loạt hoặc thêm MovedFrom nếu chưa có lỗi cụ thể.
- [ ] Fix baseline keyboard/group pairing và Weapon/Bomb tags dựa trên control/trigger proof. Test WASD và gamepad qua PlayerInput thật; wire Settings/status fields đang null. Chỉ sửa nguyên nhân xác nhận được, giữ gameplay conversion signatures.
- [ ] Clone assets bằng Unity để có GUID mới; ScopeBTest chỉ tham chiếu test level/map/CharacterHP100, test level list chỉ có ID `scope_b_test`. Không thêm test scene vào enabled build list; baseline production CharacterHP9999/LevelData chưa đổi.
- [ ] Tạo fixture load test scene trong Editor PlayMode bằng EditorSceneManager API dưới `UNITY_EDITOR`, dọn scene/System/runtime objects sau mỗi case và restore Random state/timeScale. Test settings thao tác đúng script/toggle thật, không kiểm mỗi string assembly name.
- [ ] `BaselineCombatTests`: Start tạo player/socket/IK hợp lệ; move+aim callbacks hoạt động; reload/swap/grenade vẫn chạy; Settings/Continue và Restart không stuck; prefab thiếu required ref cho setup error có kiểm soát. Ghi video/capture Play Mode baseline.
- [ ] Chạy test mới và baseline đầy đủ bằng Test Runner; dừng task nếu import/compile hoặc serialization chưa ổn. Ghi progress/evidence; commit checkpoint nếu có Git hợp lệ, nếu không giữ manifest/snapshot, không tự init Git.


## Cấu trúc file và dependency

Các đường dẫn đầy đủ tính từ repository root. Trong từng task, `Core/`, `Player/`, `Combat/`, `Enemies/`, `Loot/`, `UI/` và `Utilities/` là path rút gọn dưới `Assets/ZombieWar/Scripts/`; `Prefabs/` là dưới `Assets/ZombieWar/`. Không đổi tên file hiện có chỉ để theo plan.

| File/nhóm mới | Trách nhiệm |
|---|---|
| `Assets/ZombieWar/Scripts/ZombieWar.PlayerCore.asmdef` | Khôi phục named assembly mà Effects asmref/UnityEvents đã tham chiếu |
| `Assets/ZombieWar/Scripts/AssemblyInfo.cs` | Friend access cho hai test assemblies, không public hóa test seams |
| `Assets/ZombieWar/Scripts/Loot/AmmoPickup.cs` | Typed reserve pickup, remainder và trigger retry |
| `Assets/ZombieWar/Scripts/Loot/LootDropController.cs` | Kill drops, run identity, TTL và dynamic pickup tracking/pool |
| `Assets/ZombieWar/Scripts/Enemies/BossAoEController.cs` | Stomp wind-up/cooldown/telegraph và single damage resolution |
| `Assets/ZombieWar/Scripts/UI/DamageNumberPresenter.cs`, `DamageNumberView.cs` | Bounded pooled accepted-damage presentation |
| `Assets/Tests/EditMode/`, `Assets/Tests/PlayMode/` | Test assemblies và test files ghi ở từng task |
| `Assets/ZombieWar/Scenes/Tests/ScopeBTest.unity` | Bản sao gameplay scene để phát triển/visual acceptance |
| `Assets/ZombieWar/ScriptableObjects/Tests/ScopeBLevel.asset`, `CharacterScopeBTest.asset` | Timed level test ID `scope_b_test`, duration180; Character test HP100 |
| `Assets/ZombieWar/Prefabs/Map/LevelMap/ScopeBTest/ScopeBMap.prefab` | Bản sao map và baked NavMesh riêng; giữ MapLevel1 baseline |
| `.verification/scope-b/` | Baseline, results XML, acceptance notes, captures và progress; không import vào Assets |

Thứ tự dependency: **1 -> 2 -> 3**; Task4/5 phát triển trên baseline test; Task6 dùng loot/variant assets; Task7 dùng scheduler; Task8/9 dùng session/HUD đã có; Task10 tích hợp toàn bộ. Đánh dấu và review từng task riêng, không gộp toàn bộ thành một thay đổi lớn.

## Chạy kiểm chứng

Nếu Editor đang mở project, chạy Test Runner trong Editor; không launch Unity CLI thứ hai vào cùng project đang bị khóa. Khi Editor đã đóng, set `UNITY_EDITOR` tới Unity6000.6.0f1 và dùng:

```powershell
& "$env:UNITY_EDITOR" -batchmode -projectPath "F:\3D_TopDownShooter" -runTests -testPlatform EditMode -assemblyNames ZombieWar.EditMode.Tests -testResults "F:\3D_TopDownShooter\.verification\scope-b\EditMode-results.xml" -logFile "F:\3D_TopDownShooter\.verification\scope-b\EditMode.log"
& "$env:UNITY_EDITOR" -batchmode -projectPath "F:\3D_TopDownShooter" -runTests -testPlatform PlayMode -assemblyNames ZombieWar.PlayMode.Tests -testResults "F:\3D_TopDownShooter\.verification\scope-b\PlayMode-results.xml" -logFile "F:\3D_TopDownShooter\.verification\scope-b\PlayMode.log"
```

Không thêm `-quit`; installed Test Framework cảnh báo flag đó ngăn command-line tests hoạt động. PASS phải có test cases thực sự được chạy, `failed=0`, không compilation errors; zero-tests không phải pass. Dùng `-testFilter` tên test class dưới đây để chạy hẹp trước, rồi chạy hai assembly sau thay đổi có liên quan. Không chạy batch tests như bằng chứng visual/layout/feel.

## Workspace rulings
- This checkout has no .git; work in place with snapshots and source manifests. Do not git init or attempt commits/worktree creation.
- The controller owns ledger/reviews. Do not dispatch subagents. No concurrent Unity mutations from other workers.


## Controller context for Task1
- Full baseline snapshot already exists at .superpowers/sdd/2026-11-17-zombie-shooter-scope-b/baseline and baseline-manifest.json (1499 files,410796529 bytes). Do not duplicate the whole snapshot. Record baseline.md and use these artifacts.
- No .git, no commits/worktrees. Do not attempt git init. Task diff will be generated against the snapshot.
- Unity Editor is open, idle, root F:/3D_TopDownShooter; use only mcp__unity_mcp_e6cee83c8654 for mutations and confirm root before doing so. Do not close Editor or launch a second instance.
- Existing Console has one MCP certificate-collection warning, captured before code changes; report it separately from any new compilation/test warning. Do not Clear Console.
- Read applicable TDD/debugging/verification skills when needed. Do not install dependencies or import external assets. Preserve unsaved editor scenes; save-copy before switching if dirty.
- Existing pre-implementation native-crash mitigation ruling is in progress.md:106 and :109: cloned PC render asset may disable GPUResidentDrawer and remain mapped to PC quality through implementation if needed for stable tests/reloads. Preserve original asset/mapping for Task10 rendering/performance decision; no native bug-fix claim. This restates prior authorization, not a new scope change.
- Write full report to .superpowers/sdd/2026-11-17-zombie-shooter-scope-b/task-01-report.md. Return only status, no-commit note, test summary, concerns and path (under15 lines).

## Scoped Task1 ruling: grenade tag repair
- Modify Assets/ZombieWar/Prefabs/Ingame/Grenade.prefab root tag to Bomb, preserving GUID and all fuse/damage/throw settings. The task requires Weapon/Bomb tag repair based on trigger proof; its initial file list omitted this necessary prefab.
- Required evidence: original Untagged trigger does not collect (bomb1->1); tagged pickup collects (1->2) and deactivates; a thrown grenade keeps BombPickup disabled and is not self-collected, with one inventory decrement.
- Ruling refinement: Unity-native serialization may write previously implicit m_explodeDamage:80 on Grenade.prefab; accept only as explicit preservation of existing effective C# default80. No damage/fuse/radius/force rebalance authorized; report exact delta and readback.

## Scoped Task1 ruling: safe reusable test capture
- ScopeBTestRunnerCapture.Run must reject any loaded dirty scene before changing SessionState, output files, or starting a test run. Preserve user scenes and never guess their pre-run state.
- Add a focused EditMode regression using an owned additive scene: mark it dirty, assert rejection identifies it, verify session/output state stays intact, and close only the owned scene without saving. A retained empty fixture scene is permitted if the runner's untitled InitTestScene prevents creating an additive scene.
- Run only the changed guard regression after the existing latest baseline suite evidence; no unchanged full PlayMode rerun is required.

## Scoped Task1 ruling: repeatable PlayMode discovery
- Installed Test Framework 1.8.0 has an observed assembly-cache lifecycle failure when Enter Play Mode disables Domain Reload: later runs discover zero tests. Preserve the package; do not patch Library/PackageCache or upgrade dependencies.
- Harden the reusable capture to enable Domain Reload for its PlayMode run only, recording and restoring the exact prior EditorSettings flags/enabled state on completion or synchronous execution failure. Keep validation/dirty-scene rejection ahead of session/settings mutations. Preserve the caller's Scene Reload choice where possible.
- Record original settings (currently enabled=1, flags=3), the prior zero-case reproduction, and exact after-run restoration. Run one full PlayMode assembly against the final fixture/capture and require real cases; then only the changed dirty guard regression if its assertions changed. This is justified verification of the changed fixture and runner, superseding earlier no-unchanged-repeat guidance.
