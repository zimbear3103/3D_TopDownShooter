# Zombie Shooter Scope B Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Hoàn thiện loot theo loại súng, military map, feedback, ba zombie thường, 10 waves, boss, UI và Top5 LOCAL; giữ core shooter/survival đã duyệt.

**Architecture:** Mở rộng controllers và data hiện có; thêm LootDropController, AmmoPickup, BossAoEController và hai damage-text components có trách nhiệm cụ thể. GamePlayController giữ time authority/run lifecycle; ZombieSpawner giữ spawn/pool/named encounters. Không tạo ability framework, backend hoặc state-machine hierarchy mới.

**Tech Stack:** Unity6000.6.0f1, C#, Input System1.20.0, URP17.6.0, Navigation2.0.14, Cinemachine/Animation Rigging6.6.0, uGUI/TMP và Unity Test Framework1.8.0.

**Spec:** [Design đã được người dùng duyệt](../specs/2026-11-17-zombie-shooter-scope-b-design.md).

**Status:** Chỉ lập plan; **mọi checkbox bên dưới đều chưa thực hiện**. Các test/command là việc cần chạy khi triển khai, không phải kết quả đã có.

## Global Constraints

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

## Review Focus

1. Callback cũ sau Restart/Home hoặc pool reuse không được tạo loot/damage trong run mới: Task3/6/7.
2. Ownership của holstered gun, full reserve và pickup giữa reload không đổi combat state: Task2/3.
3. Long frame nhảy qua nhiều wave, cap đầy hoặc thiếu safe spawn vẫn giữ named encounter pending, không duplicate: Task6.
4. Pause giữ wind-up/cooldown/TTL; death/reset hủy chúng; không dùng cùng một cancel path cho hai trường hợp: Task3/7/8.
5. Top5 JSON hỏng, tie, score0 và popup show lại không mất preferences/best hoặc ghi duplicate: Task9.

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

---

### Task 1: Baseline compile, test assemblies và scene test

**Files:** Create production asmdef/AssemblyInfo ở bảng trên; `Assets/Tests/EditMode/ZombieWar.EditMode.Tests.asmdef`, `Assets/Tests/PlayMode/ZombieWar.PlayMode.Tests.asmdef`, `Assets/Tests/PlayMode/ScopeBTestFixture.cs`, `BaselineCombatTests.cs`; clone scene/map/test assets vào các path đã chốt. Modify có phạm vi: input asset, `ProjectSettings/TagManager.asset`, Player/Settings/Home/InGame prefabs nếu baseline check chứng minh cần sửa; không sửa generated `.sln/.csproj`.

**Interfaces:** Production assembly tên `ZombieWar.PlayerCore`, root namespace rỗng, mọi platform, autoReferenced true; references đúng **Unity.InputSystem, Unity.Cinemachine, Unity.AI.Navigation, Unity.Animation.Rigging, Unity.TextMeshPro, UnityEngine.UI**. Giữ Effects asmref cùng tên để resolve. Hai test assemblies tên đúng filename, references production, `optionalUnityReferences=[TestAssemblies]`, autoReferenced false; EditMode chỉ Editor, PlayMode không giới hạn platform. Thêm direct package references khi test dùng package API. Friend assemblies khớp hai tên này.

