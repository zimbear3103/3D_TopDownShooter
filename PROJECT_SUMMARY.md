# Tóm tắt project 3D_TopDownShooter

## Trạng thái bản chơi và prototype

Bản chơi chính dùng căn cứ quân sự và gameplay sinh tồn bắn zombie. Bảng dưới ghi trạng thái sau khi tích hợp Scope B vào `GameplayZombie`. Các mục 1–12 lưu bản rà soát ban đầu ngày 16/11/2026.

| Hạng mục đề bài | Hành vi trong game |
|---|---|
| Tài nguyên, bản đồ | Camera 40°. Home giữ căn cứ gốc. Khi Start, chỉ map tích hợp có terrain và NavMesh active. Cả 14 điểm spawn có đường đến player. |
| Điều khiển, combat | Di chuyển tám hướng, aim để tự bắn, đổi súng, reload và ném lựu đạn. HUD hiện damage được chấp nhận, kể cả pellet và vụ nổ nhiều mục tiêu. |
| AI, waves, boss | 10 wave trong 180 giây. BossBrute vào giây 135 với 1.200 HP. Sau cảnh báo 1,2 giây, cú giậm gây 25 damage trong bán kính 3 m. Một phần viền báo có thể khuất ở góc phải. |
| Loot, tiến trình | Mỗi kill roll đạn một lần ở mức 25% cho súng đã sở hữu và còn chỗ trong reserve. Rifle và Shotgun rơi riêng từ carrier ở wave 3 và 6. Hai lượt combat đều nhặt, bắn cả ba súng và dùng crate. |
| UI, điểm, âm thanh | Welcome chờ Continue. Settings giữ vị trí BGM, pause gameplay voice và vẫn phát UI click. Kết quả được lưu vào Top 5 theo level. Windows Player đã đọc lại bảng sau khi đóng, mở process mới. |

Hai lượt combat dùng gamepad mô phỏng, di chuyển và bắn qua Input System. Production kết thúc với 84 kill, 9.919/9.999 HP, bốn lần tiếp tế và 650 damage lên boss. Prototype 100 HP kết thúc với 81 kill, hai lần tiếp tế và 575 damage lên boss. Trong lượt prototype, cả ba loại đạn từng hết rồi được bổ sung.

Trong bài test riêng cho 45 giây cuối, hai carrier được hạ bằng damage API để tạo loot trên sân. Player di chuyển bằng gamepad mô phỏng, né ra cách tâm vòng 8,97 m và giữ 100 HP qua cú giậm. Trận kết thúc khi timer về 0.

Các bài test dùng để kiểm tra gameplay và UI nằm trong [Assets/Tests](Assets/Tests).

### Các module mới trong prototype

- `Core/GamePlayController.cs` giữ timer của trận. Khi Playing, controller chuyển số giây đã chơi cho `Enemies/ZombieSpawner.cs` để mở wave và cho `Loot/LootDropController.cs` để tính thời hạn của đạn. Pause dừng cùng một đồng hồ.
- `Loot/LootDropController.cs` xử lý một lần tại thời điểm zombie chết. Nó chốt loại đạn hợp lệ trước khi tạo súng thưởng của carrier. `Loot/AmmoPickup.cs` kiểm tra lại quyền sở hữu và chỗ trống khi player chạm packet.
- `Enemies/BossAoEController.cs` giữ tâm và thời gian cú giậm. `ZombieController` điều khiển NavMeshAgent và animation. `UI/Screen/UIInGame.cs` nhận HP từ boss đang sống, nên khi đổi run HUD có thể bỏ listener cũ.
- `UI/DamageNumberPresenter.cs` quản lý pool 64 số sát thương. Prefab HUD dùng component này để chiếu vị trí hit trong world lên Canvas. Map, camera và lịch wave đang được thử trong `Assets/ZombieWar/Scenes/Tests/ScopeBTest.unity`.

## 1. Tổng quan và phạm vi đọc

Đây là demo **top-down zombie survival shooter**: chọn level, di chuyển và aim để tự bắn, đổi súng, reload, ném grenade và sống sót đến hết timer. Kill count là score; không có combo hoặc luật thắng bằng việc diệt sạch wave trong gameplay hiện tại.

