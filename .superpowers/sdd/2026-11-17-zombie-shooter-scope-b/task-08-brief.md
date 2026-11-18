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

### Task 8: Welcome, Settings flow và audio preferences

**Files:** Modify `Assets/ZombieWar/Scripts/UI/LoadingController.cs`, `Core/MainStateManager.cs`, `SoundManager.cs`, `UI/Buttons/ToggleSwitch.cs` nếu animation đang dùng scaled time; `Assets/ZombieWar/Scenes/LoadScene.unity`, Home/InGame/Settings prefabs; tests `Assets/Tests/PlayMode/WelcomeFlowTests.cs`, `SessionAudioTests.cs`.

**Interfaces mới:** Loading `void ShowWelcomeScreen(Action callback)`; private Continue handler gọi `ShowLoadingScreen` signature cũ. Giữ `SceneController.LoadGamePlay`, RetryLoading và MainStateManager.CallbackLoadingScreen.

- [ ] Viết/chạy failing Welcome tests: LoadScene không tự skip; Continue một load, double-click không duplicate; missing/disabled gameplay scene không gọi success callback, Retry giữ callback và không tạo System thứ hai.
- [ ] Welcome giữ splash/title/Continue, ẩn loading trước click. Loading Enter gọi ShowWelcomeScreen một lần; chỉ hide Welcome sau khi vượt load guards. Guard không qua phải giữ nút/Welcome và báo status có kiểm soát. Wire Continue/status/retry thật; load coroutine vẫn nằm trên persistent SceneController. Không cần sửa routing hoặc thêm scene.
- [ ] Wire Home/InGame Settings/status; preserve serialized ScreenType Home0/Gameplay1 và PopupType Setting0/LevelComplete1/Message4. Pause/Settings dùng central time lock; UI animation unscaled, không để nút Continue tự set timeScale1.
- [ ] Sau profile initialized, SoundManager áp muteMusic=!OnMusic và muteSFX/muteVoice=!OnSFX. GPC phát Bg_MainGame đúng một lần sau setup thành công; không phát lại trên Playing re-entry. Menu/result giữ routing cũ; Pause giữ BGM, pause gameplay voices, UI SFX vẫn phát.
- [ ] Tests: saved mute qua startup/relaunch, pause/continue không restart track, setup fail không phát gameplay BGM, result/menu route đúng. Kiểm bằng mắt toàn flow Welcome->Home->HUD->Settings->Result->Restart; không gọi progress bar là Welcome. Ghi captures và checkpoint.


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

