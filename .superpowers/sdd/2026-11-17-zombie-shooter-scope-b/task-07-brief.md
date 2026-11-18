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

## Deferred review pointer
- Task1 Minor M1 in task-01-review.md: full PlayMode baseline records two inactive Animator.Update warnings from unchanged ZombieController.ResetAnimation during pooling/cleanup. Its existing active/enabled guard means cause is not yet proved. When touching boss/death/reset lifecycle, inspect this concrete path, fix only a confirmed cause within scope, and use the covering lifecycle test; otherwise keep it explicit for Task10/final review. Never suppress the log or claim warning-free baseline.

