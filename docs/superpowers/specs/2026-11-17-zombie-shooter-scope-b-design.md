# Zombie Shooter — Scope B Design

Ngày: **17/11/2026**. Trạng thái: **người dùng đã duyệt design** trong cuộc trò chuyện. Feature chưa được triển khai; implementation plan được lập ở bước tiếp theo.

## 1. Mục tiêu

Hoàn thiện zombie shooter hiện tại theo tinh thần rubric Unity 3D: combat có feedback, nguồn đạn/súng có mục đích, map dễ đọc, enemy variety, 10 waves, boss và UI/Top 5. Giữ bản sắc bắn súng và luật survival; không chuyển sang RPG hoặc EXP-based survivor.

Đây là thay đổi nhiều hệ thống, nên chia thành các giai đoạn độc lập để code thử trong scene test, chỉnh thông số, test bằng mắt và chạy thử trước khi tích hợp.

## 2. Quyết định người dùng đã chốt

- Chọn **B**: ammo/gun drops + map/feedback + ba loại zombie thường + 10 waves + boss HP bar/AoE + UI/Top 5.
- Giữ gameplay bắn súng: move/aim, auto-fire khi aim, reload, đổi súng và grenade.
- Ammo chia theo **Pistol / Rifle / Shotgun**.
- Súng chưa sở hữu thì **không được drop ammo và không được nhặt ammo của loại đó**.
- Súng đã sở hữu nhưng đang holster vẫn là súng đã sở hữu; điều kiện không phụ thuộc súng đang cầm.
- Zombie có tỷ lệ drop ammo; một số zombie cụ thể sẽ drop gun.
- Không làm EXP hoặc dash. Kỹ năng hỗ trợ chỉ là phần có thể xem xét sau, không nằm trong scope B cơ sở.

Các thông số và quy tắc mang nhãn **đề xuất** dưới đây do AI đưa ra và đã được duyệt cùng design làm giá trị khởi điểm cho prototype. Chúng chưa có bằng chứng balance từ Play Mode; thay đổi sau test phải ghi lại lý do và kết quả.

## 3. Các hướng đã cân nhắc

| Hướng | Phạm vi và đánh đổi | Kết quả |
|---|---|---|
| A — Tập trung polish | Loot, map, damage feedback, HUD và Top 5; giữ hệ waves/enemy hiện tại. Ít nội dung mới nhưng còn thiếu enemy variety/boss. | Không chọn |
| B — Hoàn thiện theo rubric chuyển thể | Có toàn bộ A, thêm ba zombie thường, 10 waves và boss. Cần thêm thời gian balance/presentation, nhưng thể hiện được nhiều hệ Unity hơn. | **Người dùng chọn** |

Với ammo, đã chọn theo loại súng thay cho ammo chung; không xây kho đạn cho súng chưa mở khóa.

## 4. Đối chiếu rubric một cách trung thực

Mỗi nhóm của rubric gốc tối đa 2 điểm. Không suy ra điểm thực tế từ source và không tự chia điểm con khi đề chưa cung cấp trọng số.

| Nhóm | Hiện có trong source | Hướng scope B | Phần không coi là tương đương hoàn toàn |
|---|---|---|---|
| Tài nguyên/map | Military base, props, baked NavMesh, camera top-down khoảng 30 độ | Polish military base, tầm nhìn và routes; bake lại sau thay layout; test góc camera | Không import RPG packs chỉ để đủ tên; nguồn/license asset cần kiểm tra riêng; không hứa đúng 50 độ trước test |
| Điều khiển/combat | Move 8 hướng, một survivor, ba súng, aim-trigger auto-fire, grenade, animation/IK | Giữ combat, thêm loot/ammo feedback và damage numbers | Ba súng không phải ba autonomous skills; không làm dash; lựa chọn hai nhân vật không nằm trong B đã chọn |
| AI/waves/boss | Một NormalZombie, hai wave definitions, wave cuối lặp | Walker/Runner/Tank, 10 waves theo thời gian, boss riêng với HP/AoE | Các variant phải có vai trò và silhouette rõ; phóng to zombie không đủ để gọi là boss |
| Loot/progression | Static weapon/bomb pickups và ammo crate | Ammo drops theo ownership, gun carriers cụ thể | Không có EXP, gold/health/magnet drops, level-up hoặc chọn 1/3 upgrades; loot không được ghi là đã thực hiện các cơ chế đó |
| UI/score/audio | Home, HUD, Settings/Result/Message, best score và audio | Welcome, Home, HUD, Pause/Settings, Result + Top 5 LOCAL | Pause/Settings không phải màn chọn bí kíp; best score cũ không phải bảng Top 5; chưa có năm ảnh reference |

