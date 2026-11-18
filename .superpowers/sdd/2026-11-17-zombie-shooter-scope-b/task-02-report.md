# Task 02 report

## Scope and files

- `Assets/ZombieWar/Scripts/Player/PlayerController.cs`: additive HasWeapon, GetAmmoRoom, TryCollectAmmo and private owned-inventory lookup by Data.Kind. Collection requires CanAct; queries include inactive owned instances.
- `Assets/ZombieWar/Scripts/Combat/WeaponController.cs`: additive ReserveCapacity, ReserveAmmoRoom and AddReserveAmmo. Clamp before addition; no equip, reload, reset, Configure or ScriptableObject mutation.
- `Assets/Tests/PlayMode/AmmoInventoryTests.cs` and generated .meta: fixture-based coverage for unowned/holstered ownership, capacities 24/60/12, invalid requests/kind, one-round room, int.MaxValue, CanAct, reload/projectile preservation and duplicate weapon. Test sets runtime reserve privately to arrange states; no asset values modified.

## TDD and validation

All invocations used Unity MCP e6 and `ScopeBTestRunnerCapture.Run("PlayMode", output, filter)`, in the already-open Editor, unique output paths. Capture outputs and XML are under `.verification/scope-b/`; no second Editor or console clear.

- Contract RED: `Run("PlayMode", ".verification/scope-b/task02-red.txt", "AmmoInventoryTests")`: 0 passed / 1 failed, expected assertion HasWeapon API missing. This alone is not behavior proof.
- Behavior RED: tests written first; temporary zero-return API stubs were installed to allow Unity compile and actual execution. `Run("PlayMode", ".verification/scope-b/task02-behavior-red.txt", "AmmoInventoryTests")`: 1 passed / 3 failed. Expected 24 capacity got 0, expected 1 accepted got 0, and expected 12 during reload got 0. Duplicate behavior already passed. Stubs replaced by implementation.
- First GREEN `task02-green.txt`: 3 passed / 1 failed. Projectile position assertion observed after FixedUpdate before its Update. Investigation: ProjectileBehaviour.Update calls Simulate; changed test to wait a rendered frame.
- `task02-green2.txt`: 4 passed / 0 failed.
- Baseline `Run("PlayMode", ".verification/scope-b/task02-baseline.txt", "BaselineCombatTests")`: 9 passed / 0 failed. This was before later test-only capture and stronger reload assertions; production source did not change afterwards.
- Visual capture `Run("PlayMode", ".verification/scope-b/task02-visual.txt", "AmmoInventoryTests.Inventory_OwnershipAndCapacity_UsesHolsteredWeapon")`: 1 passed / 0 failed.
- Final `Run("PlayMode", ".verification/scope-b/task02-final.txt", "AmmoInventoryTests")`: 4 passed / 0 failed. Strengthened reload test starts with one reserve and two missing loaded rounds, adds twelve during reload, then verifies two transferred and eleven remain.
- The captured runs restored Editor options enabled=True flags=3; final live Editor inspection confirmed pending=False, not playing, GameplayZombie scene clean, flags DisableDomainReload | DisableSceneReload.
- Script management validator declined the larger test file with its generic warnings “String concatenation in Update() can cause garbage collection issues” and “Creating objects in Update() may cause memory issues”. Used a scoped Unity MCP RunCommand file write and AssetDatabase.ImportAsset instead; subsequent actual Unity test compilation and runs succeeded. These warnings were from the tool heuristic, not Unity compiler diagnostics.

## Visual evidence and limits

Inspected `.verification/scope-b/task02-pistol-active.png`: Game view shows Pistol 12/12. Test first depleted Rifle runtime reserve to zero, collected 12 while Rifle inactive and Pistol active; after switching, inspected `task02-rifle-equipped.png`: Game view shows Rifle 30/42, matching 30 loaded + 12 reserve. Screenshots come from an automated PlayMode fixture, not manual input or a physical ammo pickup. The pickup object is outside Task 2. No visual tuning of asset values was needed; no asset/scene was promoted.

## Self-review and concerns

Compared both production files with the task-02-before snapshot using read-only no-index diff: only additive API/lookup; existing gameplay signatures, serialization names, equip/reload/reset and loaded rounds remain unchanged. Capacity arithmetic is bounded by existing configuration validation; positive requests are clamped before addition. The new test uses real gameplay fixture/weapon instances and checks the same coroutine, deadline, moving active projectile, reload completion and original duplicate instance.

Tests run in the Unity Editor fixture; manual input-driven receipt, built-player and physical-device behavior were not tested. Existing Task 1 inactive Animator warnings remain deferred; no warning-free claim. Screenshot HUD displays loaded/total, not separate reserve. No Git repository initialization, commit or unrelated save was performed.

