# Military base prototype verification

## Prototype

`MilitaryBasePolish.prefab` is a variant of the playable `ScopeBMap`. Its single nested `MilitaryBaseDressing` prefab groups six editable ProBuilder meshes into central ground, west track, supply turn and three sets of painted markings. Four matte materials use one low-contrast, repeatable aggregate texture. The west junction uses world-aligned UVs and 26 mm between overlapping ground layers. The review caught an initial grass seam at that junction. The final captures show the revised join and shorter supply marking.

The stock map has 120 colliders, 14 zombie spawn markers, and baked navigation collected from child physics colliders. The prototype test checks both terrain references, root and surface scale, the baked NavMeshData and the player and zombie marker poses. The baseline records the source GUIDs, exact positions and crate locations. [Baseline map](task1-baseline-map.txt)

## Unity results

| Check | Result | Evidence |
| --- | --- | --- |
| Edit Mode before prototype creation | 1 expected failure for the missing variant | [RED](task1-red.xml) |
| Final Edit Mode asset check | 1 passed | [Final asset test](task1-green-final.xml) |
| Matched Play Mode camera | 2 passed, six rendered PNGs | [Camera results](task1-camera-final.xml) |
| Existing map Play Mode tests against variant | 10 passed using a temporary copy of the selected level in memory | [Route results](task1-variant-routes.xml) |

All 14 NavMesh probes arrived. Both combat exits had complete paths. Keyboard input walked west and reached the supply turn. A real player collision refilled the pistol at the reachable crate near (245.48, 0, 250.45).

Unity’s open Editor ran the tests after the QA clone stopped at licensing initialization. The current authoring scene was clean and restored after the disposable test scenes. The temporary camera and route fixture scripts were moved outside Assets after capture. The prior full suites executed 56 Edit Mode and 114 Play Mode tests. This prototype adds one durable Edit Mode test.

## Matched gameplay views

The images use the gameplay camera at 40° pitch, 0.27° roll and 5° vertical FOV. Each pair matches position, rotation and FOV at the logged precision. The 1600 × 900 render includes the player, Walker and Tank at the same positions in both versions.

| View | Stock | Prototype |
| --- | --- | --- |
| Combat center | [Stock](task1-before-center.png) | [Prototype](task1-after-center.png) |
| West exit | [Stock](task1-before-west-exit.png) | [Prototype](task1-after-west-exit.png) |
| Supply turn | [Stock](task1-before-supply-turn.png) | [Prototype](task1-after-supply-turn.png) |

The central aggregate separates outfits and silhouettes from the ground. The side views retain the tents and obstacles as landmarks while the low markings follow the play-tested route. The existing foreground pine still occludes some ground south of the combat center and carries collision. The production smoke includes actual boss telegraph visibility.