- Đã đọc đầy đủ **70 file C# / 8.530 dòng** trong `Assets`: 68 script dưới `ZombieWar` và 2 script tutorial của Unity.
- Đối chiếu package/configuration, scene routing, GUID/reference của các prefab chính, ScriptableObject, input bindings, Animator, animation event, shader và ShaderGraph.
- Thống kê **675 file trong Assets, không tính `.meta`**: 91 prefab, 4 scene, 66 FBX, 112 material, 166 PNG, 23 TGA, 45 WAV, 1 MP3, 9 animation clip, 2 Animator Controller và các asset hỗ trợ.
- Model, texture, audio và baked NavMesh dạng binary được kiểm kê và đối chiếu reference; chưa đánh giá hình ảnh, âm thanh hoặc giải mã từng nội dung binary. Scene/prefab lớn được kiểm tra cấu trúc và component liên quan, không diễn giải từng keyframe/mesh/particle curve.
- `Library`, `Temp`, `obj`, `Logs`, `.vs` là dữ liệu sinh ra/local; không coi đó là source gameplay. Package cache chỉ được tra cứu khi cần xác minh assembly reference.

## 2. Môi trường kỹ thuật

| Thành phần | Cấu hình hiện tại |
|---|---|
| Unity | `6000.6.0f1`, theo `ProjectSettings/ProjectVersion.txt` |
| Product | `3D_TopDownShooter`, version `0.1.0`, company `DefaultCompany` |
| Rendering | URP `17.6.0`; quality presets `Mobile` và `PC` |
| Input | Input System `1.20.0`; `activeInputHandler: 1` |
| Navigation | AI Navigation `2.0.14`, baked NavMesh trong map |
| Camera / rig | Cinemachine `6.6.0`, Animation Rigging `6.6.0` |
| UI | uGUI `2.6.0`, TextMesh Pro, CanvasScaler và safe-area helpers |
| Frame rate | `UIManager.Start` đặt target **60 FPS** |
| Testing | Unity Test Framework `1.8.0`; chưa có automated test suite riêng |
| Persistence | Local `PlayerPrefs`; không thấy backend/network gameplay trong C# đã đọc |

Các version trên lấy từ [manifest.json](Packages/manifest.json). Project còn cài Unity AI Assistant/Inference, Timeline và Visual Scripting; việc có package không đồng nghĩa có feature gameplay sử dụng package đó.

Quality hiện chọn index `1` là PC. PC render scale `1`, có depth/opaque texture và soft shadows; Mobile render scale `0,8`, tắt depth/opaque texture và soft shadows. GUID trong QualitySettings resolve tới **`Assets/Settings/PC_RPAsset.asset` và `Mobile_RPAsset.asset`**. Bộ cùng tên dưới `Assets/ZombieWar/Settings/` có GUID khác; chỉnh nhầm bản sẽ không đổi quality asset đang được tham chiếu.

## 3. Cấu trúc repository

```text
Assets/
  ZombieWar/
    Scripts/              Core, Player, Combat, Enemies, UI, Audio, Effects, Utilities
    Scenes/               LoadScene, GameplayZombie, MainMenu
    ScriptableObjects/    LevelData, Character, NormalZombie, Pistol, Rifle, Shotgun
    Prefabs/              System, Ingame, UI, Map, Effect
    Inputs/               InputManager.inputactions
    Animation/            Character và Zombie
    Particles/            Dissolve effects
    ShaderGraph/          DissolveFx
    Shaders/              11 WFX shaders
    Model/, Materials/, Texture/, Sprites/, Sound/, Font/, Settings/
  Resources/Sounds/       BGM và UI SFX assets
  Settings/              Render assets và Windows build profile
  Scenes/                SampleScene của template
  TutorialInfo/          Readme và custom Inspector của template
  TextMesh Pro/          TMP resources và shaders
Packages/                manifest.json, packages-lock.json
ProjectSettings/         Shared Editor/player/render/physics configuration
AGENTS.md                Contributor guide
```

## 4. Scene và game flow

Build list hiện bật **LoadScene → GameplayZombie**. `MainMenu.unity` và `Assets/Scenes/SampleScene.unity` tồn tại nhưng không nằm trong enabled build list. **Home là một UI screen bên trong GameplayZombie**, không phải scene MainMenu đang được load riêng.

