# Zombie Models Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Dựng sáu visual zombie có thể phân biệt ở camera gameplay, giữ bản ProBuilder chỉnh được và kiểm chứng qua spawn, animation, FX và pool.

**Architecture:** Dùng prefab hiện có làm cha cho các prototype. Dựng source ProBuilder riêng trong Editor, bake vào hệ tọa độ của renderer thân và dùng lại rig, Avatar, bindposes cùng đích FX. Chỉ đưa visual đã test vào prefab mà wave đang dùng.

**Tech Stack:** Unity 6000.6.0f1, ProBuilder 6.1.4, Unity Test Framework, SkinnedMeshRenderer.

**Spec:** `docs/superpowers/specs/2026-11-24-zombie-models-design.md`

## Global Constraints

- Năm zombie thường giữ thân gốc. BossBrute có toàn bộ geometry mới, vai và tay **trái giải phẫu** đột biến. Game view ở độ zoom gameplay là chuẩn đánh giá.
- Giữ root, Avatar, event đánh, stats, hitbox, NavMesh, loot, wave và timing stomp. Súng trên lưng chỉ là visual. Map rồi UI là hai đợt sau.
- Giữ các chỉnh sửa sẵn có trong checkout và scene Editor đang mở. Stage đúng các asset của từng task kèm file .meta. Commit mỗi task đã kiểm đạt.

## Review Focus

| Tình huống | Kiểm ở task |
|---|---|
| Scale khác nhau theo trục làm giáp lệch hoặc normals đảo khi bake | 1 · so mesh bake và source ở cùng bind pose |
| Animation ghi đè dáng chúi, hoặc súng xuyên vai giữa chu kỳ chạy | 2 · xem một vòng locomotion và melee từ trước, bên, sau |
| Tay trái boss biến dạng hoặc biến mất sát mép camera | 3 · kiểm joint weights và bounds trong wind-up, attack và dying |
| Hit flash, dissolve, particle hoặc vật liệu cũ còn sót khi reuse | 4 · kiểm cùng instance qua damage, death và respawn |
| Reimport hoặc bake lần hai làm mất liên kết prefab | 1 và 5 · kiểm GUID, mesh, bone và material sau khi reload |

## File và convention bàn giao

- Prefab gốc ở `Assets/ZombieWar/Prefabs/Ingame/Enemies/`. Tên asset là Walker, Runner, Tank, RifleCarrier, ShotgunCarrier, BossBrute. Tạo sáu prefab variant cùng tên trong thư mục mới `Assets/ZombieWar/Prefabs/Tests/ZombieModels/`.
- Trong `Assets/ZombieWar/Model/Zombie/`, tạo source chỉnh được tại `Authoring/{TankArmor,RiflePack,ShotgunPack,BossBruteBody}.prefab`. Mesh bake lưu vào `Baked/{Tank,RifleCarrier,ShotgunCarrier,BossBrute}.asset`. Walker và Runner dùng mesh gốc. Dùng chung TankArmor giữa hai variant nặng.
- Bake chạy trong Editor qua `Assets/ZombieWar/Editor/ZombieModels/ZombieVisualBaker.cs`. Tạo test asset contract tại `Assets/Tests/EditMode/ZombieModelAssetTests.cs` và test vòng đời tại `Assets/Tests/PlayMode/ZombieModelLifecycleTests.cs`. Kế thừa fixture đang có cho Play Mode.
- Bằng chứng lưu trong `.verification/zombie-models/` theo tên task và lượt chạy. Dùng Test Runner khi Editor mở. Entry point capture là `ScopeBTestRunnerCapture.Run(string mode, string outputPath, string testFilter = null)`. Tạo thư mục output trước, dùng đuôi .txt mới mỗi lần và đọc XML cùng tên. Chỉ tính pass khi đúng test được chạy, số test lớn hơn 0, không có failure.

