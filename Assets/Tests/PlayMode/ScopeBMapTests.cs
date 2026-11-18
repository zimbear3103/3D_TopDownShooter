#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

public class ScopeBMapTests : ScopeBTestFixture
{
    [UnityTest]
    public IEnumerator Map_StaticGunPickups_AreInactiveForCarrierUnlocks()
    {
        var game = GamePlayController.Instance;
        Assert.That(game.TryStartLevel(out var error), Is.True, error);
        yield return null;
        var map = LevelManager.Instance.CurrentMap;
        Assert.That(map, Is.Not.Null);
        var pickups = map.GetComponentsInChildren<WeaponPickup>(false);
        Assert.That(pickups, Is.Empty, "Static guns should not unlock weapons on the test map.");
    }

    [UnityTest]
    public IEnumerator Map_AllAuthoredSpawns_HaveSafeCompletePathsToPlayer()
    {
        var game = GamePlayController.Instance;
        Assert.That(game.TryStartLevel(out var error), Is.True, error);
        yield return null;
        var map = LevelManager.Instance.CurrentMap;
        Assert.That(map.TryValidate(out error), Is.True, error);
        Assert.That(map.ZombieSpawnPoints.Count, Is.EqualTo(14));
        var mapData = new SerializedObject(map);
        var surface = mapData.FindProperty("m_navMeshSurface").objectReferenceValue;
        var surfaceData = new SerializedObject(surface);
        var filter = new NavMeshQueryFilter { agentTypeID = surfaceData.FindProperty("m_AgentTypeID").intValue, areaMask = NavMesh.AllAreas };
        Assert.That(NavMesh.SamplePosition(game.Player.transform.position, out var target, 2f, filter), Is.True);
        var path = new NavMeshPath();
        foreach (var marker in map.ZombieSpawnPoints)
        {
            Assert.That(NavMesh.SamplePosition(marker.position, out var hit, 2f, filter), Is.True, marker.name);
            var authored = marker.position - game.Player.transform.position;
            var sampled = hit.position - game.Player.transform.position;
            authored.y = sampled.y = 0f;
            Assert.That(authored.magnitude, Is.GreaterThanOrEqualTo(5f), marker.name);
            Assert.That(sampled.magnitude, Is.GreaterThanOrEqualTo(5f), marker.name);
            foreach (var collider in Physics.OverlapCapsule(hit.position + Vector3.up * 0.3f, hit.position + Vector3.up * 1.4f, 0.25f, ~0, QueryTriggerInteraction.Ignore))
                Assert.That(collider is TerrainCollider || !collider.transform.IsChildOf(map.transform), Is.True, marker.name + " overlaps " + collider.name);
            Assert.That(NavMesh.CalculatePath(hit.position, target.position, filter, path), Is.True, marker.name);
            Assert.That(path.status, Is.EqualTo(NavMeshPathStatus.PathComplete), marker.name);
        }
    }

    [UnityTest]
    public IEnumerator Map_RefillCrates_IncludeReachableApproach()
    {
        var game = GamePlayController.Instance;
        Assert.That(game.TryStartLevel(out var error), Is.True, error);
        yield return null;
        var crates = LevelManager.Instance.CurrentMap.GetComponentsInChildren<CrateAmmo>();
        Assert.That(crates.Length, Is.GreaterThan(0));
        Assert.That(NavMesh.SamplePosition(game.Player.transform.position, out var target, 2f, NavMesh.AllAreas), Is.True);
        bool reachable = false;
        var path = new NavMeshPath();
        foreach (var crate in crates)
        {
            var collider = crate.GetComponent<Collider>();
            if (!crate.isActiveAndEnabled || collider == null || !collider.enabled) continue;
            var edge = collider.ClosestPoint(target.position + Vector3.up * 0.5f);
            var direction = target.position - edge;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.01f) continue;
            var approach = edge + direction.normalized * 0.7f;
            if (NavMesh.SamplePosition(approach, out var hit, 1f, NavMesh.AllAreas) &&
                NavMesh.CalculatePath(target.position, hit.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete)
            {
                reachable = true;
                Debug.Log("REACHABLE_CRATE " + crate.name + " at " + crate.transform.position);
                break;
            }
        }
        Assert.That(reachable, Is.True, "At least one enabled refill crate needs a connected approach.");
    }