```mermaid
flowchart TD
    Load["LoadScene: loading UI"] --> Home["GameplayZombie: Home / chọn level"]
    Home -->|Start| Prepare["Validate level, tạo map và player, chuẩn bị spawner"]
    Prepare -->|Thành công| Playing["Playing: timer, input, combat, spawn"]
    Prepare -->|Thất bại| Home
    Playing -->|Settings hoặc Pause API| Suspended["Tắt gameplay; khóa timeScale"]
    Suspended -->|Continue / Resume| Playing
    Playing -->|Timer hết và player còn sống| Win["Win"]
    Playing -->|Player chết hoặc runtime reference mất| Lose["Lose"]
    Win --> Result["LevelComplete popup: score / best"]
    Lose --> Result
    Result -->|Restart| Prepare
    Result -->|Home| Home
```

### Hai tầng state

- `MainStateManager` điều phối **Loading / MainMenu / Gameplay** và gọi `GamePlayController.OnUpdate()` một lần mỗi frame khi ở Gameplay.
- `GamePlayController` quản lý **Playing / Pause / SettingIngame / Win / Lose / QuitLevel** cùng lifecycle của từng run.
- Việc tách hai tầng giúp quay về Home mà vẫn ở cùng scene; pause không phải load lại scene hoặc tạo lại map.
- Settings/Pause lưu state và `Time.timeScale` trước đó, tắt input/spawner rồi đặt time scale về `0`; Resume khôi phục khi run còn hợp lệ.

### Start, restart và cleanup

`TryStartLevel()` dọn run cũ → validate selected level → tạo map → tạo player tại spawn point → gán camera target → reset loadout/HP → chuẩn bị zombie spawner → show HUD → mở gameplay ở tick tiếp theo.

`LevelManager` tạo **map và player mới cho mỗi run**. `LevelMap` yêu cầu root/surface scale `(1,1,1)`, spawn points hợp lệ và baked NavMesh đã lưu; không bake NavMesh runtime. `CameraManager` gán Tracking/LookAt target và reset camera history để tránh damping từ player cũ.

End/Restart hủy delayed result callback bằng run version, dừng gameplay audio, kết thúc zombies, hủy bomb, clear weapon/player/map và trả time scale về giá trị đã lưu. Zombie và bullet có pooling riêng; player/map không được pool trong implementation hiện tại.

Nguồn chính: [MainStateManager.cs](Assets/ZombieWar/Scripts/Core/MainStateManager.cs), [GamePlayController.cs](Assets/ZombieWar/Scripts/Core/GamePlayController.cs), [LevelManager.cs](Assets/ZombieWar/Scripts/Core/LevelManager.cs).

## 5. Luật chơi và tuning đang lưu trong asset

### Level và character

| Asset | Giá trị |
|---|---|
| `LevelData.asset` | `level_01`, tên `Level 1`, survival **180 giây** |
| Spawn | Alive cap **100**, safety radius **5 m**, interval **0,5 giây** ở cả hai wave |
| Wave 1 | 4 group × 15 NormalZombie = 60 lượt spawn |
| Wave 2 | 3 group × 30 NormalZombie = 90 lượt spawn; wave cuối tiếp tục lặp |
| `Character.asset` | HP **9999**, move speed **5** |
| `NormalZombie.asset` | HP **100**, speed **2**, damage **10**, attack interval **1 giây**, range **1,5 m** |

Quota wave tính theo **số đã spawn**, không chờ giết sạch. Alive cap chỉ đếm zombie còn sống; xác đang death/dissolve không chiếm cap. Vì wave cuối lặp, 60 + 90 không phải tổng enemy hữu hạn của level.

Timer chỉ giảm bằng gameplay `deltaTime`. Hết 180 giây và player còn sống thì Win; player chết thì Lose, đợi presentation khoảng `0,5 giây` realtime trước result. Kết quả chỉ resolve một lần. Score = kill count, best score lưu theo level; `stars` trong kết quả hiện luôn bằng `0`.

### Weapons

| Weapon | Fire interval | Đạn loaded + reserve | Reload | Damage / pellet | Range | Pellets | Tổng spread |
|---|---:|---:|---:|---:|---:|---:|---:|
| Pistol | 0,4 s | 12 + 24 | 1,2 s | 45 | 25 | 1 | 0° |
| Rifle | 0,12 s | 30 + 60 | 1,8 s | 35 | 35 | 1 | 12° |
| Shotgun | 0,85 s | 6 + 12 | 2 s | 30 | 12 | 6 | 16° |

