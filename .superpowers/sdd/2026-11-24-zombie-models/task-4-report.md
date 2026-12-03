# Task 4 — Six prototype visuals in ScopeBTest

## Native Play Mode

Unity 6000.6.0f1 ran the two tests in ZombieModelLifecycleTests in the isolated .zmodelqa project on December 3. The final XML records 2 passed, 0 failed, 0 skipped, duration 20.745 seconds, 02:43:21–02:43:42 UTC. The capture restored the Editor options to enabled, flags 3.

The host request at .zmodelqa/Library/ZombieModels.request contained four lines:

```text
test
PlayMode
task4-gameplay-verified.txt
ZombieModelLifecycleTests
```

Evidence is in .verification/zombie-models/task4-gameplay-verified.xml and its companion .txt. The discovery tree contains 116 cases across the assembly. The XML test-run element and named test cases give the executed count of two.

- The fixture loads ScopeBTest. It installs a transient clone of ScopeBLevel before starting the run. The first wave cycles Walker, Runner and Tank once each. All wave groups and each of the three named encounters point to the six test prefabs. The real spawner supplies the instances.
- The lifecycle test checks mesh identity, renderer linkage across flash, dissolve and skinned particle shape, full material-slot flash, actual death, emission and release. A second run through the same spawner reacquires all six original instances with their full health, mesh, material slots and enabled renderer. Dissolve is idle and the particle count is zero. Final XML records the six runtime entity IDs and a peak of 295 live particles for each.
- The encounter test observes a Walker moving at least 0.5 world units, matches each new active pickup to its carrier's guaranteed weapon, waits for each corpse to return to its pool, then verifies the drop remains active. The Boss starts its own stomp, finishes the windup and damages the player.
- The authored ScopeBLevel.asset matches HEAD and its SHA-256 is DFB83BE489EBA30F2136EFE4B3EA563F42767CC558662B6720EC8B503395762A. Main and QA matched on 23 files covering prototype prefabs, baked outputs, their metadata, the lifecycle test and the level. All seven copied PNGs matched their QA originals by SHA-256.

## Visual inspection

Seven timestamped PNGs are in .verification/zombie-models/task4-gameplay/. The live gameplay camera rendered at its native 640 × 480 batch Game view size, with its own transform, lens and lighting. These are camera-color frames; screen-space overlay UI is outside the batch camera render. The test also checks every baked vertex stays within the viewport with a 1.5% border in both lineup views.

- Front and back show Walker and Runner at left. Runner is shorter and narrower, and its elbows stay closer to its torso. This pair has the smallest silhouette difference, especially in the stationary front view.
- Tank's two shoulder plates and flatter armored back separate it from the taller pale Boss with the large asymmetric shoulder and forearm. Both outlines are clear of the player and foreground tree in the selected lineup.
- RifleCarrier shows a narrow body and a diagonal barrel breaking above the shoulder. ShotgunCarrier has wide shoulders and a horizontal gun across the back. Both weapon drops are visible on the grass after the respective corpse disappears.
- Walker changes position and turns toward the player. The red stomp disk appears, then clears as the player flashes on impact.
- The first gameplay capture clipped the Boss at the right edge. Subsequent viewport-checked layouts caught clipping, and visual inspection rejected a frame with foreground foliage covering the Boss. The final staggered positions preserve camera zoom and asset scale. No prefab, mesh, runtime script or level asset needed changes for these findings.

## Scope

This verifies the six test prefabs in the Unity test scene. The current production integration, full suites and standalone build belong to Task 5. Human recognition speed in a moving crowd and physical-device performance were not measured.
