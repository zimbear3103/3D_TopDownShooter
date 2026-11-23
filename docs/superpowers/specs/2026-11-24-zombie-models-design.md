# Bộ model zombie cho góc nhìn gameplay

Ngày 24/11/2026. Bộ dáng đã duyệt. Phạm vi đợt này gồm visual của sáu enemy. Thứ tự tiếp theo là map rồi UI.

## Mục tiêu và lựa chọn

Người chơi cần nhận ra tốc độ, độ nặng, carrier và boss ngay giữa một đàn đang di chuyển. Dùng Walker làm mốc về giải phẫu và tỉ lệ. Xem cả mặt trước lẫn lưng ở độ zoom gameplay. Màu là tín hiệu phụ.

| Hướng đã cân nhắc | Đánh đổi | Quyết định |
|---|---|---|
| Giữ thân và rig hiện có cho cả sáu, thêm chi tiết ProBuilder | Ít việc skinning, nhưng boss vẫn lộ hình thân cũ | Đã cân nhắc |
| Dựng mới toàn bộ sáu thân | Tự do về hình khối, tăng việc skinning và kiểm tra biến dạng trên từng clip | Đã cân nhắc |
| Giữ năm thân thường, dựng toàn thân Boss Brute mới theo zombie gốc | Tập trung khối lượng modeling vào boss, đồng thời giữ họ hàng thị giác giữa các con | Người dùng chọn và duyệt bảng dáng |

## Dáng đã duyệt

| Prefab | Đặc điểm cần thấy ở Game view |
|---|---|
| Walker | Thân gốc, vai trần xuôi, dáng đi thường. Đây là mốc đối chiếu. |
| Runner | Cùng thân gốc, vai hẹp, trọng tâm chúi trước, khuỷu thu gọn khi chạy. |
| Tank | Hai giáp vai thấp và bè, lưng rộng với một mảng giáp lớn. Khối vai cân đối. |
| RifleCarrier | Dáng Runner, rifle đeo chéo lưng, đầu nòng nhô qua đường vai. |
| ShotgunCarrier | Dáng Tank, shotgun đeo gần ngang trên lưng, nằm phía ngoài giáp lưng. |
| BossBrute | Dựng mới đầu, thân và tứ chi theo giải phẫu zombie gốc. Đầu nhỏ nhô trước, vai **trái giải phẫu** nhô cao, cẳng tay trái dài và nặng. Dáng phải đọc được cả khi xoay lưng. |

## Phương án kỹ thuật đề xuất

- Dùng Unity 6000.6.0f1 và ProBuilder 6.1.4 hiện có. Giữ bản editable của các mảng giáp, súng trang trí và toàn thân boss để chỉnh khối trong Inspector/Scene view. Tái sử dụng palette military/survival, hạn chế material slot.
- Prototype bằng bản sao prefab trong khu test. Dùng lineup sáu con ở cùng độ zoom để chỉnh tỉ lệ, sau đó spawn từng prefab qua luồng gameplay trong ScopeBTest để kiểm animation, FX và pool. Giữ riêng đường tham chiếu của prototype để gameplay chính tiếp tục dùng asset hiện tại trong thời gian thử.
- Giữ rig, Avatar, Animator và animation event của prefab đang dùng. Năm con thường giữ hình học thân từ Zombie.fbx. Lấy scale từng variant hiện tại làm điểm xuất phát. Chỉnh tư thế Runner trong lớp visual riêng của Runner và RifleCarrier nếu locomotion hiện tại cần thêm độ chúi.
- Boss dùng mesh mới trên rig cũ. Dựng khối quanh xương, đặt pivot tại khớp và tinh chỉnh trọng số vai, khuỷu, cổ tay qua clip có sẵn. Dùng renderer thân sẵn có làm đích cho mesh đã bind. Giữ root gameplay tại chân và khóa chân theo clip. Boss dùng chu kỳ wind-up và stomp hiện có.
- Bake các phần ProBuilder vào cùng skinned mesh cho từng visual cần thêm geometry. Phần cứng dùng weight theo một xương phù hợp, phần thân giữ weights, bindposes và UV. Cách này cho hit flash và dissolve tiếp tục tác động toàn bộ bề mặt qua renderer mà prefab đang tham chiếu. Kiểm tra cả particle shape, bounds, normals và material sau bake. Mesh mới lưu thành asset riêng.
- Súng trên lưng là chi tiết nhận diện carrier. Loot, thời điểm rơi súng, AoE, HP, damage, hitbox, NavMesh và lịch wave dùng cấu hình sẵn có. Giữ giai đoạn map và UI cho sau khi duyệt visual zombie trong gameplay.

## Kiểm chứng và bàn giao

1. Bàn giao sáu prefab test dùng được, source ProBuilder cho phần mới và mesh/material đầu ra có reference ổn định sau khi mở lại project. Walker có thể dùng nguyên visual gốc làm baseline.
2. Chụp Game view với đội hình đứng chung và góc sau của hai carrier. Kiểm tra ngay ở kích thước gameplay. Runner phải đọc được cạnh Walker, hai carrier phải tách khỏi loại gốc, Tank và boss phải phân biệt được bằng đường bao.
3. Chạy chase, melee của zombie thường, chu kỳ stomp của boss, hit flash, dying/dissolve và ít nhất một lần respawn từ pool. Kiểm đầu nòng xuyên vai, tay boss xuyên đất, chân trượt, clipping do bounds và mesh/phụ kiện bị sót sau dissolve. Lưu clip hoặc chuỗi ảnh cho chuyển động và phân biệt kết quả Play Mode với kiểm tra asset tĩnh.
4. Tinh chỉnh góc đeo, palette, mật độ polygon và weights dựa trên Game view. Người dựng quyết định các thông số nhỏ này trong phạm vi dáng đã duyệt. Khi hình và chuyển động đạt yêu cầu, chuyển visual đã kiểm sang prefab tích hợp, giữ GUID của prefab mà wave đang tham chiếu.