- [x] Ghi `.verification/scope-b/baseline.md`: source manifest, Editor version, Console hiện tại, scene/build settings, các `.meta` GUID và dirty/Git state. Không xóa log hoặc asset để làm baseline trông sạch.
- [x] Restore named assembly với sáu references trên; giữ68 script ở đúng chỗ. Giữ UnityEditor drawer trong `Utils.cs` dưới `UNITY_EDITOR`. Reimport/compile, kiểm tra không missing scripts.
- [x] Rebind/reserialize persistent calls bị ảnh hưởng bằng Unity serialization: Player OnMove/OnAim và sáu ToggleSwitchButton calls còn ghi Assembly-CSharp. Giữ target/method/arguments, không replace YAML hàng loạt hoặc thêm MovedFrom nếu chưa có lỗi cụ thể.
- [x] Fix baseline keyboard/group pairing và Weapon/Bomb tags dựa trên control/trigger proof. Test WASD và gamepad qua PlayerInput thật; wire Settings/status fields đang null. Chỉ sửa nguyên nhân xác nhận được, giữ gameplay conversion signatures.
- [x] Clone assets bằng Unity để có GUID mới; ScopeBTest chỉ tham chiếu test level/map/CharacterHP100, test level list chỉ có ID `scope_b_test`. Không thêm test scene vào enabled build list; baseline production CharacterHP9999/LevelData chưa đổi.
- [x] Tạo fixture load test scene trong Editor PlayMode bằng EditorSceneManager API dưới `UNITY_EDITOR`, dọn scene/System/runtime objects sau mỗi case và restore Random state/timeScale. Test settings thao tác đúng script/toggle thật, không kiểm mỗi string assembly name.
- [x] `BaselineCombatTests`: Start tạo player/socket/IK hợp lệ; move+aim callbacks hoạt động; reload/swap/grenade vẫn chạy; Settings/Continue và Restart không stuck; prefab thiếu required ref cho setup error có kiểm soát. Ghi video/capture Play Mode baseline.
- [x] Chạy test mới và baseline đầy đủ bằng Test Runner; dừng task nếu import/compile hoặc serialization chưa ổn. Ghi progress/evidence; commit checkpoint nếu có Git hợp lệ, nếu không giữ manifest/snapshot, không tự init Git.

### Task 2: Reserve API cho đúng weapon ownership

**Files:** Modify `Assets/ZombieWar/Scripts/Player/PlayerController.cs`, `Assets/ZombieWar/Scripts/Combat/WeaponController.cs`; create `Assets/Tests/PlayMode/AmmoInventoryTests.cs`.

**Interfaces mới:** Player `bool HasWeapon(WeaponKind kind)`, `int GetAmmoRoom(WeaponKind kind)`, `int TryCollectAmmo(WeaponKind kind, int requestedRounds)`; Weapon `int ReserveCapacity { get; }`, `int ReserveAmmoRoom { get; }`, `int AddReserveAmmo(int requestedRounds)`. Không đổi signature hoặc behavior public cũ.

- [x] Viết/chạy failing tests: unowned trả0; owned-but-holstered có room; Pistol room24/Rifle60/Shotgun12 khi reserve rỗng; request âm/0/invalid enum/int.MaxValue an toàn; room1/request12 nhận1.
- [x] Implement lookup bằng owned inventory/Data.Kind, không dùng ActiveWeapon hoặc activeInHierarchy. Player collect gate `CanAct`; weapon add không gate active/enabled của holstered gun.
- [x] Clamp số thực nhận trước phép cộng để tránh overflow. Chỉ tăng reserve; không gọi Configure/Initialize/ResetWeapon/OnRefillAllAmmo, không equip/reload.
- [x] Test pickup giữa reload: loaded ammo và next-shot deadline không đổi; reload không restart/cancel; bullet đã launch vẫn bay; reload kết thúc dùng reserve mới. Test duplicate gun giữ đúng instance/ammo và behavior equip cũ.
- [x] Chạy AmmoInventoryTests -> baseline combat tests; thử bằng mắt Pistol active/Rifle holstered nhận đúng đạn. Ghi kết quả và checkpoint.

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

### Task 4: Military map và camera dễ đọc

**Files:** Modify `Assets/ZombieWar/Prefabs/Map/LevelMap/ScopeBTest/ScopeBMap.prefab` và baked NavMesh data của bản sao; `Assets/ZombieWar/Scenes/Tests/ScopeBTest.unity`; test `Assets/Tests/PlayMode/ScopeBMapTests.cs`.

**Interfaces:** Giữ `LevelMap.PlayerSpawnPoint`, `ZombieSpawnPoints`, `NavMeshSurface`, `TryValidate(out string error)`; runtime không bake NavMesh. Camera vẫn qua CameraManager/Cinemachine target hiện có.

