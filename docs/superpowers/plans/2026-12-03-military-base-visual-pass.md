# Military Base Visual Pass Implementation Plan

> **For agentic workers:** Use superpowers:subagent-driven-development with independent review for each task. Check off steps as they are verified.

**Goal** — Polish the existing military base with an editable ProBuilder kit and terrain treatment that make the player, zombie silhouettes and combat telegraphs easier to read.

**Architecture** — Stage a prefab variant of the map used by `level_01`. Keep its existing navigable layout and build dressing that can be moved independently. Promote the verified dressing to the existing gameplay map GUID.

**Tech stack** — Unity 6000.6.0f1, ProBuilder 6.1.4, Unity Terrain, AI Navigation, Unity Test Framework.

**Spec** — Section 9 of [Scope B](../specs/2026-11-17-zombie-shooter-scope-b-design.md). Use the approved three areas of the arena and the tested 40° gameplay camera.

## Map and visual targets

- In the current workspace `GameplayZombie` uses `MapLevel1` as the Home backdrop. `LevelData.asset` uses `ScopeBMap` for the playable map. Prototype from `Assets/ZombieWar/Prefabs/Map/LevelMap/ScopeBTest/ScopeBMap.prefab`, which has the tested route, NavMesh and spawn roster.
- Give the central fight space a quieter, matte patch of packed ground around the player spawn at approximately world X255/Z240. Keep an open 6 m diameter around the stomp center. Fit the edge of the ground treatment to the existing arena, and use sparse, worn markings that stay readable at FOV 5°.
- Let the tents and west supply lane guide the eye to the refill point. Use the existing tank, radio, Hummer and tower as peripheral landmarks. Use low-profile ProBuilder shapes for the sample dressing. Keep tall props out of the foreground path in the camera comparison.
- Use current materials or local variations. Preserve physics collider coverage, authored spawn markers, crate interaction, root/surface scale 1 and existing NavMesh inputs. If changing terrain paint or foliage, duplicate TerrainData inside the prototype first and compare its heightfield and tree collision data against baseline.

### Task 1 · Editable prototype and same-camera comparison

**Outputs** — `Assets/ZombieWar/Prefabs/Tests/Maps/MilitaryBasePolish.prefab` variant and `Assets/ZombieWar/Prefabs/Map/Dressing/MilitaryBaseDressing.prefab` containing the editable sample geometry. Store any prototype terrain data with its test assets. Keep a versioned screenshot pair and a short report under `.verification/map-visual-pass/`.

- [x] Record the source map GUID and baseline references, coordinates, NavMesh inputs, collider count and spawn hierarchy. Render the stock map from the actual gameplay lens at center, west exit and supply turn using a disposable scene or the ScopeB test fixture.
- [x] Add an Edit Mode asset test for a working variant, visible ProBuilder dressing, no extra colliders in the dressing, the same NavMeshData and world positions of all 14 zombie markers. Verify the failed baseline before adding the assets.
- [x] Build and tune ProBuilder geometry in the prototype. Start with a subdued central hardstand edge, sparse site stripes, and a low supply-lane marker. Look for z-fighting, saturated repeats, and false cues around crates and enemy paths in the comparison.
- [x] Run the new test and existing map tests. Capture matched before/after camera poses with player and zombie models. Review the visual and gameplay evidence with an independent subagent before integration. See the [Task 1 report](../../../.verification/map-visual-pass/task1-report.md).

### Task 2 · Production integration and map smoke

**Outputs** — Scoped visual overrides on the runtime map and native verification report.

- [ ] Transfer the accepted dressing and any accepted local terrain visual references into the active gameplay map. Verify its existing meta GUID and all nonvisual overrides against baseline. Keep any independent Home backdrop edits in their current working-tree state.
- [ ] Load `GameplayZombie` via Home → Start. Check that restart/quit manages the active map correctly, all 14 spawns reach the player and both exits and the supply point remain usable. Exercise a boss windup and dodge at the gameplay zoom.
- [ ] Run Edit Mode and Play Mode against the final working-tree source and inspect the result XML. Capture the final Game view and request independent review before handing off to UI.