Nguồn tổng quan: [PROJECT_SUMMARY.md](../../../PROJECT_SUMMARY.md). Các điểm ảnh hưởng design đã được đọc lại từ source trong phiên này; visual/runtime acceptance vẫn còn phải thực hiện.

## 5. Những gì giữ nguyên

- Win khi sống đủ **180 gameplay seconds**, Lose khi player chết. Boss chết không tự Win; hết timer mà boss còn sống vẫn Win nếu player sống.
- Score = **kill count**, mỗi enemy chết được ghi đúng một lần; boss cũng một kill. Nhặt ammo/gun không cộng điểm.
- Starting loadout hiện tại: Pistol và một grenade. Giữ damage, fire interval, magazine/reload, projectile và grenade behavior của baseline trước khi tune bằng Play Mode.
- Gun mới nhặt vẫn equip theo behavior hiện tại. Gun trùng kind vẫn equip instance đã sở hữu, giữ ammo; chưa đổi nó thành bonus ammo.
- Giữ hai scene chính `LoadScene` và `GameplayZombie`, System persistence, runtime map/player lifecycle, NavMesh và pooling hiện có.
- Không sửa shared ScriptableObject trong runtime; không đưa backend hoặc online leaderboard vào scope.

## 6. Ammo và gun drops

### 6.1 Ownership và nguồn dữ liệu

Ownership lấy từ inventory của `PlayerController`, theo `WeaponKind`; không suy ra từ ActiveWeapon hoặc active state của weapon GameObject. Weapon holstered hiện bị disable nhưng vẫn được nhận ammo.

Loot controller nghe `ZombieSpawner.ZombieKilled`, chụp vị trí chết và loot settings ngay trong callback. Không đợi `DeathCompleted`, vì corpse còn animation/dissolve và có thể đã được pool reuse. EndRun/despawn không tạo drop.

Loot settings mở rộng `ZombieScriptableObject`: ammo chance và gun drop tùy chọn. Carrier có data asset riêng để không vô tình làm mọi Runner/Tank drop gun.

### 6.2 Đề xuất ammo roll ban đầu

- Mỗi zombie thường chết thật có **một roll 25%**; carrier cũng là zombie thường. Boss không roll ammo ở bản đầu.
- Roll trượt thì kết thúc. Roll trúng mới lập danh sách kind **đã sở hữu và còn reserve room tại thời điểm chết**.
- Danh sách rỗng thì không drop, không reroll và không đổi thành ammo của súng chưa sở hữu.
- Chọn đều một kind trong danh sách hợp lệ. Có thêm súng không tự nhân tổng drop chance.
- Một packet: **Pistol 12 rounds / Rifle 12 rounds / Shotgun 3 shells**. Đây là thông số khởi điểm để test, không phải kết luận balance.
- Ammo giữ nguyên kind sau khi spawn. Lần pickup phải kiểm tra lại ownership, player.CanAct và reserve room; không tự đổi kind theo súng đang cầm.

### 6.3 Đề xuất reserve/pickup policy

Thêm reserve bằng đường riêng; không gọi Initialize, Configure, ResetWeapon hoặc OnRefillAllAmmo. Các đường đó có thể refill magazine, cancel reload hoặc recycle bullet đang bay.

Đề xuất cap reserve mới = `(MagazineMaximum - 1) * MagazineCapacity`: **24 Pistol / 60 Rifle / 12 Shotgun** theo asset hiện tại. Source hiện chưa có reserve-cap policy riêng; đây là giới hạn mới cho loot.

- Pickup chỉ tăng reserve đúng weapon instance; không auto-reload, auto-switch, đổi next-shot time hoặc reset reload progress.
- Nhận được một phần thì trừ đúng số rounds đã nhận; phần còn lại nằm trên pickup.
- Chưa sở hữu, reserve đầy, pause hoặc player chết: nhận 0, không consume pickup.
- Ammo tự nhặt khi player overlap trigger và đủ điều kiện, không thêm phím Interact. Nếu vẫn overlap khi reserve có chỗ trở lại sau reload, thử nhận phần còn lại; không yêu cầu phải rời trigger rồi quay lại.
- Ammo pickup tồn tại **30 gameplay seconds**, thời gian đứng yên khi pause. Gun drop tồn tại đến khi nhặt hoặc run kết thúc.
- Icon/shape và label phân biệt ba loại ammo; không chỉ dựa vào màu. Hiện feedback ngắn về loại và số đạn thực nhận.

