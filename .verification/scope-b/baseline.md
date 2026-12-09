# Scope B Task 1 baseline

- Source snapshot and SHA256 manifest: `.superpowers/sdd/2026-11-17-zombie-shooter-scope-b/baseline/` and `baseline-manifest.json` (1499 files, 410796529 bytes, supplied by controller). All pre-existing asset meta GUIDs: `baseline-guids.tsv`.
- No `.git` metadata; no meaningful Git dirty state or commit is available. Existing snapshot is preserved.
- Unity live instance: F:/3D_TopDownShooter, 6000.6.0f1, idle, scene GameplayZombie open and clean.
- Enabled build scenes in order: LoadScene, GameplayZombie.
- Console before changes: no errors, one MCP Windows signature certificate-collection warning, one Unity AI NoSubscription log. Console not cleared.
- 68 C# scripts under Assets/ZombieWar/Scripts; Effects asmref references ZombieWar.PlayerCore. Utils editor drawer is already guarded by UNITY_EDITOR.
