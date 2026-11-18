# Scope B implementation progress

Plan: [Implementation plan](../../docs/superpowers/plans/2026-11-17-zombie-shooter-scope-b.md)

Detailed recovery ledger: `.superpowers/sdd/2026-11-17-zombie-shooter-scope-b/progress.md`.

## Current state

- User approved the design and selected a fresh subagent per task.
- Tasks1/2 passed independent spec/quality review. Task3 dynamic loot is next with a fresh subagent.
- Complete initial Assets/Packages/ProjectSettings snapshot: 1499 files, 410796529 bytes.
- No Git metadata exists; snapshots/manifests and no-index diffs replace commit/worktree bookkeeping.
- Runtime assembly is restored; audits found zero missing scripts in 94 project prefabs and the production scene. Full PlayMode passed 9/9 against the hardened fixture; final Settings case passed1/1 and output-preservation guard regressions4/4. Independent review accepted Task1 after the fix.
- Reusable test capture rejects dirty scenes and existing text/XML outputs. A Test Framework1.8.0 cache defect under disabled Domain Reload was diagnosed from source/logs; per-run Domain Reload now produces real cases and restores exact memory/disk settings. Earlier PlayerPrefs isolation and native Editor crash limitations remain recorded in the detailed ledger and Task1 report.

| Task | Status |
|---|---|
| 1 Baseline/test scene | Complete; deferred Animator warning |
| 2 Reserve API | Complete; ammo4/4, baseline9/9 |
| 3 Dynamic loot | Pending |
| 4 Map/camera | Pending |
| 5 Damage feedback | Pending |
| 6 Variants/waves/carriers | Pending |
| 7 Boss | Pending |
| 8 Welcome/settings/audio | Pending |
| 9 Top5 LOCAL | Pending |
| 10 Promotion/build acceptance | Pending |

## Evidence boundary

Source audits, compilation, automated Play Mode tests, visual review and native-build proof are recorded separately. Task1 has Editor/test/capture evidence; physical devices, other aspect ratios and native build remain unverified. Deferred warning and historical-state gaps are documented in the detailed ledger.
