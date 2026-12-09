# Scope B acceptance evidence

Status: not yet executed. Each row needs source snapshot plus test/runtime artifact; source-only checks do not close visual/build cases.

| Case | Requirement | Status | Evidence |
|---|---|---|---|
| A01 | Chỉ sở hữu Pistol: không drop/collect Rifle hoặc Shotgun ammo. Sở hữu Rifle đang holster: Rifle ammo vẫn eligible và nhận vào đúng instance. | pending | - |
| A02 | Roll thành công với inventory/full reserve không hợp lệ: không spawn/reroll. Mở thêm gun không tự nhân số rolls. | pending | - |
| A03 | Nhặt ammo giữa reload không đổi magazine, reload progress, active weapon hoặc bullet đang bay; packet dư giữ remainder, full reserve không consume pickup. | pending | - |
| A04 | Một enemy chết do nhiều pellet chỉ có một kill/roll/drop set; hai enemy chết cùng frame nhận hai pool instance riêng. | pending | - |
| A05 | Carrier chưa nhặt gun mới không mở ammo type đó trong cùng death callback. Carrier/gun reward một lần, không lặp theo group quota. | pending | - |
| A06 | Dynamic drops không hồi sinh hoặc giữ subscriber/kind/amount của run cũ sau Restart/Home/pool reuse. Static map pickups vẫn theo lifecycle đã chọn. | pending | - |
| A07 | Wave3/6/10 queue đúng thời gian; cap đầy hoặc thiếu safe spawn không duplicate/force spawn. Hết180s không còn damage/spawn sau resolve. | pending | - |
| A08 | Boss telegraph pause/resume đúng thời gian còn lại, đúng radius, damage một lần; boss chết/Restart giữa wind-up không gây delayed damage. | pending | - |
| A09 | Boss còn sống lúc180s không đổi luật Win; boss chết sớm không Win sớm. Score vẫn kill count. | pending | - |
| A10 | Chạy đúng năm UI experiences, không skip Welcome, không stuck timeScale0 sau Home/Restart. BGM/preferences và UI click đúng policy. | pending | - |
| A11 | Top5 có test0/1/5/6+records, tie, score0, JSON hỏng, popup show lại và relaunch; không mất best/preferences khác. | pending | - |
| A12 | Visual proof: move+fire/reload/IK, nhận diện ba zombie/carrier, routes/occlusion, death/dissolve reuse, cảnh đông enemy+text+loot và boss AoE. | pending | - |
