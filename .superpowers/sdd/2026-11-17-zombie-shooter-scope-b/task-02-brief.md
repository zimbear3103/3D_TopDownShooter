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

### Task 2: Reserve API cho đúng weapon ownership

**Files:** Modify `Assets/ZombieWar/Scripts/Player/PlayerController.cs`, `Assets/ZombieWar/Scripts/Combat/WeaponController.cs`; create `Assets/Tests/PlayMode/AmmoInventoryTests.cs`.

**Interfaces mới:** Player `bool HasWeapon(WeaponKind kind)`, `int GetAmmoRoom(WeaponKind kind)`, `int TryCollectAmmo(WeaponKind kind, int requestedRounds)`; Weapon `int ReserveCapacity { get; }`, `int ReserveAmmoRoom { get; }`, `int AddReserveAmmo(int requestedRounds)`. Không đổi signature hoặc behavior public cũ.

- [ ] Viết/chạy failing tests: unowned trả0; owned-but-holstered có room; Pistol room24/Rifle60/Shotgun12 khi reserve rỗng; request âm/0/invalid enum/int.MaxValue an toàn; room1/request12 nhận1.
- [ ] Implement lookup bằng owned inventory/Data.Kind, không dùng ActiveWeapon hoặc activeInHierarchy. Player collect gate `CanAct`; weapon add không gate active/enabled của holstered gun.
- [ ] Clamp số thực nhận trước phép cộng để tránh overflow. Chỉ tăng reserve; không gọi Configure/Initialize/ResetWeapon/OnRefillAllAmmo, không equip/reload.
- [ ] Test pickup giữa reload: loaded ammo và next-shot deadline không đổi; reload không restart/cancel; bullet đã launch vẫn bay; reload kết thúc dùng reserve mới. Test duplicate gun giữ đúng instance/ammo và behavior equip cũ.
- [ ] Chạy AmmoInventoryTests -> baseline combat tests; thử bằng mắt Pistol active/Rifle holstered nhận đúng đạn. Ghi kết quả và checkpoint.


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

## Integration context from Task1
- Reuse Assets/Tests/PlayMode/ScopeBTestFixture.cs and the existing BaselineCombatTests conventions. The fixture loads the isolated ScopeBTest scene and runtime System prefab; production Character/LevelData remain unchanged.
- Editor is open on this project. Use only mcp__unity_mcp_e6cee83c8654 for Unity changes and confirm root/state first. Do not launch another Editor, clear Console, or discard unsaved scenes.
- Reuse ScopeBTestRunnerCapture.Run(mode, uniqueOutputPath, testFilter) in Editor; mode is EditMode or PlayMode. Output must be a new .txt path with no existing derived .xml. The guard rejects loaded dirty scenes. Confirm real test cases ran; zero-case outputs are not passes.
- Capture temporarily enables Domain Reload for PlayMode (Test Framework1.8.0 cache defect), defers exact native memory/disk settings restoration until post-run idle, and preserves Scene Reload choice. Wait for pending restoration false and settings restored before next run; do not bypass helper or independently change Enter Play Mode flags. Task1 final proof is PlayMode9/9 plus Settings1/1 with exact baseline settings hash, and output guards4/4.
- Other ProjectSettings objects/assets are already dirty in memory. Do not use global SaveAssets or save/discard unrelated state; use only necessary scoped Unity serialization. Test1 Minor M1 inactive Animator.Update warnings are deferred in ledger, not a new ammo regression or warning-free baseline claim.
- A cloned test PC render asset with GPUResidentDrawer disabled remains mapped to PC quality after native Editor crashes. Preserve this current mitigation; original render asset is intact and Task10 owns the final rendering decision.
- Keep scoped PlayerPrefs isolation and finally-based restoration in the fixture. Pre-isolation preference state from the first Task1 runs is unknown; do not guess/reset it or call DeleteAll.
- Task1 report and review artifacts in this directory contain exact final evidence and any parked findings. Read only relevant interface/evidence pointers; do not reread the entire plan.