- [ ] Capture baseline map/camera30 trước thay đổi. Tạo sân trung tâm thoáng, tuyến tiếp tế có routes vòng, vành đai nguy hiểm; đặt radio/tents/tower/vehicles/trees làm landmarks và props cao ra rìa đường nhìn chính.
- [ ] Khu boss chứa circle3m và khoảng né rõ; dời static Rifle/Shotgun pickup khỏi tuyến chính của map test để carrier mở gun. Giữ asset/baseline, ammo crate chức năng cũ nhưng đặt vị trí có rủi ro tiếp cận.
- [ ] So camera30/40/50 với cùng player/route/frame; chọn theo player/enemy/projectile/AoE visibility, không theo một screenshot riêng. Ghi góc/camera settings cuối và lý do, không đổi move/aim axes.
- [ ] Bake NavMesh bản sao với root/surface world scale1; giữ14 spawn points hợp lệ, ngoài props và connected tới combat area. Test từng spawn đi tới player; invalid/no-safe point cho lỗi setup có kiểm soát, không runtime bake.
- [ ] `ScopeBMapTests` kiểm validate, source-to-target path và safety radius; chạy Play Mode routes thực tế, capture occlusion tại landmarks/corners. Asset-only changes không cần test mirror transform từng prop. Ghi visual review và checkpoint.

### Task 5: Pooled damage numbers và hit/pickup feedback

**Files:** Create `Assets/ZombieWar/Scripts/UI/DamageNumberPresenter.cs`, `DamageNumberView.cs`, `Assets/ZombieWar/Prefabs/UI/DamageNumber.prefab`; modify `UI/Screen/UIInGame.cs`, `Enemies/ZombieController.cs` HandleDamaged, `Prefabs/UI/UIScreen/UIInGame.prefab`; test `Assets/Tests/PlayMode/DamagePresentationTests.cs`.

**Interfaces mới:** Presenter `void ShowDamage(float amount,Vector3 worldPosition)`, `void Clear()`; HUD `void ShowDamageNumber(float amount,Vector3 worldPosition)`. View chỉ giữ position/lifetime/release callback, không giữ zombie reference. Presenter scene-owned, không thêm singleton.

- [ ] Viết/chạy failing tests: accepted hit có text; rejected/zero/NaN damage không có; corpse reuse không đổi target text cũ; clear khi resolve/restart.
- [ ] Hook sau `ZombieStats.Damaged`, không phát số từ bullet trước khi damage được chấp nhận. Display DamageInfo.amount, kể cả incoming overkill; không thay đổi damage hoặc kill logic để làm text.
- [ ] Prewarm64 views, active cap64; đầy thì recycle số cũ nhất. Screen Space Overlay: WorldToScreenPoint -> ScreenPointToLocalPointInRectangle với camera null; reject sau camera/invalid coordinate, không gán pixel trực tiếp vào anchoredPosition.
- [ ] Dùng scaled time để number đứng lại khi pause; clear khi HUD disable/resolve/OnFreeData. Không double-release khi Clear và callback cùng frame.
- [ ] Chạy DamagePresentationTests cho shotgun burst, grenade nhiều target, camera thiếu, pause và restart. Test bằng mắt muzzle/flash/trail/explosion/dissolve/pickup icon-label tại camera đã chọn; tune readability trước tăng emission. Ghi evidence và checkpoint.

### Task 6: Ba zombie thường, timeline10 waves và carriers

**Files:** Modify `Enemies/ZombieSpawner.cs`, `Core/LevelScriptableObject.cs`, `Core/GamePlayController.cs`, `UI/Screen/UIInGame.cs`; create data `Assets/ZombieWar/ScriptableObjects/Enemies/{Walker,Runner,Tank,RifleCarrier,ShotgunCarrier,BossBrute}.asset` và prefabs cùng tên dưới `Assets/ZombieWar/Prefabs/Ingame/Enemies/`; update ScopeBLevel/test scene; tests `Assets/Tests/EditMode/WaveConfigurationTests.cs`, `Assets/Tests/PlayMode/WaveScheduleTests.cs`.

