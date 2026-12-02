# Task 3 · BossBrute toàn thân mới

## Bàn giao

- BossBruteBody.prefab gồm 26 khối ProBuilder, pivot nằm trên khớp rig. Mỗi khối lưu chuỗi bone và hệ số nội suy theo vertex trong ZombieSkinBinding. Có thể di chuyển vertex rồi bake lại. Khi thay topology phải cập nhật mapping theo thứ tự vertex mới.
- BossBrute.asset gồm 2.944 vertex, 1.576 triangle, 62 bindpose, một material dùng tám ô atlas. Đầu nhô trước, vai và cẳng tay trái nặng, quần tối và ba dải gân đỏ ở bên trái. Prefab test kế thừa BossBrute hiện hữu, dùng chính renderer thân và các component FX sẵn có.
- Baker dựng lại mesh từ dữ liệu ProBuilder trước khi áp weight. Mesh hiển thị mà Unity import có thể tách thêm vertex cho UV2. Khi ghi đè, baker cập nhật native buffer trên asset hiện tại để GUID và các reference tiếp tục dùng được.

## Kết quả kiểm tra

Evidence bên dưới nằm trong .verification/zombie-models.

| Kiểm tra | Kết quả | Evidence |
| --- | --- | --- |
| Baseline thiếu mesh | 1 test chạy, fail ở assertion thiếu BossBrute.asset | task3-body-red.xml |
| EditMode trên asset cuối | 55 pass, 1 fail đã có từ Task 1 và Task 2. Test Boss, Tank và carrier đều pass | task3-pivot-edit-full.xml |
| Play Mode trên asset cuối | 1/1 pass. Spawn qua pool trong ScopeBTest; chase thực, telegraph, player mất HP lúc resolve, vào state dying sau lethal hit | task3-pivot-motion.xml |
| 36 mẫu trong cùng lượt | Mọi vertex nằm trong world bounds tại các mẫu đã đo. Tâm renderer ở viewport x = 0,940 trong phép kiểm mép camera | task3-motion.csv |

Test EditMode load lại prefab source và bake asset tạm rồi so vị trí, normal, UV và bone weight với mesh giao. Số vertex khớp tổng geometry editable. Test giữ controller, avatar, root bone và thứ tự bone theo NormalZombie, so độ dài/rộng hai cẳng tay trong bind pose và kiểm weight quanh khớp tay/chân.

Lần Play Mode đầu ghi nhận vertex vượt bounds 0,531 m trên camera-edge. Baker đã mở rộng chiều sâu và chiều cao theo tầm với ngang của cánh tay. Lần kiểm UV phát hiện mesh render từ prefab đã import có 3.494 vertex so với 2.944 vertex authoring, và native buffer của asset cũ vẫn giữ UV tự động khi ghi đè. Bản cuối đã kiểm tám ô UV trên buffer ghi xuống đĩa, so UV sau rebake và xem lại ảnh render.

## Ảnh Play Mode

- task3-front.png và task3-back.png so Boss với Tank trên cùng sàn và cùng camera lens. Góc camera được xoay cho hai ảnh đối chiếu.
- task3-chase.png, task3-deepest-elbow.png, task3-windup.png, task3-resolve.png và task3-dying.png chụp chuyển động thực. Vai trái vẫn nhô lên khi nhìn từ lưng; cẳng tay giữ được khối khi gập. Vòng stomp hiện ở wind-up, biến mất ở resolve và player hiện hit flash.
- task3-camera-edge.png chụp boss cạnh biên hình. Camera được dời ngang cho phép kiểm này.

## Đồng bộ và giới hạn

SHA-256 file authoring là 07C86E8A3FEF203B1C6EEB373B39453E59113D2C9988E0A09663F0F26931580C. Mesh cuối là 9BCCF0460B87A445DD2328627C340A5F49FF583CABE988977F248842FF20565B. Prefab test là 43724D281D2262FCBCDD1F203D958490292E938EF96446A3A4C2A965FA5F6644. Clone QA và main dùng cùng nội dung và meta cho các file bàn giao.

Trong 35 mẫu lúc còn sống, tay trái thấp nhất ở 1,012 m trên root; boot thấp nhất 0,075 m dưới root. Phép đo dùng root actor làm mốc và chưa đo sai số so với mặt terrain tại từng ngón chân. Ảnh dying là một frame của clip, trước dissolve. Kiểm tra nhiều góc spawn, hit flash của boss, dissolve và tái dùng instance thuộc Task 4. Lỗi EditMode còn lại là WaveConfigurationTests.WaveProgression_LegacyLevelUsesModeZeroAndKeepsQuota do fixture chờ SpawnQuota trong khi LevelData dùng SurvivalTimeline.

## Review round 1 · Tiếp xúc đế giày với terrain

Trong clone QA, chạy PlayMode filter `BruteFootContactTests.Chase_PlantedSolesTouchTerrainAndAlternate` với fixture ScopeBTest. Bản capture độc lập và CSV đặt ở `.verification/zombie-models/BruteFootContactTests.cs` và `task3-foot-contact.csv`. Để chạy lại, đặt file .cs cùng assembly PlayMode trong clone rồi chạy filter. Test ghi CSV vào thư mục evidence của main từ clone.

Lượt đầu không render camera từng frame. State Moving và normalizedTime vẫn tiến nhưng cả hai đế đều nằm ngang ở cùng khoảng hở 0,0951 m trong toàn bộ chu kỳ. Lượt sau render đúng Camera.main vào target 800 × 450, chỉ đo khi bounds của boss nằm trong frustum. Animation, rig, culling mode, NavMeshAgent và mesh dùng nguyên cấu hình. XML `task3-foot-initial.xml` ghi nhận phép đo pose đứng yên. XML `task3-foot-rendered.xml` ghi 1/1 pass trên đúng mesh 9BCCF046…0565B.

Mỗi frame chiếu tám tia từ tám vertex độc lập ở vòng đế ngoài của từng chân, xuống TerrainCollider của ScopeBMap(Clone). Collider và Terrain render dùng cùng TerrainData. Ở chiều cao boss khoảng 2,5 m, dung sai chống chân là −3,5 đến +4 cm (tối đa 1,6% chiều cao). Kiểm tra toàn bộ chuỗi không xuyên sâu hơn −3,5 cm. Đối chứng yêu cầu chân kia nhấc ít nhất 10 cm trong mẫu chống chân, để hai chân treo cùng nhau không thể pass.

| Trong 288 frame chase | Trái | Phải |
| --- | --- | --- |
| Mẫu chống chân đồng thời chân kia nhấc | 16 trên 3 lượt tiếp cận | 109 trên 4 lượt tiếp cận |
| Khoảng cách đế với mặt terrain trong các mẫu chống | +0,52 đến +3,87 cm | −2,68 đến +3,97 cm |
| Độ hở đế lớn nhất khi nhấc | 25,55 cm | 20,43 cm |

Mỗi dòng CSV lưu phase, chân, vị trí world của điểm đế thấp nhất, cao độ địa hình ngay dưới điểm đó và khoảng hở của chân đối diện. Mặt terrain đoạn chase này phẳng. Kết quả đủ để giữ geometry hiện tại; độ trượt ngang và đường dốc nằm ngoài phép đo.
