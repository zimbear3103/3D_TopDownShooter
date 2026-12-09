# Task 2 · Runner và hai carrier

## Asset bàn giao

- Ba prefab tại `Assets/ZombieWar/Prefabs/Tests/ZombieModels/` kế thừa trực tiếp Runner, RifleCarrier và ShotgunCarrier tương ứng. Trên Runner chỉ có thay đổi visual ở Animator. Hai carrier dùng đúng renderer thân kế thừa và hai material slot.
- `RiflePack.prefab` có 9 phần ProBuilder. RifleCarrier có 2.827 vertex gồm 2.107 vertex thân gốc và 720 vertex phụ kiện. Nòng nhô chéo qua vai. GUID mesh là `85b195bcb44b0e8448cac3535001f4ea`.
- `ShotgunPack.prefab` có 7 phần ProBuilder. ShotgunCarrier có 3.707 vertex gồm 2.107 vertex thân, 1.040 vertex từ TankArmor và 560 vertex shotgun. Khối shotgun nằm gần ngang ngoài giáp lưng. GUID mesh là `c71695fb8d71f614082c7144af9d82c4`.
- Hai pack dùng atlas Military_base, có weight 1 vào Zombie_Spine2. Source chỉnh được trong `Assets/ZombieWar/Model/Zombie/Authoring/`. Để rebake, đặt các source dưới một root mới là con của renderer ở bind pose với local TRS identity. Với ShotgunCarrier, thêm TankArmor trước ShotgunPack. Gọi ZombieVisualBaker.Bake với tùy chọn giữ thân và đường dẫn baked mesh tương ứng.
- Runner và RifleCarrier dùng chung `Animation/Zombie/RunnerLocomotion.overrideController`. Controller chỉ thay run bằng `RunnerChase.anim`, giữ loop 0,8 giây, rig, root, clip attack với OnAttackHit và dying gốc. Scale visual lấy trực tiếp từ từng prefab cha.

## Chỉnh qua hình và phép đo

- Ở clip run gốc, góc nghiêng về trước trung bình từ hông đến ngực của Walker là 16,32° và Runner là 16,15°. Scale thu hẹp vai nhưng chưa tách được hai dáng ở góc ngang. Lần chỉnh đầu làm góc Runner giảm xuống 9,57°. Sau khi đổi dấu hai curve Spine/Chest, đo lại cùng 24 phase được **22,83°**. Bề ngang hai khuỷu của Runner từ 0,553 m xuống 0,489 m. Trung bình ở melee giữ 4,52° và 0,507 m như trước chỉnh. [Baseline](../../../.verification/zombie-models/task2-pose-baseline.csv) · [Số đo cuối](../../../.verification/zombie-models/task2-pose-metrics.csv)
- Hạ và thu ngắn shotgun sau lần quay đầu, đưa khối nâu ra khỏi mảng vàng chói của atlas. Ở góc sau, shotgun vắt qua giáp và hai đầu vẫn lộ, rifle tạo đường chéo riêng. Ở góc trước, phần nòng rifle còn nhô trên đường vai. Khi xoay ngang, thân che một phần rifle. Đã xem từng phase ở ba góc trong cả hai chu kỳ.
- Thứ tự trái sang phải là Walker test, Runner test, RifleCarrier gốc, RifleCarrier test, Tank test, ShotgunCarrier gốc và ShotgunCarrier test. Hai ảnh động APNG gồm 24 phase cho mỗi clip, ba hàng lần lượt là trước, ngang và sau. Mỗi hàng là phần cắt đúng tỉ lệ pixel từ camera gameplay 1.152 × 648, FOV 5°, khoảng cách 105, pitch 40°. [Chu kỳ run](../../../.verification/zombie-models/task2-run-cycle.png) · [Chu kỳ melee](../../../.verification/zombie-models/task2-attack-cycle.png) · [Ảnh lưng nguyên khung](../../../.verification/zombie-models/task2-rear.png)

## Test

| Lượt kiểm | Kết quả |
|---|---|
| EditMode trước khi dựng mesh | Cả hai carrier fail đúng ở baked mesh còn thiếu. Tank pass. [XML](../../../.verification/zombie-models/task2-red-verified.xml) |
| EditMode trước khi thêm run override | Runner fail đúng ở controller còn thiếu. [XML](../../../.verification/zombie-models/task2-run-pose-red.xml) |
| EditMode cuối, ZombieModelAssetTests | 4/4 pass. Hai carrier giữ thân, UV, bindpose, weights. Mỗi phần phụ kiện khớp source trong 1 mm, normals, bone, submesh/material và bounds đều đạt. Controller chỉ đổi run. Test Tank dịch source giữa hai lần bake và kiểm geometry mới cùng GUID cũ sau reimport. [XML](../../../.verification/zombie-models/task2-focused-final.xml) |
| Play Mode pose capture | 1/1 pass tại ScopeBTest. Animator thực chạy state Moving và attack khi lấy mẫu. Ghi đủ 24 phase mỗi state, tay dịch chuyển qua chu kỳ, Domain Reload được khôi phục. [XML](../../../.verification/zombie-models/task2-pose-final.xml) · [Mã capture](../../../.verification/zombie-models/task2-pose-capture.cs) |
| Full EditMode | 54/55 pass. WaveConfigurationTests.WaveProgression_LegacyLevelUsesModeZeroAndKeepsQuota đòi SpawnQuota, LevelData hiện dùng SurvivalTimeline. Cùng assertion đã fail ở Task 1. [XML](../../../.verification/zombie-models/task2-edit-full.xml) |

Unity 6000.6.0f1 chạy bản QA cô lập. Đã đối chiếu SHA-256 của 18 dependency nguồn giữa QA và main, sau đó kiểm byte của 9 asset cùng 9 meta bàn giao và script test. Hai lượt thử selector đầu diễn ra khi runner vẫn nạp assembly cũ. XML RED trong bảng là lượt đã thực thi cả hai case sau recompile.

## Phạm vi kiểm và rủi ro

Capture đặt các actor trên nền trung tính, dùng camera thật của ScopeBTest và lấy mẫu normalized time trong Play Mode. Trong lượt chụp, AI, NavMesh, collider và animation event được tắt để các pose đứng cùng vị trí. Giao diện, chase tự điều hướng, contact damage, hit flash, dissolve, pool và độ rõ trong đàn thuộc Task 4. Việc chuyển visual sang prefab production thuộc Task 5.
