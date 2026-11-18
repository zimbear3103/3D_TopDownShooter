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