    [UnityTest]
    public IEnumerator Map_CombatCenter_HasBossSpaceAndTwoConnectedExits()
    {
        var game = GamePlayController.Instance;
        Assert.That(game.TryStartLevel(out var error), Is.True, error);
        yield return null;
        var center = game.Player.transform.position;
        Assert.That(NavMesh.SamplePosition(center, out var start, 2f, NavMesh.AllAreas), Is.True);
        var path = new NavMeshPath();
        for (int i = 0; i < 8; i++)
        {
            float angle = i * Mathf.PI / 4f;
            var point = center + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 4.5f;
            Assert.That(NavMesh.SamplePosition(point, out var sample, 0.4f, NavMesh.AllAreas), Is.True, "boss dodge direction " + i);
            Assert.That(NavMesh.CalculatePath(start.position, sample.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete, Is.True, "boss dodge direction " + i);
        }
        foreach (var point in new[] { new Vector3(242f, 0f, 240f), new Vector3(267f, 0f, 240f) })
        {
            Assert.That(NavMesh.SamplePosition(point, out var exit, 1f, NavMesh.AllAreas), Is.True, "exit " + point);
            Assert.That(NavMesh.CalculatePath(start.position, exit.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete, Is.True, "exit " + point);
            Debug.Log("CONNECTED_EXIT " + exit.position + " corners=" + path.corners.Length);
        }
    }

    [UnityTest]
    public IEnumerator RefillCrate_PlayerCollision_RefillsOwnedWeapon()
    {
        var game = GamePlayController.Instance;
        Assert.That(game.TryStartLevel(out var error), Is.True, error);
        yield return null;
        var weapon = game.Player.ActiveWeapon;
        typeof(WeaponController).GetField("m_reserveAmmo", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(weapon, 0);
        var crates = LevelManager.Instance.CurrentMap.GetComponentsInChildren<CrateAmmo>();
        CrateAmmo crate = null;
        foreach (var candidate in crates)
            if (Vector3.Distance(candidate.transform.position, new Vector3(245.48f, 0f, 250.45f)) < 0.1f) crate = candidate;
        Assert.That(crate, Is.Not.Null);
        var box = crate.GetComponent<Collider>();
        var body = game.Player.GetComponent<Rigidbody>();
        var playerCollider = game.Player.GetComponent<Collider>();
        Assert.That(box, Is.Not.Null);
        Assert.That(body, Is.Not.Null);
        Assert.That(playerCollider, Is.Not.Null);
        var center = box.bounds.center;
        var outside = box.ClosestPoint(center + Vector3.right * 10f);
        body.position = new Vector3(outside.x + playerCollider.bounds.extents.x + 0.2f, game.Player.transform.position.y, center.z);
        Physics.SyncTransforms();
        body.linearVelocity = Vector3.left * 3f;
        for (int i = 0; i < 80 && weapon.ReserveAmmo == 0; i++) yield return new WaitForFixedUpdate();
        Assert.That(weapon.ReserveAmmo, Is.EqualTo(weapon.ReserveCapacity));
    }

    [UnityTest]
    public IEnumerator Map_MissingSurface_IsRejected()
    {
        var game = GamePlayController.Instance;
        Assert.That(game.TryStartLevel(out var error), Is.True, error);
        yield return null;
        var map = LevelManager.Instance.CurrentMap;
        var data = new SerializedObject(map);
        data.FindProperty("m_navMeshSurface").objectReferenceValue = null;
        data.ApplyModifiedPropertiesWithoutUndo();
        Assert.That(map.TryValidate(out error), Is.False);
        Assert.That(error, Does.Contain("NavMeshSurface"));
    }

    [UnityTest]
    public IEnumerator Spawner_NoSafePoint_RejectsSetup()
    {
        var game = GamePlayController.Instance;
        Assert.That(game.TryStartLevel(out var error), Is.True, error);
        yield return null;
        var level = Object.Instantiate(AssetDatabase.LoadAssetAtPath<LevelScriptableObject>("Assets/ZombieWar/ScriptableObjects/Tests/ScopeBLevel.asset"));
        try
        {
            var data = new SerializedObject(level);
            data.FindProperty("m_playerSafetyRadius").floatValue = 1000f;
            data.ApplyModifiedPropertiesWithoutUndo();
            var spawner = Object.FindFirstObjectByType<ZombieSpawner>();
            spawner.ConfigureLevel(level, LevelManager.Instance.CurrentMap);
            LogAssert.Expect(LogType.Error, "ZombieSpawner cannot begin: player and zombie spawns must share a connected NavMesh, with at least one zombie spawn outside the safety radius.");
            Assert.That(spawner.BeginRun(game.Player.transform, game.Player.Stats), Is.False);
            Assert.That(spawner.IsRunning, Is.False);
        }
        finally
        {
            Object.Destroy(level);
        }
    }

    [UnityTest]
    public IEnumerator Map_AllSpawnAgents_TravelToCombatArea()
    {
        var game = GamePlayController.Instance;
        Assert.That(game.TryStartLevel(out var error), Is.True, error);
        yield return null;
        var map = LevelManager.Instance.CurrentMap;
        var agents = new System.Collections.Generic.List<NavMeshAgent>();
        try
        {
            foreach (var marker in map.ZombieSpawnPoints)
            {
                Assert.That(NavMesh.SamplePosition(marker.position, out var hit, 2f, NavMesh.AllAreas), Is.True, marker.name);
                var probe = new GameObject("RouteProbe " + marker.name);
                probe.transform.position = hit.position;
                var agent = probe.AddComponent<NavMeshAgent>();
                agent.speed = 35f;
                agent.acceleration = 100f;
                agent.angularSpeed = 720f;
                agent.obstacleAvoidanceType = ObstacleAvoidanceType.NoObstacleAvoidance;
                agent.stoppingDistance = 0.5f;
                agents.Add(agent);
                Assert.That(agent.SetDestination(game.Player.transform.position), Is.True, marker.name);
            }
            float end = Time.time + 30f;
            while (Time.time < end)
            {
                bool allArrived = true;
                foreach (var agent in agents)
                    if (agent.pathPending || agent.remainingDistance > 0.7f) allArrived = false;
                if (allArrived) break;
                yield return null;
            }
            foreach (var agent in agents)
            {
                Assert.That(agent.isOnNavMesh, Is.True, agent.name);
                Assert.That(agent.pathStatus, Is.EqualTo(NavMeshPathStatus.PathComplete), agent.name);
                Assert.That(agent.remainingDistance, Is.LessThanOrEqualTo(0.7f), agent.name);
                Debug.Log("ROUTE_ARRIVED " + agent.name);
            }
        }
        finally
        {
            foreach (var agent in agents) if (agent != null) Object.Destroy(agent.gameObject);
        }
    }

    [UnityTest]
    public IEnumerator PlayerInput_WestExitAndSupplyTurn_AreTraversableAtFortyDegrees()
    {
        var game = GamePlayController.Instance;
        Assert.That(game.TryStartLevel(out var error), Is.True, error);
        game.OnUpdate();
        Object.FindFirstObjectByType<ZombieSpawner>().SetGameplayEnabled(false);
        UIManager.Instance.ShowScreen(ScreenType.Gameplay);
        var player = game.Player;
        var cameraObject = GameObject.Find("CinemachineCamera");
        Assert.That(cameraObject, Is.Not.Null);
        Assert.That(cameraObject.transform.eulerAngles.x, Is.EqualTo(40f).Within(0.1f));
        var keyboard = InputSystem.AddDevice<Keyboard>();
        var mouse = InputSystem.AddDevice<Mouse>();
        string stamp = System.DateTime.UtcNow.ToString("yyyyMMddHHmmssfff");
        try
        {
            player.GetComponent<PlayerInput>().SwitchCurrentControlScheme("Keyboard", keyboard, mouse);
            yield return WalkAndCapture(player, keyboard, Key.A, new Vector2(242f, 239.57f), stamp + "-west-hedgehogs");
            yield return WalkAndCapture(player, keyboard, Key.W, new Vector2(242f, 246.5f), stamp + "-supply-tent");
        }
        finally
        {
            InputSystem.RemoveDevice(mouse);
            InputSystem.RemoveDevice(keyboard);
        }
    }

    private static IEnumerator WalkAndCapture(PlayerController player, Keyboard keyboard, Key key, Vector2 target, string label)
    {
        Vector3 start = player.transform.position;
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
        InputSystem.Update();
        float deadline = Time.time + 8f;
        Vector2 position;
        do
        {
            yield return null;
            position = new Vector2(player.transform.position.x, player.transform.position.z);
        } while (Vector2.Distance(position, target) > 0.75f && Time.time < deadline);

        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        InputSystem.Update();
        Assert.That(Vector2.Distance(position, target), Is.LessThanOrEqualTo(0.75f), label + " stopped at " + position);
        yield return new WaitForSeconds(1f);
        string path = ".verification/scope-b/task04-live-route-" + label + ".png";
        ScreenCapture.CaptureScreenshot(path);
        Debug.Log("WALK_CAPTURE " + key + " " + start + " -> " + player.transform.position + " " + path);
        yield return new WaitForEndOfFrame();
        yield return null;
    }

    [UnityTest]
    public IEnumerator Camera_ThreeAngles_CapturesSameRouteAndReadabilityMarkers()
    {
        var game = GamePlayController.Instance;
        Assert.That(game.TryStartLevel(out var error), Is.True, error);
        game.OnUpdate();
        Object.FindFirstObjectByType<ZombieSpawner>().SetGameplayEnabled(false);
        UIManager.Instance.ShowScreen(ScreenType.Gameplay);
        var cameraObject = GameObject.Find("CinemachineCamera");
        Assert.That(cameraObject, Is.Not.Null);
        var actor = game.Player.gameObject;
        var body = actor.GetComponent<Rigidbody>();
        Assert.That(body, Is.Not.Null);
        bool wasKinematic = body.isKinematic;
        var enemy = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ZombieWar/Prefabs/Ingame/NormalZombie.prefab"));
        var loot = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ZombieWar/Prefabs/Ingame/Loot/PistolAmmo.prefab"));
        foreach (var component in enemy.GetComponentsInChildren<MonoBehaviour>()) component.enabled = false;
        foreach (var agent in enemy.GetComponentsInChildren<NavMeshAgent>()) agent.enabled = false;
        foreach (var animator in enemy.GetComponentsInChildren<Animator>()) animator.enabled = false;
        loot.GetComponent<AmmoPickup>().enabled = false;
        var marker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        marker.transform.localScale = Vector3.one * 0.2f;
        var ringObject = new GameObject("AoE preview");
        var ring = ringObject.AddComponent<LineRenderer>();
        var ringMaterial = new Material(Shader.Find("Sprites/Default"));
        ring.material = ringMaterial;
        ring.startColor = ring.endColor = Color.red;
        ring.startWidth = ring.endWidth = 0.09f;
        ring.positionCount = 65;
        string stamp = System.DateTime.UtcNow.ToString("yyyyMMddHHmmssfff");
        try
        {
            body.isKinematic = true;
            Vector3[] route = { new Vector3(254.98f, 0.18f, 239.57f), new Vector3(250.5f, 0.18f, 241f), new Vector3(258f, 0.18f, 229f) };
            foreach (int angle in new[] { 30, 40, 50 })
            {
                cameraObject.transform.rotation = Quaternion.Euler(angle, 0f, 0.27f);
                for (int i = 0; i < route.Length; i++)
                {
                    actor.transform.position = route[i];
                    Assert.That(CameraManager.Instance.TrySetPlayerTarget(actor.transform, out error), Is.True, error);
                    enemy.transform.position = route[i] + new Vector3(1.8f, 0f, 2f);
                    loot.transform.position = route[i] + new Vector3(-1.2f, 0f, 1.2f);
                    marker.transform.position = route[i] + new Vector3(0.8f, 1f, 1.2f);
                    for (int j = 0; j < ring.positionCount; j++)
                    {
                        float a = j * Mathf.PI * 2f / 64f;
                        ring.SetPosition(j, route[i] + new Vector3(Mathf.Cos(a) * 3f, -0.08f, Mathf.Sin(a) * 3f));
                    }
                    yield return new WaitForSeconds(2f);
                    string path = ".verification/scope-b/task04-view-" + stamp + "-" + angle + "-" + i + ".png";
                    ScreenCapture.CaptureScreenshot(path);
                    Debug.Log("CAMERA_CAPTURE " + path);
                    yield return new WaitForEndOfFrame();
                }
            }
        }
        finally
        {
            if (body != null) body.isKinematic = wasKinematic;
            Object.Destroy(enemy);
            Object.Destroy(loot);
            Object.Destroy(marker);
            Object.Destroy(ringObject);
            Object.Destroy(ringMaterial);
        }
    }
}
#endif
