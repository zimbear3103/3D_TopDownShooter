# SDD ledger — plan: docs/superpowers/plans/2026-11-24-zombie-models.md

Baseline fcdb5261925aaa505a82c83c8581898f65c8d020. Design docs/superpowers/specs/2026-11-24-zombie-models-design.md. User selected per-task independent review.

| Tasks | Shared files, interfaces and requirement check |
|---|---|
| 1 | Geometry, bind pose and rebake assertions agree with the Tank deliverable. |
| 2 | Preserve base mesh, author two distinct carriers, test both. |
| 3 | New full body and retained skeleton require a reproducible authoring weight map. |
| 4 | Runtime test level clone, including named encounters, isolates prototype data. |
| 5 | Promote visual overrides only after runtime capture and review. |
| 1–2 | Same TankArmor and baker, additive prefab/test changes. |
| 1–3 | Baker needs replacement-body mode. Delegate boss-specific weighting to task 3. |
| 1–4, 2–4, 3–4 | Six test variants feed the same spawn flow. |
| 1–5, 2–5, 3–5 | Production GUIDs remain stable during mesh override transfer. |
| 2–3 | Shared edit test class grows sequentially. |
| 4–5 | Runtime fixtures exercise prototypes; integration also exercises production entry. |

Ruling: Use the current feature checkout and isolated prototype assets. Its uncommitted package and prefab updates are needed, and the open Editor must be preserved. Only task-specific files enter commits.
Ruling: Verify all meaningful steps through Unity. Compare captures at in-game zoom and keep source/edit/play results separate.

- [x] Task 1 Walker/Tank. Base fcdb5261.
- [x] Task 2 Runner and carriers.
- [x] Task 3 Boss.
- [x] Task 4 Gameplay lifecycle and lineup.
- [x] Task 5 Integration and reimport.

Task 1 implementer: /root/tank. Primary Editor on LoadScene reported not responding and Unity CLI timed out. Ruling: use a separate current-source Unity checkout at .zmodelqa for import, tests and captures. Baseline copy contains Assets, Packages and ProjectSettings from the working tree. Never stage this duplicate project. Verify generated assets, meta IDs and test source match on handback.
Task 1 review in progress. Implementation 7eb1400b. Focused 1/1, full EditMode 51/52; same legacy wave failure is recorded in .verification/scope-b/task10-edit-final.xml from November 22. Four Editor preview images, gameplay proof scheduled in task 4. Reviewer /root/review_tank.

Task 1: complete (commits fcdb5261..7eb1400b, review clean). Reviewer verified four preview PNGs, UV/skin evidence and scope. Minor test improvement for Task 2: alter an authoring transform between rebakes and check resulting geometry after reimport.
Task 2 base 7eb1400b. Isolated QA Editor restarted on Nov 26.
Task 4 recon: ScopeBTestFixture creates System, disables MainStateManager. Clone LevelManager.Instance.SelectedLevel, wire m_levels on the scene instance. Group m_zombiePrefab expects GameObject; named m_prefab expects ZombieController. Call TryStartLevel and OnUpdate explicitly, yield between named encounters and retain clone across restarts for pool identity checks. Use existing DissolveSurfaceTests and WaveScheduleTests capture examples. Gameplay camera uses 5-degree perspective.

Task 2 Nov 27 resume: two carrier RED cases confirmed, initial asset suite 3/3. Native PlayMode capture of run and melee completed 1/1 before interruption. Pose telemetry prompted correcting the Runner forward lean; final run, publication and independent review outstanding. QA clone PID must be revalidated before use.

Task 3 rig recon: single public Bake method (tests reflect it by name), original 62 bindposes. In renderer bind space -X is anatomical left, +Z front, hips Y=.931. Left arm/elbow/wrist pivots (-.177,1.513,-.079), (-.463,1.527,-.117), (-.703,1.553,-.001). Read original inverse bindposes for precise positions. Boss already scales visual (1.95,1.32,1.5). For multiweight geometry use bind-space transform once; distribute same weights for coincident hard-edge vertices. Sample posed bounds in rootBone space.
Task 2 review started: 7eb1400b..29a309a5. Three prefab variants and evidence are in main project. Final isolated PlayMode sample 1/1; EditMode focused 4/4 and full 54/55 with legacy wave failure. Reviewer /root/review_carriers.