### Task 1 · Chứng minh đường bake bằng Tank cạnh Walker

**Input** — Walker, Tank, renderer thân và skeleton trong NormalZombie. **Output** — Walker test, Tank test, TankArmor editable, Tank.asset cùng đường bake dùng lại cho task 2 và 3.

- [x] Trong ZombieModelAssetTests, thêm `Tank_Rebake_PreservesAssetAndBindPose`. Kiểm GUID trước/sau bake lần hai bằng `Assert.That(guidAfter, Is.EqualTo(guidBefore))`. Kiểm vertex thân, UV và weights gốc, vị trí giáp khớp bản authoring ở bind pose với sai số tối đa 1 mm trong world space, normals đúng hướng, material slot khớp submesh. Chạy EditMode, ghi nhận thiếu output ban đầu.
- [x] Tạo Walker test làm mốc. Dựng giáp vai đôi thấp, rộng và giáp lưng Tank bằng ProBuilder trên bản test. Đặt armor theo xương vai/lưng và dùng palette prefab hiện có.
- [x] Trong ZombieVisualBaker, triển khai entry point Editor `Bake(SkinnedMeshRenderer target, GameObject authoringRoot, bool includeOriginalBody, string meshAssetPath)`. Lấy dữ liệu source trong Editor kể cả FBX tắt Read/Write, giữ nguyên import settings. Chuyển geometry sang bind space, đổi normals theo inverse-transpose, bake weight phụ kiện vào bone tương ứng. Với boss, đọc weights thân mềm do task 3 author. Cập nhật mesh asset tại chỗ khi rebake, gán sharedMesh/materials lên renderer hiện tại và cập nhật localBounds.
- [x] Chạy lại test Tank, reimport asset rồi mở prefab test. So Walker–Tank cùng khung hình, trước/sau, ghi ảnh và commit asset, baker, test của task.

### Task 2 · Runner và hai carrier

**Input** — rig gốc, TankArmor, baker task 1. **Output** — Runner, RifleCarrier, ShotgunCarrier test cùng hai source phụ kiện và hai mesh bake.

- [x] Thêm `Carriers_BakedMesh_KeepsOriginalBodyAndBackAttachment` trong ZombieModelAssetTests. Với cả hai carrier, kiểm mesh khác thân gốc, giữ các vertex và weights thân, các vertex súng có weight 1 vào xương lưng đã chọn. Chạy EditMode và xác nhận thiếu mesh trước khi dựng.
- [x] So Runner với Walker trong clip run. Dùng scale variant hiện có. Nếu cần thêm độ chúi và thu khuỷu, dùng bản clip locomotion riêng cùng AnimatorOverrideController cho Runner và RifleCarrier. Giữ các clip attack, dying và event hiện hành.
- [x] Dựng rifle chéo nhô qua vai trên RifleCarrier, shotgun gần ngang ngoài mảng giáp trên ShotgunCarrier. Chạy bake và test asset, xác nhận cả hai carrier đạt.
- [x] Quay một vòng chạy và melee ở camera gameplay. Kiểm nòng súng, giáp và đầu ở ba góc, so cả hai carrier với loại gốc. Chỉnh source, bake lại, lưu góc sau để duyệt, commit.

### Task 3 · Boss Brute toàn thân mới

**Input** — bind pose skeleton zombie và prefab BossBrute. **Output** — BossBruteBody editable, BossBrute.asset và BossBrute test.

