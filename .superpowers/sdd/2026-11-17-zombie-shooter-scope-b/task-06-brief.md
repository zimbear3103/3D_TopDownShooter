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