### 6.4 Đề xuất gun carriers

- **Rifle Carrier**: variant dễ nhận biết của Runner, xuất hiện một lần ở Wave 3, rơi Rifle 100% khi bị giết.
- **Shotgun Carrier**: variant dễ nhận biết của Tank, xuất hiện một lần ở Wave 6, rơi Shotgun 100% khi bị giết.
- Carrier không trở thành một loại AI thường thứ tư/thứ năm; chúng là encounter được đánh dấu của ba archetype chính.
- Carrier có thể rơi guaranteed gun và thực hiện một ammo roll thường độc lập. Gun vừa rơi nhưng chưa nhặt chưa được tính owned cho ammo roll của chính lần chết đó.
- Carrier đã chết không respawn lại do group/wave loop. Flag spawn chỉ chốt sau khi acquire, activate và spawn readiness thành công.
- Map test của B bỏ các static Rifle/Shotgun pickup khỏi tuyến chơi chính để carrier có vai trò mở khóa rõ ràng; giữ nguyên các asset/baseline để đối chiếu. Không xóa asset.
- Ammo crate đặt sẵn giữ chức năng cũ và không phải loại drop từ zombie. Ưu tiên tune vị trí/số lượng crate trước khi đề xuất thay luật refill.

### 6.5 Dynamic loot lifecycle

Không dùng nguyên behavior `WeaponPickup.RunReset -> RestoreForRun` cho gun rơi động: nó có thể bật lại loot đã nhặt trong run mới.

Giữ lifecycle restore cho static map pickups. Dynamic ammo/gun có mode lifecycle riêng: acquire inactive -> configure kind/amount/run identity -> activate -> collect/despawn. Khi release phải clear owner, collected flag, kind/amount và callbacks trước reuse.

Pool/root loot sống lâu hơn map; track toàn bộ dynamic drops để clear khi resolve, EndRun, Restart, Home hoặc setup thất bại. Acquire/configure/activate từng instance xong mới acquire instance kế tiếp; pool hiện tại chưa có reservation cho inactive instance.

## 7. Ba loại zombie và boss

### Đề xuất archetype để prototype

| Loại | Vai trò | HP / speed / damage khởi điểm |
|---|---|---|
| Walker | Áp lực số lượng, giữ baseline NormalZombie | 100 / 2 / 10 |
| Runner | Nhanh, ít máu, buộc vừa di chuyển vừa aim | 60 / 3 / 8 |
| Tank | Chậm, trâu, gây áp lực giữ khoảng cách | 300 / 1,2 / 20 |

Reuse NavMesh chase/melee/death flow thay vì tạo ba state-machine frameworks. Phân biệt silhouette, material, locomotion tempo và attack cadence; không chỉ đổi tên data. Scale/collider/NavMeshAgent và animation stride phải kiểm tra cùng nhau.

### Đề xuất boss Mutant Brute

- Một boss duy nhất ở Wave 10; dùng ZombieStats/death/kill pipeline hiện có và component AoE riêng, không copy toàn bộ ZombieController.
- Khởi điểm test: **HP 1200**, circle radius **3 m**, telegraph **1,2 s**, cooldown **6 s**, damage **25**.
- AoE là **ground stomp quanh boss**, tâm lấy từ vị trí boss trên ground lúc bắt đầu telegraph, không đặt tâm vào player. Telegraph đỏ có viền rõ và khớp phạm vi damage trên mặt phẳng XZ; tâm giữ nguyên suốt wind-up.
- Boss chase player khi ngoài phạm vi. Chỉ bắt đầu stomp khi cooldown sẵn sàng và player cách boss không quá **3 m theo XZ**; boss dừng agent và giữ nguyên vị trí trong **1,2 s wind-up**.
- Boss không dùng normal melee song song. Khi chờ cooldown, boss tiếp tục chase tới holding distance đề xuất **2,5 m**; sau mỗi lần stomp resolve (kể cả player né được), cooldown mới bắt đầu **6 s gameplay time**. Lần spawn đầu sẵn sàng stomp khi đã vào range.
- Đây là ground AoE bỏ qua cover trong vòng tròn; cách tránh là ra khỏi phạm vi, không dựa vào prop che chắn.
- Trong wind-up không đồng thời gây normal melee damage. Sau wind-up, nếu player vẫn ở trong vùng thì nhận đúng một lần damage.
- Boss death, pool release hoặc run end hủy telegraph/damage còn pending. Pause giữ thời gian còn lại; Resume không burst hoặc gây damage hai lần.
- HUD boss HP chỉ hiện khi boss active; bind HealthChanged và unbind/ẩn khi chết hoặc cleanup.

