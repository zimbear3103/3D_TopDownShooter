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

### Task 3: Dynamic ammo/gun loot và lifecycle

**Files:** Create `Scripts/Loot/AmmoPickup.cs`, `LootDropController.cs` dưới prefix `Assets/ZombieWar/`; create prefabs `Assets/ZombieWar/Prefabs/Ingame/Loot/PistolAmmo.prefab`, `RifleAmmo.prefab`, `ShotgunAmmo.prefab`, `DynamicGunPickup.prefab`. Modify `Combat/WeaponPickup.cs`, `Enemies/ZombieStats.cs`, `Enemies/ZombieScriptableObject.cs`, `Core/GamePlayController.cs`, `UI/Screen/UIInGame.cs`; wire scene test. Tests: `Assets/Tests/PlayMode/LootDropTests.cs`, `PickupLifecycleTests.cs`.

**Interfaces mới:** Stats `ZombieScriptableObject Data { get; }`; data `float AmmoDropChance { get; }`, `WeaponScriptableObject GuaranteedGunDrop { get; }` (defaults25%/null, boss0/null). Loot `void BeginRun(PlayerController player, ZombieSpawner spawner, int runVersion)`, `void UpdateRunTime(float elapsedSeconds)`, `void EndRun()`. Pickup `Configure(WeaponKind kind,int rounds,int runVersion,Action<AmmoPickup> release,Action<WeaponKind,int,Vector3> collected)`, `int TryCollect(PlayerController player)`, `int RemainingRounds { get; }`, `void ResetForPool()`. Gun giữ `bool TryCollect(PlayerController player)`, thêm `ConfigureDynamic(WeaponScriptableObject data,int runVersion,Action<WeaponPickup> release)`, `ResetForPool()`. HUD `ShowAmmoPickup(WeaponKind kind,int acceptedRounds)`.

- [ ] Viết/chạy failing tests trước cho typed ownership, holstered receive, full-at-drop/full-at-collect, partial packet và trigger stay. Dùng chance0/1 cho integration; hai internal cached delegate seams trong LootDropController (`Func<float> AmmoChanceRoll`, `Func<int,int> AmmoKindIndex`) cho test boundary/call-count; production defaults Unity Random, không tạo random-service framework.
- [ ] Implement accepted-kill handler: guard current run, snapshot death position/data; chance0 của boss skip roll. Regular/carrier mặc định25% đúng một chance call; success khi roll<data.AmmoDropChance. Sau success mới build eligible-owned-with-room; rỗng không reroll/kind selection. Chọn đều một kind; kind-index call không phải ammo chance thứ hai.
- [ ] Tính ammo decision trước activate gun pickup; guaranteed gun độc lập ownership và ammo roll. Carrier Rifle rơi nhưng chưa nhặt không mở Rifle ammo trong callback đó. Giữ duplicate gun behavior hiện tại.
- [ ] AmmoPickup nhận qua trigger Enter/Stay, tìm player trên collider/parent, gate CanAct/ownership/room; không thêm Ammo tag. Actual accepted giảm RemainingRounds, feedback đúng accepted; remainder giữ lại, nhận0 không consume hoặc đổi kind.
- [ ] HUD hiện đúng loaded/reserve bằng AmmoInMagazine/ReserveAmmo, không giữ mẫu loaded/TotalAmmo cũ gây hiểu nhầm. Feedback accepted rounds không thay thế hoặc làm mất grenade/HP/timer đang có.
- [ ] Loot owner giữ root/pool ngoài map disposable; acquire/configure/activate từng instance trước acquire tiếp. Static WeaponPickup giữ RunReset restore; dynamic không subscribe resurrection, release một lần và clear callback trước callback ngoài để tránh reentrancy.
- [ ] Ammo TTL dùng elapsed từ controller: spawnElapsed+30; không clock/coroutine độc lập. BeginRun sau setup thành công, trước mở input; cập nhật elapsed ở Playing, gọi EndRun trước spawner/player/map cleanup tại resolve/OnFreeData/failure. Kiểm runVersion sau callback ngoài để không drop vào run mới.
- [ ] Tests: roll0.24999 success/0.25 fail; một kill có một chance call dù sở hữu3guns; shotgun nhiều pellet một kill; hai kill cùng frame hai instance; carrier gun+ammo; boss0roll; pause TTL không tiến,30s expires; dynamic không resurrect/reuse stale, static vẫn restore; Restart ngay trong callback không tạo loot run mới.
- [ ] Chạy hai loot test classes + AmmoInventory/Baseline; ép đủ ba loại pickup bằng fixture rồi chơi RNG tự nhiên. Ghi ammo/remaining snapshot, captures và checkpoint; không gọi chance25 đã balance chỉ vì tests pass.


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

## Accepted integration context
- Task2 passed independent review. Player HasWeapon/GetAmmoRoom query all owned instances by Data.Kind, including inactive/holstered; TryCollectAmmo alone gates CanAct. Weapon ReserveCapacity/ReserveAmmoRoom/AddReserveAmmo change reserve only. Reuse these APIs; no duplicate inventory implementation or reload/equip reset.
- Task2 final AmmoInventoryTests4/4 and BaselineCombatTests9/9 have real Editor evidence. Reuse Assets/Tests/PlayMode/ScopeBTestFixture.cs. Existing screenshot filenames in AmmoInventoryTests may refresh on rerun; accepted Task2 images are frozen under .verification/scope-b/task02-accepted/.
- Use only mcp__unity_mcp_e6cee83c8654 and confirm project root/state before work. Editor is open; no second instance, Console clearing, global SaveAssets, or save/discard of unrelated dirty assets/scenes. Preserve a dirty scene as a copy before switching.
- ScopeBTestRunnerCapture.Run(mode, newTxtPath, testFilter) supports EditMode/PlayMode. Both .txt and derived .xml must be absent. It rejects dirty scenes, temporarily enables Domain Reload for PlayMode, and restores exact memory/disk flags afterward. Wait for post-run idle/pending false before next run; zero executed cases are invalid. Use unique artifact names per RED/GREEN phase.
- PC quality currently uses cloned GPUResidentDrawer-disabled test profile after native Editor crashes. Preserve mitigation and original render asset; Task10 owns final rendering/performance decision. Other settings/assets may be dirty in memory; avoid broad saves.
- Scoped PlayerPrefs restoration in fixture protects the later recorded baseline; earliest Task1 pre-test prefs are irrecoverable. Do not guess/reset keys or call DeleteAll. M1 inactive Animator.Update warnings are explicitly deferred in ledger/Task7 brief; do not suppress them or claim pristine output.
- Task3 intentionally changes HUD from loaded/total to loaded/reserve per its checklist. Preserve grenade/HP/timer and prototype new UI/pickups in ScopeBTest before promotion. Task6 later configures actual carrier/boss enemy assets; provide/test the data interfaces here without implementing its wave schedule early.