**Interfaces mới:** `WaveProgressionMode` enum SpawnQuota=0/SurvivalTimeline=1, Level `WaveProgression` và `NamedEncounters`; Wave `float StartSecond { get; }`. Serializable named definition (cùng LevelScriptableObject.cs) có stable ID `rifle_carrier`/`shotgun_carrier`/`boss`, dueWaveNumber3/6/10 và ZombieController prefab. Spawner `int CurrentWaveNumber { get; }`, `event Action<int> WaveChanged`, `event Action<ZombieController> BossSpawned`, `void UpdateRunSchedule(float elapsedSeconds)`; giữ BeginRun/PrepareForSpawn/IsSpawnReady/ZombieKilled.

- [ ] Viết/chạy failing config/timeline tests: default mode0 không đổi dữ liệu cũ; timed starts0,15,30,45,60,75,90,105,120,135; NaN/negative/không tăng, first khác0, last>=duration, duplicate encounter ID, missing component/NavMesh type hoặc cap<4 bị reject.
- [ ] Tạo Walker100HP/speed2/damage10; Runner60/3/8; Tank300/1.2/20. Phân biệt silhouette/material/cadence và kiểm collider/agent/stride theo scale. Carrier dùng data riêng guaranteed Rifle/Shotgun100%; boss ammo0. Boss prefab ở task này dùng generic living/death setup nhưng chưa promote gameplay boss attack trước Task7.
- [ ] Author wave composition:1–2 Walker;3–4 thêm Runner;5–9 thêm Tank và tăng áp lực;10 giảm normal pressure cho boss. Group counts/interval là tuning trong scene, ghi bảng cuối; không tăng đồng thời HP/density đến mức che hết telegraph.
- [ ] Implement schedule theo elapsed controller, CurrentWaveNumber1-based; cùng time không phát lại event. Phase đổi reset group/quota/timer, discard quota cũ; timed quota cycle trong phase, không tự advance wave hoặc catch-up burst. Quota mode cũ tiếp tục lặp wave cuối như trước.
- [ ] Queue mọi encounter dueTime<=elapsed chưa spawned/pending, không chỉ xét current wave bằng3/6/10. Long frame29->76 queue cả hai carrier. Spawner Update xử lý nhiều nhất một named spawn attempt/frame; failed safe spawn giữ pending, không commit flag. Commit sau Prepare/activate/IsSpawnReady thành công; flag giữ sau death, clear khi EndRun/BeginRun.
- [ ] Track living normal riêng, tối đa97; total living gồm normal+named tối đa100, corpse không chiếm cap. Giữ pool/validation/safety5 và agent type của map; không force teleport vào prop/player để đạt timeline.
- [ ] GPC mở first Playing gate rồi schedule0. Tick validate -> giảm RemainingTime -> hết timer resolve trước; nếu còn chơi gọi UpdateRunSchedule(duration-remaining) và Loot.UpdateRunTime đúng một lần. Subscribe WaveChanged/BossSpawned đối xứng; seed HUD từ CurrentWaveNumber ngay sau Subscribe vì BeginRun có thể đã phát wave1 trước listener.
- [ ] HUD `SetWaveNumber(int waveNumber)` và kill count giữ cached refresh. Sau BossSpawned route boss.Stats tới BindBoss được Task7 bổ sung; chưa có HUD thì không spawn lại để tìm lại event.
- [ ] Test boundary14.99/15/30/75/135/180, jump29->76, repeat tick, failed readiness/retry, total97+3=100, named chết không respawn, old quota mode regression, Restart reset flags. Chạy180s một lượt, ghi timeline/carrier captures và checkpoint.

### Task 7: Boss stomp, lifecycle và HP HUD

**Files:** Create `Assets/ZombieWar/Scripts/Enemies/BossAoEController.cs`, `Assets/ZombieWar/Prefabs/Effect/BossStompTelegraph.prefab`; modify `Enemies/ZombieController.cs`, BossBrute prefab/data, `UI/Screen/UIInGame.cs`, InGame prefab, `Core/GamePlayController.cs`; tests `Assets/Tests/PlayMode/BossStompTests.cs`, `BossHudTests.cs`.