Nguồn: [LevelData.asset](Assets/ZombieWar/ScriptableObjects/LevelData.asset), [Character.asset](Assets/ZombieWar/ScriptableObjects/Character.asset), [NormalZombie.asset](Assets/ZombieWar/ScriptableObjects/NormalZombie.asset) và ba weapon assets cùng thư mục. Đây là giá trị serialized hiện tại, không phải đề xuất balance hoặc fallback trong script.

## 6. Player, combat và pickups

- **Move:** WASD / gamepad left stick. Vector được sanitize và clamp magnitude; movement chạy trên mặt phẳng XZ bằng `transform.Translate` trong `Update`. Analog magnitude ảnh hưởng tốc độ. Code không dùng collision sweep riêng cho movement.
- **Aim:** arrow keys / right stick. Facing theo Aim và giữ hướng cũ khi nằm trong deadzone `0,25`; di chuyển không tự đổi facing. Aim vượt deadzone thì **tự bắn theo fire interval**, không có Fire action riêng trong action asset này.
- **Action gate:** chỉ hoạt động khi gameplay mở, player còn sống, component active và app có focus. Focus/pause clear input để tránh giữ input cũ.
- **Inventory:** loadout bắt đầu là **Pistol + 1 grenade**, một weapon instance cho mỗi `WeaponKind`. Nhặt lại cùng kind chỉ equip lại, không refill; switch giữ ammo của từng weapon. Ba subclass Pistol/Rifle/Shotgun rỗng, logic dùng chung ở `WeaponController`.
- **Ammo:** starting ammo bằng magazine capacity × số magazine. Reload chỉ chuyển lượng đạn thiếu từ reserve; switch/disable hủy reload. Bắn lúc empty sẽ thử auto-reload. Shotgun tốn một round mỗi shot, mỗi pellet mang damage riêng.
- **Spread:** pistol bắn thẳng; rifle random yaw trong ±6°; shotgun trải đều 6 pellets trên tổng góc 16° theo asset hiện tại.
- **Bullet:** projectile bay theo frame, raycast quét từng đoạn và kiểm tra obstruction từ player tới muzzle. Hit đầu tiên kết thúc viên đạn; bỏ owner, projectile khác và trigger. Damage tìm `IDamageable` trên collider hoặc parent.
- **Bullet pool:** mỗi weapon có `ObjectPool<BulletBehaviour>` riêng, default prewarm 16 và giữ tối đa 128 bullet inactive. Đây không phải hard cap số bullet đồng thời.
- **Pickups:** collector kiểm tra trigger tag `Weapon`/`Bomb`; collect thành công ẩn object, run reset cho hiện lại. Ammo crate dùng collision với Player và refill cả ammo lẫn bombs; crate không tự consume hoặc cooldown.
- **Grenade:** bắt đầu 1, tối đa 3. Flight script theo parabolic arc: range 8, flight `0,8 s`, arc height `2,5`; prefab fuse **1 s tính từ lúc ném**, explosion radius 5, force 700. Damage 80 là initializer trong code, chưa có serialized override trong prefab.
- **Explosion:** không falloff hoặc cover/LOS test, không lọc owner/team; mỗi damage target chỉ tính một lần. Bomb tìm `IDamageable` trên chính collider object, khác cách bullet tìm cả parent.

Nguồn: [PlayerController.cs](Assets/ZombieWar/Scripts/Player/PlayerController.cs), [WeaponController.cs](Assets/ZombieWar/Scripts/Combat/WeaponController.cs), [ProjectileBehaviour.cs](Assets/ZombieWar/Scripts/Combat/ProjectileBehaviour.cs), [BombController.cs](Assets/ZombieWar/Scripts/Combat/BombController.cs).

## 7. Zombie AI và spawn lifecycle

- Zombie dùng `NavMeshAgent` chase player; stats từ asset ghi đè các giá trị agent liên quan lúc spawn. Repath mặc định mỗi `0,25 s`.
- Trong attack range và không bị cover thì dừng agent, trigger attack. **Damage xảy ra tại animation event `OnAttackHit`**, kiểm tra lại target/state/range/cover; cooldown không tự gây damage.
- Knockback có implementation qua `NavMeshAgent.Move`, nhưng ba weapon assets hiện đặt knockback force `0`.
- Locomotion lấy velocity thực của agent, blend Animator và điều chỉnh playback theo stride/scale; Animator root motion không điều khiển navigation.
- Spawner tạo tối đa một zombie mỗi interval, không catch up thành burst. Chọn spawn point với random start index, scan tối đa 8 điểm, sample NavMesh radius 2 và tránh safety radius của player.
- `BeginRun` validate pool, player, zombie components, agent type và NavMesh connectivity. Wave cuối lặp cho đến khi session kết thúc.
- `Died` ghi kill ngay; `DeathCompleted` trả xác về pool sau death animation và dissolve. Version guard ngăn callback cũ tác động zombie đã reuse/restart. EndRun có thể clear cả xác đang presentation.