Task 2: complete (commits 7eb1400b..29a309a5, review clean). Independent reviewer approved spec and quality. Native camera pose sampling and live combat remain distinct. Minor serializer whitespace, pose CSV covers Walker/Runner; the RifleCarrier shared override was also inspected visually.
Task 3 base 29a309a5. Implementer /root/brute.
Dec 1 resume. Verified Task 3 RED: BossBrute_NewBody_UsesOriginalRigAndValidWeights failed on missing boss mesh (1 case). QA clone restarted. Integration recon: stage main to QA for final smoke (never reverse), including GameplayZombie.unity, its main-only NavMesh-MapLevel1 1.asset plus meta, LoadScene.unity, 51 changed Prefabs/Map assets covering Vehicles, Decorations, Buildings and LevelMap/NavMesh. Check fresh hashes when doing Task 5. Keep six production variant meta GUIDs, stats/collider/NavMesh overrides, animator reference scale, target renderer 3778142668883967534 and boss AoE unchanged. Boot -> Home play -> TryStartGameplay -> TryStartLevel -> LevelData level_01; carriers wave 3/6, boss wave 10.
Dec 2 Task 3 reviewed range 29a309a5..29bfeaf3 sent to /root/review_brute. Full EditMode 55/56 (known wave), task3-pivot-motion.xml 1/1, 36 samples within bounds. 26 PB parts, persisted authoring, final SHA 9BCCF0460B87A445DD2328627C340A5F49FF583CABE988977F248842FF20565B. Clone host PID 6404. Foot position relative to actor root was measured; terrain clearance not measured.
Task 3 initial review: mesh/rig/bake accepted, Important foot-contact proof outstanding. Fix round 1 dispatched on 29bfeaf3: measure support of each foot against scene ground, both clearance and penetration. Task 3: minor (deferred): exercise overwrite of same existing scratch boss mesh and compare persisted UV/weights after reimport; final review to triage.

Task 3: fix round 1/5 (1 addressed, 0 open — per-foot rendered terrain measurement, 29bfeaf3..5a57ecd3). Task 3: complete (commits 29a309a5..5a57ecd3, review clean). Reviewer recounted 16 left / 109 right support observations across 288 frames; flat chase segment only.
Task 4 base 5a57ecd3. Implementer /root/lifecycle.
Task 4 review complete. Range 5a57ecd3..44966421. Independent reviewer inspected all seven native camera captures and verified two Play Mode cases covering six live instances, both drops and the stomp. Walker and Runner are the closest pair in a stationary lineup. Minor follow-up: give the stomp resolve its own timeout and explicitly check windup ended.
Task 5 implementation started from 44966421. Production visual integration and native acceptance are owned by /root/promotion. QA clone has one writer.
Task 5 fixture ruling: production level_01 must remain SurvivalTimeline. Two existing legacy-mode tests mistakenly point to that live asset. If confirming this exact baseline during Task 5 full verification, give the legacy tests their original serialized quota fixture (git show e36549f7:Assets/ZombieWar/ScriptableObjects/LevelData.asset; fresh test-only GUID, missing m_waveProgression as in real old data) in EditMode/WaveConfigurationTests.cs and PlayMode/WaveScheduleTests.cs. Preserve all assertions and leave functional game/wave data alone. This verifies both supported contracts.
Dec 3 resume. Task 4 timeout improvement d101552f. Boss overwrite/reimport regression 67785a5f. Legacy fixture 5768c0b4, verified byte-for-byte against historical blob and two path-only test edits.
Task 5 production transfer de960859. Transferred exactly 27 visual overrides onto five production variants and removed those same overrides from their test variants. Matched component fileIDs against the NormalZombie prefab and original instance IDs. All six production GUIDs match production-before.json, nonvisual override blocks and hierarchy are byte-identical, and Walker is byte-identical. Scoped Git whitespace check passed. Independent reviewer /root/review_promotion. /root/resume_promotion owns QA clone and native acceptance. Static comparison does not establish Unity override resolution.
Production integration review: RED 1/1 expected old Runner controller from a live Home-to-Start run. After synchronously reimporting 20 assets and reopening the isolated Editor, GREEN 1/1 identified all six runtime pool prefab GUIDs, expected mesh/Animator, 62 bones and all material slots. Full Edit Mode before FX follow-up 56/56. Framed native camera images clearly show all six production-spawned actors; the QA script stages the actors for the two comparison views.
Final review of fcdb5261..de960859 found that the skinned dissolve particle shape restricted emission to submesh 0. Tank, RifleCarrier and ShotgunCarrier have visible equipment in submesh 1. Add a Play Mode regression, turn off the material index filter on the existing forward dissolve shape, and reverify. Retain the production timeline/map from the tested working tree. A clean checkout at the modeling checkpoint alone uses the older quota schedule and cannot reproduce the six-variant production smoke.
The pre-fix batch Play Mode suite stopped at DamagePresentationTests.Feedback_AtFortyDegrees_CapturesLiveCombatAndAmmo after the muzzle capture reached WaitForEndOfFrame. It did not produce a completed XML. Reopen only the isolated QA project as an interactive Editor, activate its Game view and retry against the exact source.
Final review fix wave de960859..68e8241a approved. Confirmed native Tank RED and all-six GREEN (1/1, 288 peak particles each with pool reuse). Scoped change adopts the existing forward skinned renderer binding and disables the index filter. Reverse particles and all other prefab fields are outside the change. The independent Game view probe passed 1/1 and rendered all seven frames. Full Edit Mode after fix 56/56. Full interactive Play Mode dispatched.
Task 5: complete. Final Edit Mode 56/56 and interactive Play Mode 114/114, zero failures and zero skips. Independently reviewed scoped transfer and both native results, including four production tests, production-spawner smoke, all six visual lifecycles and a 180-second prototype wave run. Final camera pair at 1920x1080, FOV 5 degrees, shows each production-spawned actor in both staged lineup views. Verified checkout includes existing Scope B level and map dependencies. Production boot and spawn use that timeline. Crowd readability and planted-foot slip on slopes remain outside the recorded tests.