**Interfaces mới:** Boss `void ResetForSpawn(PlayerStats target)`, `bool TickAttack(float gameplayDeltaTime)` (true yêu cầu agent dừng), `bool IsWindingUp { get; }`, `void CancelAttack()`. HUD `void BindBoss(ZombieStats stats)`, `void ClearBoss()`. Boss owns stomp timers/center; ZombieController vẫn owns agent/chase/knockback/animation/death.

- [ ] Viết/chạy failing tests với data đã duyệt: HP1200, radius3, wind-up1.2, cooldown6 sau resolve, damage25; ready first spawn, attack chỉ khi target distanceXZ<=3.
- [ ] Hook optional BossAoE trong UpdateMovement; boss bỏ toàn bộ normal melee branch và `OnAttackHit` return khi có boss component. Cooldown chase tới holding distance2.5; wind-up stop agent. Named boss validation bắt buộc component enabled/configured, không silently fallback sang melee. Không subclass/copy ZombieController hoặc điều khiển agent đồng thời từ hai owners.
- [ ] Lock ground center tại boss khi wind-up bắt đầu; circle3m khớp disk XZ, bỏ cover. Khi wind-up hết, target còn sống/trong disk nhận damage một lần; miss vẫn bắt đầu cooldown6. Resume chase sau resolve; không tự PlayerWin khi boss chết.
- [ ] Gameplay gate false chỉ ngừng tick, không cancel wind-up khi Pause. Spawn reset/Death/PrepareForPool/ClearRuntimeState/run end mới CancelAttack và clear telegraph/token; knockback không cho normal melee lọt qua.
- [ ] BossSpawned chỉ là thông báo reference đã ready. BindBoss render current/max ngay và subscribe HealthChanged; ClearBoss unsubscribe/hide khiHP0/resolve/OnFreeData/HUD disable. Không dò boss bằng tên hoặc tự instantiate từ HUD.
- [ ] Tests: target bên trong/ngoài/boundary3m; player rời circle không bị đuổi center; pause sau0.6 giữ0.6s; miss vẫn cooldown6; repeated event không doublehit; death/restart giữa wind-up không delayed damage; pool reuse ready sạch. Boss sống tới180 vẫn Win, chết sớm không Win sớm, một kill/drop lifecycle.
- [ ] Chạy visual45s boss với ba loại enemy/loot/text: pose stomp/telegraph/readability, né được bằng movement hiện tại, HPbar đúng. Tune chỉ trên assets test và ghi thay đổi; checkpoint sau tests + Play Mode proof.

### Task 8: Welcome, Settings flow và audio preferences

**Files:** Modify `Assets/ZombieWar/Scripts/UI/LoadingController.cs`, `Core/MainStateManager.cs`, `SoundManager.cs`, `UI/Buttons/ToggleSwitch.cs` nếu animation đang dùng scaled time; `Assets/ZombieWar/Scenes/LoadScene.unity`, Home/InGame/Settings prefabs; tests `Assets/Tests/PlayMode/WelcomeFlowTests.cs`, `SessionAudioTests.cs`.

**Interfaces mới:** Loading `void ShowWelcomeScreen(Action callback)`; private Continue handler gọi `ShowLoadingScreen` signature cũ. Giữ `SceneController.LoadGamePlay`, RetryLoading và MainStateManager.CallbackLoadingScreen.

- [ ] Viết/chạy failing Welcome tests: LoadScene không tự skip; Continue một load, double-click không duplicate; missing/disabled gameplay scene không gọi success callback, Retry giữ callback và không tạo System thứ hai.
- [ ] Welcome giữ splash/title/Continue, ẩn loading trước click. Loading Enter gọi ShowWelcomeScreen một lần; chỉ hide Welcome sau khi vượt load guards. Guard không qua phải giữ nút/Welcome và báo status có kiểm soát. Wire Continue/status/retry thật; load coroutine vẫn nằm trên persistent SceneController. Không cần sửa routing hoặc thêm scene.
- [ ] Wire Home/InGame Settings/status; preserve serialized ScreenType Home0/Gameplay1 và PopupType Setting0/LevelComplete1/Message4. Pause/Settings dùng central time lock; UI animation unscaled, không để nút Continue tự set timeScale1.
- [ ] Sau profile initialized, SoundManager áp muteMusic=!OnMusic và muteSFX/muteVoice=!OnSFX. GPC phát Bg_MainGame đúng một lần sau setup thành công; không phát lại trên Playing re-entry. Menu/result giữ routing cũ; Pause giữ BGM, pause gameplay voices, UI SFX vẫn phát.
- [ ] Tests: saved mute qua startup/relaunch, pause/continue không restart track, setup fail không phát gameplay BGM, result/menu route đúng. Kiểm bằng mắt toàn flow Welcome->Home->HUD->Settings->Result->Restart; không gọi progress bar là Welcome. Ghi captures và checkpoint.