Nguồn: [ZombieController.cs](Assets/ZombieWar/Scripts/Enemies/ZombieController.cs), [ZombieSpawner.cs](Assets/ZombieWar/Scripts/Enemies/ZombieSpawner.cs).

## 8. UI, profile và audio

### UI

- `UIManager` là registry Inspector cho **2 screen: Home, Gameplay** và **3 popup: Setting, LevelComplete, Message**. Show một screen/popup sẽ hide các object cùng nhóm; không có navigation stack trong base class.
- `UIHome` chọn level previous/next, khóa Start khi prepare và gọi `TryStartGameplay`; status/error API đã có trong code.
- `UIInGame` hiển thị timer, weapon, ammo, bombs và HP; có action bomb/reload/swap. HUD cache giá trị để tránh set TMP text không cần thiết mỗi frame.
- Settings lưu music/SFX/vibration và có Restart/Home/Continue khi trong gameplay. Result popup hiển thị Win/Game Over, score/best/new best và Home/Restart.
- `SceneController` load async, giữ root `System` qua scene và loại System trùng. `LoadingController` chạy loading coroutine trên controller persistent để callback không mất khi loading scene unload.
- `MainMenuUI`, `PauseUI`, `ResultUI` là lớp rỗng; flow thực tế nằm ở các script UI mới và gameplay controller.

### Profile

`UserProfile` dùng `PlayerPrefs` cho coin/level/stars/preferences và best score. Key score thực tế là `score_level_{LevelId}`; với ID hiện tại `level_01` thì key thành `score_level_level_01`. API còn tên `songName`, song stars và favorites từ cấu trúc cũ; gameplay hiện tại không phải rhythm game.

`System.prefab` bật demo seed: lần đầu tạo **750 coin, 2 stars** và demo song/favorite, có marker ngăn seed lại. Vibration hiện mới là preference; không thấy actuator rung thiết bị trong source đã đọc. Persistence qua đóng/mở app chưa được test trong đợt này.

### Audio

`SoundManager` có source cho UI SFX, music, voice và một **pool 16 gameplay 3D voices** trong System prefab. Gameplay sound chọn clip/pitch, follow target và dùng handle để tránh callback cũ stop voice đã reuse. Pool đầy có thể thay voice theo priority/tuổi; voice đang pause không bị thay theo đường chọn này. Pause/timeScale 0 giữ gameplay audio ở trạng thái pause; cleanup dừng toàn bộ gameplay sounds.

`WeaponAudioController`, `ZombieAudioController`, `BombAudioController` nối presentation audio với weapon events, zombie lifecycle và explosion; tham số clip/volume/pitch/attenuation nằm trong serialized `GameplaySound`.

## 9. Animation, VFX và asset wiring

- `GameplayZombie` chọn **`Player.prefab`** qua GUID `abebee815e01650478f45690cbe51c46`. Prefab này đã có weapon socket và hand IK; `NewPlayer.prefab` có GUID khác và là asset thay thế chưa đủ cấu hình.
- Scene LevelManager hiện có một entry `LevelData`; map/spawn/baked NavMesh nằm trong prefab map, được instantiate khi Start.
- MapLevel1 đã gán **14 zombie spawn points** và baked NavMeshSurface. Các giá trị wave/cap/spawn fallback ở scene spawner không phải cấu hình level đang áp dụng; runtime ưu tiên LevelData và LevelMap sau khi configure.
- Player locomotion dùng Animator `Velocity`; `PlayerHandIKController` blend TwoBoneIK/grip pose theo weapon. Animation reload hiện giữ holding pose của IK.
- Zombie Animator được điều khiển locomotion/attack/death; clip `attack.anim` đã có event `OnAttackHit`.
- `HitFlashEffect` swap rồi restore shared materials. `DissolveEffect` clone/cache material theo slot, giữ texture, animate cutoff, restore original/reset particle khi disable và destroy material clone khi object destroy.
- `MuzzleEffect` phát particle/light và stop theo duration mặc định `0,05 s`; `BulletTrailEffect` clear trail và quản lý disable delay. Đây là implementation source, chưa đánh giá độ mượt bằng mắt.
- Có 11 WFX shaders và `DissolveFx.shadergraph` dưới ZombieWar; TMP có shader assets riêng. Dissolve graph target URP Lit với alpha clip. WFX shaders dùng Built-in-style CG/surface shader và đang có material tham chiếu; cần kiểm tra visual compatibility trong URP/build target.
- `SafeArea`, `UIScaler`, `ResponsiveAspectRatio` hỗ trợ notch/aspect/UI layout. Chưa kiểm chứng layout trên phone/tablet thật.

