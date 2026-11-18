Review only Task 2 of the approved Scope B implementation. This checkout has no Git metadata; the recorded Task2 pre-state source snapshot is BASE and the package's after-manifest is HEAD. Do not run git commands.

Read the reviewer rules at C:/Users/kiend/.codex/plugins/cache/claude-plugins-official/superpowers/7.0.2/skills/subagent-driven-development/task-reviewer-prompt.md and apply both spec-compliance and code-quality gates.

Inputs, relative to F:/3D_TopDownShooter:
- Requirements: .superpowers/sdd/2026-11-17-zombie-shooter-scope-b/task-02-brief.md (read first).
- Implementer report: .superpowers/sdd/2026-11-17-zombie-shooter-scope-b/task-02-report.md.
- Diff: .superpowers/sdd/2026-11-17-zombie-shooter-scope-b/task-02-review-package-r0.md. Read once, in bounded chunks if needed; context hunks are the changed files. Only inspect outside the diff for one concrete named risk per focused check; record each such check. Do not crawl the codebase or reread complete changed files unless a required function is cut off.

You are read-only for source, assets, Unity state, settings, logs and Git. Do not run Unity tests or rerun already evidenced checks just to confirm the report; recommend a focused test only for a concrete new doubt. Never dispatch subagents. The only permitted write is your review artifact: .superpowers/sdd/2026-11-17-zombie-shooter-scope-b/task-02-review.md.

Binding global constraints (verbatim from the task brief):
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

Return both spec-compliance and task-quality verdicts, strengths, Critical/Important/Minor findings with file:line evidence, and Cannot-verify items where applicable. Use the template's calibration. Write full review to the artifact and return the concise verdict/findings; do not provide a generic summary or implementation changes.