### Task 9: Result và Top5 LOCAL theo level

**Files:** Modify `Assets/ZombieWar/Scripts/UserProfile.cs`, `Core/GamePlayController.cs`, `UI/Popup/UILevelComplete.cs`, `Assets/ZombieWar/Prefabs/UI/UIPopup/UILevelComplete.prefab`; test `Assets/Tests/EditMode/LocalLeaderboardTests.cs`, `Assets/Tests/PlayMode/RunResultSubmissionTests.cs`.

**Interfaces mới:** Profile `bool SubmitLocalRun(string levelId,string runId,int kills,bool isWin,float survivedSeconds)`, `IReadOnlyList<LocalScoreEntry> GetLocalTop5(string levelId)`. Serializable DTO cùng UserProfile.cs: entry public fields runId/levelId/kills/isWin/survivedSeconds/completedOrder; wrapper version/nextCompletedOrder/lastSubmittedRunId/entries. GPC.RunResult append runId/levelId/survivedSeconds, giữ mọi field cũ.

- [ ] Viết/chạy failing tests với key test riêng được backup/restore:0/1/5/6+records, kills0, scoreDESC/tie completedOrderASC, level isolation, invalid empty IDs/negativekills/nonfinite time, duplicate lastRun/entry, JSON parse/schema hỏng và round-trip/relaunch. Không DeleteAll hoặc sửa real profile keys trong tests.
- [ ] Key `ZombieWar.Top5.v1.{LevelId}` dùng raw LevelId, không m_runScoreKey có prefixlevel_. Accept run mới cấp order tăng dần, sort/trim5/Save; true nghĩa nhận run hợp lệ kể cả không lọt5, không đồng nghĩa newbest. Missing/corrupt board đọc ra empty, không overwrite lúc load hoặc xóa best/preferences khác.
- [ ] GPC tạo Guid runId một lần sau setup thành công, capture levelId/duration; RecordRunResult submit snapshot immutable một lần trong ResolveRun guard. Quit/Home/setup fail không submit; popup Show không submit. Giữ best key/API cũ, không seed/migrate thành năm record giả.
- [ ] Result thêm title `TOP 5 LOCAL — [Level]`, năm row TMP cố định hoặc empty-state; current score/best tách khỏi board. Không name input/online claim, không dùng survivedSeconds/isWin làm tie-break.
- [ ] RunResultSubmissionTests: repeated resolve/show cùng run không duplicate; Restart có ID mới; score vẫn kill count kể cả boss/loot; failed setup khôngrecord. Relauch build để chứng minh persistence, không chỉ JsonUtility unit test. Ghi result captures và checkpoint.

### Task 10: Promote bản test và nghiệm thu toàn bộ

**Files:** Modify có kiểm soát `Assets/ZombieWar/ScriptableObjects/LevelData.asset`, `Assets/ZombieWar/Scenes/GameplayZombie.unity`, production UI references và Windows profile nếu actual build target sai; update `PROJECT_SUMMARY.md`; create `.verification/scope-b/final-acceptance.md` và complete progress ledger.

**Interfaces:** Production LevelData giữ GUID và LevelId `level_01`; copy cấu hình đã test từ ScopeBLevel nhưng không copy ID `scope_b_test`. Production map reference có thể trỏ ScopeBMap đã bake. Không append cả hai asset cùng ID vào LevelManager. Test scene vẫn không ở enabled build list; scene order LoadScene->GameplayZombie giữ nguyên.