- [x] Thêm `BossBrute_NewBody_UsesOriginalRigAndValidWeights`. Kiểm mesh riêng, Avatar/rootBone giữ reference, tổng weight mỗi vertex xấp xỉ 1, index hợp lệ, geometry cẳng tay trái vượt cẳng tay phải về chiều dài và bề rộng trong bind pose. Chạy EditMode và ghi nhận baseline.
- [x] Dựng đầu, thân, hai tay và hai chân bằng ProBuilder. So với Tank ở cùng scale hiển thị. Đặt đầu nhô trước, đắp vai trái, cẳng tay trái dài thấp, khớp chân trùng xương và chân chạm đất.
- [x] Bind boss vào skeleton hiện có. Blend weights quanh vai, khuỷu, hông và đầu gối, lưu mapping/weights cùng source authoring để rebake được. Bake với includeOriginalBody=false. Kiểm mesh bake chỉ gồm geometry mới. Chạy lại test boss.
- [x] Xem chase, wind-up, resolve và dying trên instance boss thật. Kiểm vai/khuỷu ở pose gập nhất, bàn chân, cẳng tay sát đất và bounds ở mép camera. Lưu chuỗi ảnh Tank–Boss và stomp, chỉnh rồi commit.

### Task 4 · Kiểm sáu visual qua gameplay trong ScopeBTest

**Input** — sáu prefab test. **Output** — lineup, kiểm chứng vòng đời và bằng chứng Game view.

- [x] Trong ZombieModelLifecycleTests, dùng ScopeBTestFixture với scene `Assets/ZombieWar/Scenes/Tests/ScopeBTest.unity`. Clone `Assets/ZombieWar/ScriptableObjects/Tests/ScopeBLevel.asset` trong bộ nhớ, trỏ cả wave groups và named encounters sang prefab test trước khi bắt đầu level. Kiểm spawner thực sự trả về mesh của variant đang xét. Giữ nguyên level asset trên đĩa.
- [x] Viết `Variants_DamageDeathAndPoolReuse_RestoreVisual` cho cả sáu. Kiểm cùng renderer là đích hit flash, dissolve và particle shape. Làm bị thương, gây chết, theo dõi emission và pool release. Lấy lại đúng instance, kiểm material ban đầu, trạng thái renderer, FX sạch và đủ hình học. Chạy PlayMode và chỉnh wiring của prefab khi có lỗi.
- [x] Dựng lineup bằng instance test. Lưu ảnh trước/sau ở cùng camera và kích thước gameplay. Kiểm Walker–Runner, hai carrier và Tank–Boss bằng silhouette. Chơi thử encounter có zombie di chuyển, carrier chết rơi súng và boss stomp. Lưu clip hoặc chuỗi ảnh có thời điểm.
- [x] So kết quả với spec, sửa trực tiếp source ProBuilder và lặp đúng test của phần đã chỉnh. Ghi kết quả automation và nhận xét bằng mắt riêng, commit bộ test và bằng chứng đã chọn.

### Task 5 · Tích hợp và kiểm sau reimport

**Input** — visual đã đạt task 4. **Output** — prefab gameplay dùng mesh đã duyệt, source editable và kết quả kiểm sau tích hợp.

- [x] Ghi GUID, cấu hình gameplay và reference của sáu prefab hiện tại. Chuyển đúng visual overrides đã kiểm vào prefab gốc theo tên. Giữ prefab test dùng được sau khi prefab cha thay đổi, so lại để phát hiện override thừa hoặc bị nhân đôi.
- [x] Reimport mesh/prefab, mở lại project ở thời điểm an toàn cho scene đang làm. Chạy ZombieModelAssetTests, so GUID trước/sau, xác nhận prefab dùng được với material, bones và authoring source còn đủ. Kiểm diff các property ngoài visual bằng baseline.
- [x] Chạy trọn EditMode và PlayMode với output mới. Kiểm XML, đặc biệt WaveConfigurationTests, BossStompTests, DissolveSurfaceTests, ZombieModelLifecycleTests và ProductionPromotionTests. Chạy Home → Start ở GameplayZombie, xác nhận spawner dùng visual mới. Ghi screenshot/clip ở Game view cho bàn giao.
- [x] Commit phần tích hợp cùng kết quả xác minh. Báo rõ phần nào được test bằng mắt, phần nào bằng test tự động và mọi giới hạn còn lại.
