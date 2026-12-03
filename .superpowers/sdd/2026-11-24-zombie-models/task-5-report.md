# Task 5 · Production zombie visuals

## Integration

Walker keeps its original body and animation. Runner and RifleCarrier use the approved Runner controller. Tank, RifleCarrier, ShotgunCarrier and BossBrute use the four approved baked meshes. The five affected test prefabs inherit those overrides from their production parents. The comparison against the recorded prefab baseline confirmed the same GUIDs and gameplay configuration.

| Production prefab | GUID before and after |
| --- | --- |
| Walker | `bd373850fe1b463fb2c0e3009d0a2afb` |
| Runner | `6267c9f175e243a1a2d5b2aa951ad6b9` |
| Tank | `b9e33941b684461589124a8df4fb6270` |
| RifleCarrier | `4850146f411446e0a274a5dc06fe3edd` |
| ShotgunCarrier | `d6432bbeaab740bea4bd16ad770d4e84` |
| BossBrute | `02c75f35f85b499ab0566d6c804acf41` |

Commit `de960859` promotes the visuals. Commit `68e8241a` enables dissolve particles across all submeshes of the original skinned renderer, including the Tank armor and carrier weapons. The isolated old quota fixture in `5768c0b4` verifies legacy serialization independently of `level_01`'s timed waves.

Unity 6000.6.0f1 force-reimported 20 baked mesh, authoring, production and prototype assets in `.zmodelqa`. The isolated editor reopened after reimport. The final run used the working-tree `GameplayZombie` and `LoadScene`, scene NavMesh, `LevelData`, map prefabs and settings. The current `level_01` selects `ScopeBMap` and displays `MapLevel1` as the Home backdrop. The main editor stayed open.

## Production camera

The test loaded the production `GameplayZombie` scene, invoked the active Start button in Home and waited for the first Walker. It advanced the gameplay clock while the stock scheduler and pool spawned all six variants. It then checked the production pool key, mesh, materials, 62 bones on each model and the controller of Runner and RifleCarrier.

The two 1920 × 1080 PNGs use the production camera's 5° FOV. The test positions living, production-spawned zombies on the NavMesh and aligns their facing for the front and back comparison. The camera output shows the six silhouettes and the carriers' weapons. Scene UI is outside these camera frames.

- [Production front](../../../.verification/zombie-models/task5-production-front.png)
- [Production back](../../../.verification/zombie-models/task5-production-back.png)
- [QA replay fixture](../../../.verification/zombie-models/ZombieModelProductionTests.cs)

For replay, copy the fixture into `Assets/Tests/PlayMode/` in the isolated working-tree clone and run `ZombieModelProductionTests.HomeStart_ProductionSpawnerUsesApprovedVisuals`. The test restores the production leaderboard and best-score keys. It writes captures inside the clone's `.verification/zombie-models/` directory.

## Verification

| Run | Result | Artifact |
| --- | --- | --- |
| Full Edit Mode | 56/56 passed, zero skipped | [XML](../../../.verification/zombie-models/task5-edit-final.xml) |
| Full Play Mode, Game view | 114/114 passed, zero skipped | [XML](../../../.verification/zombie-models/task5-play-final.xml) |
| Pre-promotion Home → Start | Runner controller assertion reproduced the old visual | [XML](../../../.verification/zombie-models/task5-production-red.xml) |
| Production Home → Start | 1/1 passed, six variants recorded in `ZombieModelProductionTests` | [Full Play Mode XML](../../../.verification/zombie-models/task5-play-final.xml) |
| Dissolve regression | Tank reproduced the material-slot restriction, then 1/1 passed after reimport | [Red XML](../../../.verification/zombie-models/task5-dissolve-red.xml), [green XML](../../../.verification/zombie-models/task5-dissolve-green.xml) |

The full runs include `WaveConfigurationTests`, `ZombieModelAssetTests`, `BossStompTests` and `ZombieModelLifecycleTests`. They also include the pre-existing working-tree `DissolveSurfaceTests` and `ProductionPromotionTests` files and the camera fixture installed in QA. The real-clock simulation reached all ten waves and won at 180.00 seconds, with BossBrute ready at 135.04 seconds and a peak of 98 living enemies. [Wave telemetry](../../../.verification/zombie-models/task5-live-wave-timeline.txt)

The first Play Mode attempt stalled at `WaitForEndOfFrame` during the muzzle capture in batch mode. The Game view probe advanced through all seven damage captures. The final full Play Mode run completed with the original Enter Play Mode settings restored. [Partial batch log](../../../.verification/zombie-models/task5-play-full.txt), [Game view probe](../../../.verification/zombie-models/task5-gameview-probe.xml), [Final Play Mode log](../../../.verification/zombie-models/task5-play-final.txt)