- [ ] Chạy hai test assemblies sau tích hợp; review hết Global Constraints và acceptance trong spec, không chỉ nhìn số tests passed. Fix failure trong task sở hữu, không đánh dấu xong với TODO.
- [ ] Chạy đủ180s ở test và production: Pistol->RifleCarrier->ShotgunCarrier->Boss, ammo chỉ đúng owned kinds, regular roll25 có cả run thiếu/dư đạn, crate không làm loot vô nghĩa. Ghi lượng kill/ammo cuối, reload/swap/grenade/IK và timing wave135/180.
- [ ] Profile scene đông normal97 +named3 +corpses +loot +damage text: CPU/GPU frame time, GC, object/pool growth và readability; target60 FPS là mục tiêu, không hứa đạt trước đo trên máy/build cụ thể. Guard debug fire logs trong Editor/development nếu chúng làm nhiễu profiling; không đổi damage hoặc cơ chế để che vấn đề.
- [ ] Chốt tuning qua scene test trước promote; baseline CharacterHP9999 không tự trở thành productionHP100 chỉ vì fixture dùng100. Nếu đề xuất đổi productionHP/clip/import mới ngoài defaults, ghi quyết định và xin chốt riêng thay vì âm thầm thay asset.
- [ ] Promote map/level/references đã đạt, giữ baseline/test assets và GUID. Kiểm Windows profile m_Subtarget2 bằng Editor target settings, build executable player đúng yêu cầu thay vì suy từ raw numeric. Chạy build từ Welcome tới Result, keyboard/gamepad, pause/resume, close/relaunch và Top5 persistence.
- [ ] Ghi final-acceptance theo ba lớp **static / automated / manual build-PlayMode**, kèm source manifest, device/hardware, screenshots/clips và phần còn thiếu. Update summary phản ánh feature thực có, không hứa10/10 hoặc bám năm ảnh chưa được cung cấp.
- [ ] Nếu Git khả dụng: scoped diff + feature branch/checkpoints rồi PR có behavior, validation và visual evidence. Snapshot hiện tại thiếu.git và ignore/docs: giao changed-file manifest cùng tài liệu; không tự git init, force-add hoặc đổi ignore.

## Self-review và bàn giao

Plan đã được đối chiếu spec theo mapping: loot §6->Tasks2/3; enemies/boss §7->Tasks6/7; timeline §8->Task6; map/feedback §9->Tasks4/5; UI/Top5/audio §10->Tasks8/9; lifecycle/acceptance §5/13->Tasks1/10 và tests ở từng owner. Mọi Review Focus đều có negative tests trong task tương ứng.

Tên API shared thống nhất: `UpdateRunSchedule`, `CurrentWaveNumber`, `WaveChanged`, `BossSpawned`, `BindBoss`, `ClearBoss`, `TryCollectAmmo`, `AddReserveAmmo`, `SubmitLocalRun`; phân biệt int runVersion của runtime với string runId của record. Không có generic service/interface nào bắt buộc ngoài các component đơn giản được design duyệt.

Lựa chọn thực thi chưa được người dùng cung cấp. Đề xuất triển khai inline theo từng task với review tại checkpoint vì các bước dùng chung controllers/scene; nếu chọn subagent-driven thì mỗi implementer/reviewer đọc spec+task+dependency interfaces, không cho nhiều agent ghi cùng file/scene đồng thời. Chỉ bắt đầu code sau handoff thực thi được xác nhận.

## Rủi ro / giới hạn

- Đây là **plan**, chưa có compile/test/PlayMode/build pass của Scope B. Checkbox unchecked không phải phần đã làm.
- Restore runtime asmdef có migration risk cho UnityEvents; Task1 bắt buộc chứng minh callback thật, không coi source compile đủ.
- Reserve cap, random supply, carrier/boss timing và map camera cần tuning; không tự thêm EXP/dash/support hoặc đổi luật Win khi khó balance.
- Profiling/build cần đúng Editor/target và không mở CLI vào project đang khóa; Editor test pass không chứng minh native build/feel.
- Snapshot không có Git metadata và `/docs` bị ignore; không tạo commit/PR hoặc đổi tracking policy trong bước lập plan.