Các số trên là proposal. HP player hiện 9999; không tự ghi đè asset baseline. Khi test difficulty dùng bản sao Character test HP100 để thấy rõ né đòn và Lose; giá trị production phải được chốt sau chạy thử.

## 8. 10 waves giữ timer survival

Nguồn thời gian duy nhất: elapsed = SurvivalDuration - RemainingTime từ `GamePlayController`. Không thêm coroutine clock độc lập hoặc chờ giết sạch mới mở wave kế tiếp.

Đề xuất 9 wave đầu dài 15 giây, Wave 10 dành 45 giây cho boss:

| Wave | Bắt đầu | Nội dung chính |
|---|---:|---|
| 1 | 0 s | Walker, giới thiệu combat |
| 2 | 15 s | Tăng mật độ Walker |
| 3 | 30 s | Thêm Runner; queue Rifle Carrier một lần |
| 4 | 45 s | Walker/Runner tăng áp lực |
| 5 | 60 s | Thêm Tank |
| 6 | 75 s | Ba loại; queue Shotgun Carrier một lần |
| 7 | 90 s | Tăng composition/mật độ |
| 8 | 105 s | Ba loại phối hợp |
| 9 | 120 s | Đỉnh áp lực enemy thường |
| 10 | 135 s | Queue boss một lần; giảm normal spawn để đọc AoE |
| Kết thúc | 180 s | Resolve Win/Lose theo luật survival hiện tại |

Wave index theo timeline; group/quota chỉ quyết định composition bên trong phase, không đồng thời tự advance wave. Khi phase đổi, bỏ quota chưa spawn của phase cũ; không catch up thành burst. Zombie đang sống không tự biến mất khi qua wave.

Đề xuất giữ tổng alive cap **100**, giới hạn normal spawns **97** để dành 3 chỗ cho hai carrier và boss; active named encounters cũng tính trong tổng cap. Demo config cần cap ít nhất 4. Mỗi named encounter chỉ spawn thành công tối đa một lần/run; thiếu safe spawn thì giữ pending và retry, không force spawn trong player/prop.

Spawner tiếp tục dùng pool, NavMesh validation, safety radius 5 và death presentation hiện có. Timed mode cần opt-in trong level data, default mode của dữ liệu cũ vẫn là quota để tránh thay mọi level ngoài scope.

## 9. Map, camera và feedback

Giữ military/survival theme và MapLevel1. Tận dụng radio station, tents, tower, Hummer, tank, barriers/boxes/tires và cây hiện có.

- Tạo ba vùng dễ nhớ: sân giao tranh trung tâm, tuyến tiếp tế và vành đai nguy hiểm; vẫn là một arena liền mạch.
- Đảm bảo routes vòng lại được, không có ngõ cụt bị camera che; khu boss đủ khoảng trống để né circle 3m.
- Đặt props cao ở rìa/ngoài đường nhìn chính. Carrier có silhouette/dấu hiệu riêng nhưng không lẫn với ammo pickup.
- Giữ root/surface scale1. Bake lại NavMesh sau thay layout/obstacles; kiểm tra player spawn và 14 zombie spawn points có kết nối hợp lệ.
- So trực tiếp camera hiện tại khoảng30 độ với prototype40/50 độ; chỉ promote góc mới khi player, đạn, enemy approach và telegraph dễ đọc hơn. Không coi 50 độ là mục tiêu cao hơn feel chỉ vì rubric mẫu ghi số đó.
- Damage numbers dựa trên `ZombieStats.Damaged` sau accepted damage, dùng amount trong DamageInfo (có thể hiện incoming overkill, không hứa là HP thực trừ). Pool và billboard theo camera; không phát text cho hit bị từ chối.
- Giữ/tune muzzle, hit flash, explosion và death/dissolve; không tăng emission đồng loạt. Đo lại khi cap cao, corpse, drops và damage text cùng xuất hiện.

## 10. UI, audio và Top 5