## 10. Cách chạy và mức độ kiểm chứng

1. Mở bằng Unity `6000.6.0f1`, chờ import/compile và kiểm tra Console.
2. Chạy `LoadScene.unity` để kiểm tra startup, hoặc `GameplayZombie.unity` để kiểm tra Home → Start trực tiếp.
3. Đối chiếu gameplay controls trong `Assets/ZombieWar/Inputs/InputManager.inputactions`; action asset ở root `Assets/InputSystem_Actions.inputactions` là asset riêng.
4. Build qua **File > Build Profiles** sau khi kiểm tra profile/target và giữ scene order LoadScene → GameplayZombie. Profile `Assets/Settings/Build Profiles/Windows.asset` đang lưu `m_BuildTarget: 19`, `m_Subtarget: 2`; chưa xác minh mapping subtarget trong lần đọc này.

Hiện chưa thấy custom build script, `.github/workflows`, test assembly `.asmdef` hoặc NUnit/UnityTest cases riêng của project. `OptimizationTestDriver` là manual particle playback helper, không phải automated test. Lần rà soát này không chạy compile lại, build, Test Runner hoặc Play Mode; đọc Console hiện có không thay thế những kiểm tra đó.

Checkout không có `.git`, nên không xác nhận được branch/history/diff baseline. Đợt này chỉ tạo tài liệu Markdown, không chỉnh gameplay/configuration.

## 11. Bản đồ toàn bộ C# source

Đường dẫn trong bảng tính từ **`Assets/ZombieWar/Scripts/`**, trừ hai file tutorial ghi đủ path. Danh sách bao phủ đủ **70/70 file C#**.

