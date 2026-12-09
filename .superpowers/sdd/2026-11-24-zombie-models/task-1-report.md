# Task 1 · Walker và Tank

## Bàn giao

- Hai prefab variant tại `Assets/ZombieWar/Prefabs/Tests/ZombieModels/` kế thừa trực tiếp Walker và Tank trong `Prefabs/Ingame/Enemies/`. Walker dùng nguyên thân FBX.
- `Assets/ZombieWar/Model/Zombie/Authoring/TankArmor.prefab` chứa 13 phần ProBuilder. Mỗi vai có một shell vát cạnh, lớp giáp dưới, đai và vạch nhận diện. Giáp lưng có một tấm lớn, hai gân nổi và hai đai nối. Các phần dùng chung atlas `Military_base.mat`.
- `Assets/ZombieWar/Model/Zombie/Baked/Tank.asset` có 3.147 vertex gồm 2.107 vertex thân gốc và 1.040 vertex phụ kiện. Hai submesh dùng TankSkin và Military_base trên renderer thân có sẵn. GUID của mesh là `479081c9cc94d264b91991d542d9c23a`.
- `Assets/ZombieWar/Editor/ZombieModels/ZombieVisualBaker.cs` cung cấp `Bake(SkinnedMeshRenderer, GameObject, bool, string)`. Đặt prefab authoring tại bind pose dưới transform của renderer, với local TRS identity. Tên group chứa MeshFilter phải khớp xương trong rig. Ghép các prefab authoring dưới một root chung để bake cho carrier. Baker đọc source FBX trong Editor, gom submesh theo material, cập nhật mesh tại chỗ và tính bounds trong hệ của root bone.
- Commit dùng đúng các thay đổi ProBuilder 6.1.4 đã hiện diện trong manifest và lockfile của checkout.

## Test và kiểm hình

- **RED** — `.verification/zombie-models/task1-red.xml`, 1 test được chạy, fail đúng tại `The baked Tank mesh is missing.`
- **Chẩn đoán** — Lần đầu đọc lại 5.290 influence cho thấy setter `SetBoneWeights` làm tròn sai khác tối đa 0,00000011920929. Setter bốn influence của mesh cho kết quả trùng từng float với FBX này. `task1-weights2.xml` giữ giá trị trước khi sửa.
- **GREEN** — `.verification/zombie-models/task1-focused3.xml`, 1/1 pass. Test xác nhận vertex thân, UV0, bindpose, số influence, thứ tự xương và weights gốc. Với toàn bộ vertex giáp, test so tọa độ world trong 1 mm, normals, bone/weight, bounds và triangle theo material. Test xoay và scale source không đều, bake hai lần, reimport rồi kiểm GUID, mesh reference cùng cấu hình FBX.
- **Full EditMode** — `.verification/zombie-models/task1-edit-full.xml`, 51 pass, 1 fail, 0 skip. `WaveConfigurationTests.WaveProgression_LegacyLevelUsesModeZeroAndKeepsQuota` yêu cầu SpawnQuota trong khi LevelData của checkout đã dùng SurvivalTimeline. Cùng test đã fail ngày 22/11 trong `.verification/scope-b/task10-edit-final.xml`. Hash LevelData trong main và clone khớp.
- Ảnh 1.152 × 550 trong `.verification/zombie-models/`. Thứ tự trái qua phải là Walker test, Tank gốc, Tank test. `task1-front.png` và `task1-back.png` lấy mẫu clip walk trong Editor preview. `task1-bind-front.png` và `task1-bind-back.png` so bind pose. Sau lần xem đầu đã sửa UV của ProBuilder để dùng đúng ô slate/ochre, hạ vai và bổ sung dây nối giáp lưng.

## Môi trường cho task tiếp theo

Unity 6000.6.0f1 chạy bản sao cô lập trong `.zmodelqa`. Editor tác giả vẫn giữ scene đang mở. QA host ở `.zmodelqa/Assets/Editor/ZombieModelQaHost.cs`; PID hiện tại ghi trong `.zmodelqa/Library/ZombieModels.ready`. Mọi file trong thư mục `.zmodelqa` chỉ dùng cho QA local.

Gửi một request UTF-8 vào `.zmodelqa/Library/ZombieModels.request` khi request trước đã được lấy. Xem trạng thái ở file `ZombieModels.receipt` cùng thư mục. Các lệnh một dòng gồm `refresh` (sau khi sync code), `generate` (dựng lại asset của riêng Task 1), `photos` và `stop` (đóng riêng QA Editor). Lệnh `test` nhận các dòng tiếp theo lần lượt là `EditMode` hoặc `PlayMode`, tên file .txt mới và tên test tùy chọn. Kết quả XML thực tế xuất vào `.verification/zombie-models/` ở main. Các lệnh dựng/chụp chỉ dùng scratch scene trong clone, sau đó mở lại LoadScene ở clone.

## Self-review và phần chưa kiểm

- Kiểm lại hai prefab parent, GUID và hash file bàn giao so với bản đã test. Task 1 chỉ tạo prefab variant test, source và output dành cho Tank.
- Preview walk là một pose từ clip gốc. Kiểm cả chu kỳ chase/melee, hit flash, dissolve, pool và ảnh Game view đúng camera gameplay thuộc các gate tiếp theo.
- Đường source cứng hiện dùng group theo bone. API bốn influence bảo toàn chính xác skin của Zombie.fbx. Phần skinned source mềm cho thân Boss thuộc Task 3.