Năm trải nghiệm UI của bản chuyển thể: **Welcome -> Home/chọn level -> HUD -> Pause/Settings -> Result + Top 5 LOCAL**. Đây là scope UI zombie, không phải tuyên bố đã có bảng chọn bí kíp hoặc character selection của rubric gốc.

- Welcome: title và nút bắt đầu chủ động, sau đó mới loading. Wire status/retry có sẵn trong code.
- Home: giữ chọn level/Start, Settings và status text có reference thật. Hai survivor không được thêm ngầm vào B.
- HUD: timer, kill count, wave1–10, gun/loaded/reserve, grenade, HP và boss HP khi cần. Ammo pickup không tạo thêm modal.
- Pause/Settings: timer/input/spawner/AoE/loot TTL dừng đồng bộ; UI animation dùng unscaled time. Continue không reset run, callback cũ không làm resume run đã kết thúc.
- Result: score/best của run vừa chơi và bảng **TOP 5 LOCAL — Level**; Home/Restart giữ flow hiện tại.

Top5 theo LevelId, dùng PlayerPrefs JSON wrapper/list với key mới `ZombieWar.Top5.v1.{LevelId}`. Lưu tối đa 5 run Win/Lose thật: kill giảm dần, tie giữ lượt hoàn thành trước đứng trước. Record có runId, levelId, kills, isWin và survivedSeconds; các field ngoài kills chỉ để hiển thị, không là tie-break ngầm.

Submit một lần ở ResolveRun/RecordRunResult, không submit từ Show popup. Quit/Home hoặc setup thất bại không ghi. Không tạo năm record giả từ best cũ, không seed điểm. Thiếu/hỏng riêng key Top5 thì hiển thị empty state và không xóa preference/best khác; lần submit hợp lệ kế tiếp mới ghi lại key bảng điểm. Gọi PlayerPrefs.Save sau submit.

Giữ key best hiện tại để không mất record cũ. BGM gameplay bắt đầu một lần khi setup thành công; Continue không phát lại track. BGM tiếp tục khi Pause, gameplay voices pause, UI click vẫn hoạt động; startup áp saved music/SFX preferences thay vì unmute vô điều kiện.

## 11. Ranh giới tích hợp dự kiến

Đây là bản đồ trách nhiệm phục vụ design; file/signature/steps chi tiết sẽ nằm trong implementation plan sau khi design được duyệt.

| Vùng source hiện có | Thay đổi dự kiến |
|---|---|
| `Player/PlayerController.cs` | Ownership query/receive reserve theo kind, giữ active weapon và controls |
| `Combat/WeaponController.cs` | Reserve room/add API không side-effect lên magazine/reload/projectile |
| `Combat/WeaponPickup.cs` | Phân biệt static map restore với dynamic pooled drop |
| `Enemies/ZombieScriptableObject.cs` | Loot settings và data variant riêng |
| `Enemies/ZombieSpawner.cs` | Timeline mode, wave event, one-shot encounters, giữ kill/pool pipeline |
| `Enemies/ZombieController.cs` | Hook boss AoE/control exclusivity và reset; không clone controller |
| `Core/LevelScriptableObject.cs` | Timed waves/named encounters opt-in và validation |
| `Core/GamePlayController.cs` | Single time authority, loot/boss/UI cleanup và submit Top5 |
| `UserProfile.cs` | Top5 JSON collection; giữ best/preferences cũ |
| `UI/LoadingController.cs`, `Core/MainStateManager.cs` | Welcome gate và loading/retry |
| `UI/Screen/UIHome.cs`, `UIInGame.cs`, `UI/Popup/UILevelComplete.cs` | Wiring và presentation mở rộng |
| `SoundManager.cs` | Apply saved preferences và gameplay BGM lifecycle |

Module mới chỉ cần responsibility cụ thể: scene-level loot drop controller, AmmoPickup, boss AoE controller và pooled damage-number presenter/view. Dùng pattern đơn giản hiện tại, chưa cần generic ability framework, loot service/repository hoặc backend.

## 12. Thứ tự thực hiện sau khi duyệt design