| Script | Trách nhiệm |
|---|---|
| `Core/MainStateManager.cs` | State cấp ứng dụng, startup/Home/Gameplay và tick session. |
| `Core/GamePlayController.cs` | Run lifecycle, timer, win/lose, score, pause/settings và cleanup. |
| `Core/LevelManager.cs` | Chọn/validate level, tạo và hủy map/player. |
| `Core/LevelScriptableObject.cs` | Level ID/name/map/duration/waves/cap và validate dữ liệu. |
| `Core/LevelMap.cs` | Spawn points, baked NavMesh surface và validate map. |
| `Core/CameraManager.cs` | Gán/xóa Cinemachine target và reset camera history. |
| `Core/GameSessionManager.cs` | Scaffold Start/Update rỗng, chưa có session logic. |
| `Player/PlayerController.cs` | Input, move/aim/autofire, weapons, bombs và action gate. |
| `Player/PlayerStats.cs` | Health/speed, damage, hit flash và death event. |
| `Player/CharacterScriptableObject.cs` | Asset tuning HP và move speed. |
| `Player/PlayerCollector.cs` | Dispatch trigger pickup theo tag Weapon/Bomb. |
| `Player/PlayerAnimationController.cs` | Đồng bộ locomotion Animator với movement và reset run. |
| `Player/PlayerHandIKController.cs` | Blend Animation Rigging/hai tay tới weapon grips. |
| `Combat/WeaponController.cs` | Shared fire/reload/ammo/spread, bullet pool và weapon events. |
| `Combat/WeaponScriptableObject.cs` | Weapon kind/tuning/prefab/attachment/audio settings. |
| `Combat/PistolController.cs` | Subclass WeaponController rỗng. |
| `Combat/RifleController.cs` | Subclass WeaponController rỗng. |
| `Combat/ShotgunController.cs` | Subclass WeaponController rỗng. |
| `Combat/ProjectileBehaviour.cs` | Projectile simulation, raycast/range/lifetime và recycle. |
| `Combat/BulletBehaviour.cs` | Chuyển projectile hit thành DamageInfo. |
| `Combat/DamageInfo.cs` | Payload damage, hit point/direction, source và knockback. |
| `Combat/IDamageable.cs` | Contract IsAlive/TakeDamage cho damage target. |
| `Combat/WeaponPickup.cs` | Collect/equip weapon, hide và restore theo RunReset. |
| `Combat/BombPickup.cs` | Collect bomb, hide và restore theo RunReset. |
| `Combat/CrateAmmo.cs` | Collision refill ammo và bombs. |
| `Combat/BombController.cs` | Bomb flight, collision, fuse, explosion và run cancellation. |
| `Combat/GameplaySound.cs` | Serializable clip set, random pitch và attenuation settings. |
| `Enemies/ZombieController.cs` | NavMesh chase, melee event, knockback, animation và death lifecycle. |
| `Enemies/ZombieStats.cs` | Runtime zombie stats, damage/death events. |
| `Enemies/ZombieScriptableObject.cs` | Zombie tuning asset. |
| `Enemies/ZombieSpawner.cs` | Validate spawn, wave/group quotas, cap/safety và pooled zombies. |
| `UIManager.cs` | Screen/popup registry và message API. |
| `SoundManager.cs` | UI/music/voice playback và gameplay audio pool. |
| `UserProfile.cs` | PlayerPrefs profile/preferences, records và demo seed. |
| `UI/SceneController.cs` | Async scene routing và persistent System duplicate guard. |
| `UI/LoadingController.cs` | Loading progress/error/retry và startup callback. |
| `UI/Base/UIScreen.cs` | Screen enum, panel show/hide. |
| `UI/Base/UIPopup.cs` | Popup enum, panel show/hide và visibility. |
| `UI/Screen/UIHome.cs` | Level selection, Start preparation và Home UI. |
| `UI/Screen/UIInGame.cs` | Cached HUD và bomb/reload/swap/settings actions. |
| `UI/Popup/UISettingPopup.cs` | Preferences và Restart/Home/Continue/Close routing. |
| `UI/Popup/UILevelComplete.cs` | Result presentation và Home/Restart actions. |
| `UI/Popup/UIMessage.cs` | Generic message dialog với callbacks. |
| `UI/Buttons/ToggleSwitch.cs` | Slider-backed animated toggle và events/group integration. |
| `UI/Buttons/ToggleSwitchButton.cs` | Toggle background/handle sprites và label. |
| `UI/Buttons/ToggleSwitchGroupManager.cs` | Exclusive toggle-group helper. |
| `UI/Buttons/EffectToggleMenu.cs` | Legacy Unity Toggle visuals và SFX helper. |
| `UI/MainMenuUI.cs` | MonoBehaviour rỗng. |
| `UI/PauseUI.cs` | MonoBehaviour rỗng. |
| `UI/ResultUI.cs` | MonoBehaviour rỗng. |
| `Audio/WeaponAudioController.cs` | Weapon fire/reload/equip audio. |
| `Audio/ZombieAudioController.cs` | Zombie lifecycle/animation audio. |
| `Audio/BombAudioController.cs` | Bomb/explosion audio. |
| `Effects/HitFlashEffect.cs` | Hit flash feedback và restore presentation state. |
| `Effects/DissolveEffect.cs` | Dissolve state/material và particle lifecycle. |
| `Effects/MuzzleEffect.cs` | Muzzle flash playback và reuse lifecycle. |
| `Effects/BulletTrailEffect.cs` | Bullet trail setup/reset/presentation. |
| `Effects/CFX_AutoDestructShuriken.cs` | Particle completion cleanup helper. |
| `Utilities/Singleton.cs` | Scene và persistent singleton base classes. |
| `Utilities/ObjectPooling.cs` | Prefab-indexed prewarm/acquire/spawn/despawn. |
| `Utilities/Utils.cs` | ReadOnly Inspector attribute và Editor drawer. |
| `Utilities/GameLog.cs` | Conditional development logging. |
| `Utilities/Tweener.cs` | Coroutine tween/easing/delay helpers. |
| `Utilities/SafeArea.cs` | Safe-area anchors và Editor device simulation. |
| `Utilities/UIScaler.cs` | CanvasScaler match theo screen aspect. |
| `Utilities/ResponsiveAspectRatio.cs` | Aspect/layout adaptation khi Start. |
| `Utilities/SkyboxRotator.cs` | Legacy skybox/fog/light controls theo phím 1–4. |
| `OptimizationTestDriver.cs` | Manual particle playback và FPS/vSync override. |
| `Assets/TutorialInfo/Readme.cs` | Template Readme ScriptableObject. |
| `Assets/TutorialInfo/Editor/ReadmeEditor.cs` | Template Readme Inspector/layout và remove-tutorial action. |

`Tweener`, `GameLog` chưa thấy caller ngoài file của chính chúng. Chưa thấy serialized scene/prefab references cho `MainMenuUI`, `PauseUI`, `ResultUI`, `EffectToggleMenu`, `ToggleSwitchGroupManager` hoặc `SkyboxRotator`; không coi chúng là feature active chỉ vì file tồn tại.

## 12. Rủi ro, side-effect và phần chưa xác nhận

Các mục dưới đây là phát hiện từ source/serialized data, chưa phải kết luận từ gameplay chạy thực tế.

| Điểm cần lưu ý | Evidence và tác động |
|---|---|
| Assembly reference cần xác minh | `Scripts/Effects/ZombieWar.PlayerCore.asmref` trỏ tên `ZombieWar.PlayerCore`; không thấy `.asmdef` tương ứng trong Assets/Packages hoặc tên assembly đó trong package cache đã tra. Cần kiểm tra import/compile sạch trước khi coi source portable. |
| Input scheme chưa có live proof | Player prefab mặc định `GamePad`, auto-switch bật; Keyboard scheme yêu cầu cả Keyboard và Mouse, trong khi WASD/arrow bindings để groups trống. Cần kiểm tra paired devices/resolved controls; label cũ `Mouse/delta` không chứng minh có mouse aim. |
| Pickup tags chưa đồng bộ | `TagManager.asset` có custom tags rỗng; collector gọi `Weapon`/`Bomb`, Rifle/Shotgun pickup ghi Weapon, PistolPickup và Grenade base prefab ghi Untagged. Cần đối chiếu tag definitions và instance overrides trước khi chốt pickup behavior. |
| UI entry/error controls chưa gán | Home và InGame prefab đều có `m_settingButton = 0`; Home `m_statusText = 0`; LoadScene retry/status references bằng 0. Code đã có API nhưng chưa có serialized wiring đầy đủ ở các field này. |
| Alternative player chưa hoàn thiện | `NewPlayer.prefab` thiếu weaponSocket và Rig layer reference; không phải prefab LevelManager hiện chọn. Không thay vào scene trực tiếp rồi coi như tương đương Player.prefab. |
| Saved audio chưa được áp đầy đủ khi startup | `SoundManager.Start` chờ profile rồi unmute SFX/voice/music. Stored preference tồn tại nhưng đường startup này cần test riêng. |
| Pause có thể ảnh hưởng UI animation | `ToggleSwitch` và nhiều tween helper dùng `Time.deltaTime`; Settings gameplay khóa timeScale về 0, nên cần kiểm tra toggle animation khi mở ingame. |
| Damage/collision có giới hạn cụ thể | Player movement dùng transform; bomb không lọc owner/cover và không tìm damageable ở parent như bullet. Cần test va chạm, self-damage và collider hierarchy. |
| Balance hiện tại là snapshot demo | HP player 9999, zombie cap 100 và corpse presentation cùng tồn tại; chưa đo difficulty, frame time, GC hoặc draw calls. Alive cap không phải cap tổng GameObject/presentation. |
| Logging trong đường fire | WeaponController và WeaponAudioController còn Debug.Log khi bắn; cần tính overhead Console/logging khi profiling liên thanh. Chưa đo mức ảnh hưởng thực tế. |
| Manual helpers có side-effect | OptimizationTestDriver dùng legacy `Input.GetKeyDown`, tắt vSync và bỏ giới hạn FPS; project lại chọn Input System mới. Không bật helper này như automated benchmark mặc định. |
| Build/render/device còn thiếu bằng chứng | Chưa xác nhận Windows subtarget, shader rendering, animation/IK feel, keyboard↔gamepad switching, physical device UI hoặc persistence qua relaunch. Không có build/Play Mode pass được tạo trong đợt đọc này. |
| Theo dõi tài liệu bằng Git | Checkout thiếu Git metadata; `.gitignore` hiện bỏ qua `/AGENTS.md`. File summary này nằm ở root để không rơi vào rule ignore `/docs`. |