1. **Baseline/test scene:** xác minh compile/import, input, pickup tags, UI references; tạo bản sao scene/map/level test, giữ baseline để so sánh. Không xóa asset/dirty state.
2. **Ammo/gun loot:** ownership filters, reserve API, carrier rewards và pooling/cleanup; test bằng parameter ép roll trước, sau đó test xác suất tự nhiên.
3. **Map/feedback:** routes, camera comparison, bake NavMesh, carrier/pickup readability, damage numbers và VFX/audio.
4. **Enemy variety/waves:** Walker/Runner/Tank, timeline1–10, named encounter slots và HUD wave.
5. **Boss:** telegraph/attack/HP và đầy đủ pause/reset/death behavior.
6. **UI/Top5/audio:** Welcome, wiring, result board và persistence qua relaunch.
7. **Balance/presentation acceptance:** chạy đủ180s, visual review, regression combat, profile high-load và build đúng target; chỉ promote bản test khi đạt.

Không ước lượng điểm10/10 hoặc thời gian hoàn thành trước khi có Play Mode/build baseline. Mỗi giai đoạn phải tạo bản chơi được và có evidence riêng; không gọi static checks là runtime pass.

## 13. Acceptance cần chứng minh khi triển khai

- Chỉ sở hữu Pistol: không drop/collect Rifle hoặc Shotgun ammo. Sở hữu Rifle đang holster: Rifle ammo vẫn eligible và nhận vào đúng instance.
- Roll thành công với inventory/full reserve không hợp lệ: không spawn/reroll. Mở thêm gun không tự nhân số rolls.
- Nhặt ammo giữa reload không đổi magazine, reload progress, active weapon hoặc bullet đang bay; packet dư giữ remainder, full reserve không consume pickup.
- Một enemy chết do nhiều pellet chỉ có một kill/roll/drop set; hai enemy chết cùng frame nhận hai pool instance riêng.
- Carrier chưa nhặt gun mới không mở ammo type đó trong cùng death callback. Carrier/gun reward một lần, không lặp theo group quota.
- Dynamic drops không hồi sinh hoặc giữ subscriber/kind/amount của run cũ sau Restart/Home/pool reuse. Static map pickups vẫn theo lifecycle đã chọn.
- Wave3/6/10 queue đúng thời gian; cap đầy hoặc thiếu safe spawn không duplicate/force spawn. Hết180s không còn damage/spawn sau resolve.
- Boss telegraph pause/resume đúng thời gian còn lại, đúng radius, damage một lần; boss chết/Restart giữa wind-up không gây delayed damage.
- Boss còn sống lúc180s không đổi luật Win; boss chết sớm không Win sớm. Score vẫn kill count.
- Chạy đúng năm UI experiences, không skip Welcome, không stuck timeScale0 sau Home/Restart. BGM/preferences và UI click đúng policy.
- Top5 có test0/1/5/6+records, tie, score0, JSON hỏng, popup show lại và relaunch; không mất best/preferences khác.
- Visual proof: move+fire/reload/IK, nhận diện ba zombie/carrier, routes/occlusion, death/dissolve reuse, cảnh đông enemy+text+loot và boss AoE.

## 14. Rủi ro, side-effect và giới hạn

- **Thông số chưa có runtime proof:** drop25%, packet12/12/3, TTL30s, reserve cap, carrier wave3/6, schedule15/45s và boss tuning đã được duyệt làm khởi điểm test, chưa phải kết luận balance cuối.
- **Rubric không khớp tuyệt đối:** không EXP/dash/ba support skills/hai selectable characters. Không tự quy loot hoặc Pause thành các mục tương đương để hứa điểm tối đa.
- **Baseline cần xác minh:** asmref tên `ZombieWar.PlayerCore` chưa thấy definition trong source; pickup custom tags và UI null references còn cần xử lý/kiểm chứng. Chưa recompile hoặc chạy game trong đợt design này.
- **Ammo economy:** Pistol baseline cần khoảng3hit hạ NormalZombie; miss rate, gun mix, packet sizes và crate có thể làm run thiếu hoặc dư đạn. Phải test cả roll xấu lẫn roll tốt, không chỉ kỳ vọng trung bình.
- **Reserve cap là policy mới:** tránh nhầm MagazineMaximum vốn chỉ mô tả starting magazine equivalents thành cap có sẵn. Partial packet và holstered receive cần test riêng.
- **Map/asset:** model, clips và WFX có thể tái sử dụng nhưng không chứng minh URP rendering hoặc license/free provenance. Không import asset mới trong bước design.
- **Performance:** alive cap100 chưa tính corpses/loot/text; cần profiling thực tế sau prototype, không đánh giá qua số script hoặc object pooling có tồn tại.
- **Tài liệu/Git:** checkout không có Git metadata; `.gitignore` bỏ qua `/docs`, nên file design này không tự được track. Không đổi ignore rule hoặc tạo commit trong bước này.
