#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

public class ZombieModelLifecycleTests : ScopeBTestFixture
{
    private static readonly string[] Variants = { "Walker", "Runner", "Tank", "RifleCarrier", "ShotgunCarrier", "BossBrute" };
    private const string PrefabFolder = "Assets/ZombieWar/Prefabs/Tests/ZombieModels/";
    private LevelScriptableObject m_level;
    private ZombieSpawner m_spawner;
    private PlayerController m_player;

    private static GameObject Prototype(string variant)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + variant + ".prefab");
        Assert.That(prefab, Is.Not.Null, variant);
        return prefab;
    }

    private void StartPrototypeRun()
    {
        m_level = Object.Instantiate(AssetDatabase.LoadAssetAtPath<LevelScriptableObject>(
            "Assets/ZombieWar/ScriptableObjects/Tests/ScopeBLevel.asset"));
        using var level = new SerializedObject(m_level);
        var waves = level.FindProperty("m_waves");
        for (int i = 0; i < waves.arraySize; i++)
        {
            var groups = waves.GetArrayElementAtIndex(i).FindPropertyRelative("m_zombieGroups");
            if (i == 0)
                groups.arraySize = 3;
            for (int g = 0; g < groups.arraySize; g++)
            {
                var group = groups.GetArrayElementAtIndex(g);
                var name = group.FindPropertyRelative("m_zombieName");
                if (i == 0)
                {
                    name.stringValue = Variants[g];
                    group.FindPropertyRelative("m_zombieCount").intValue = 1;
                }
                group.FindPropertyRelative("m_zombiePrefab").objectReferenceValue = Prototype(name.stringValue);
            }
        }
        var encounters = level.FindProperty("m_namedEncounters");
        for (int i = 0; i < encounters.arraySize; i++)
        {
            var reference = encounters.GetArrayElementAtIndex(i).FindPropertyRelative("m_prefab");
            reference.objectReferenceValue = Prototype(reference.objectReferenceValue.name).GetComponent<ZombieController>();
        }
        level.ApplyModifiedPropertiesWithoutUndo();
        using var manager = new SerializedObject(LevelManager.Instance);
        manager.FindProperty("m_levels").GetArrayElementAtIndex(LevelManager.Instance.SelectedLevelIndex).objectReferenceValue = m_level;
        manager.ApplyModifiedPropertiesWithoutUndo();
        var game = GamePlayController.Instance;
        Assert.That(game.TryStartLevel(out var error), Is.True, error);
        game.OnUpdate();
        UIManager.Instance.ShowScreen(ScreenType.Gameplay);
        m_spawner = Object.FindAnyObjectByType<ZombieSpawner>();
        m_player = game.Player;
    }

    [TearDown]
    public void DisposePrototypeLevel()
    {
        if (m_level != null)
            Object.Destroy(m_level);
    }

    private IEnumerator SpawnSix()
    {
        foreach (float elapsed in new[] { 3f, 6f, 9f, 135f, 135f, 135f })
        {
            m_spawner.UpdateRunSchedule(elapsed);
            yield return null;
        }
        Assert.That(m_spawner.AliveCount, Is.EqualTo(6));
    }

    private static ZombieController FindSpawn(string variant)
    {
        return Object.FindObjectsByType<ZombieController>().Single(z => z.Stats.Data.name == variant);
    }

    private static T Reference<T>(Object component, string property) where T : Object
    {
        using var serialized = new SerializedObject(component);
        return (T)serialized.FindProperty(property).objectReferenceValue;
    }

    private void Damage(ZombieController zombie, float amount)
    {
        zombie.Stats.TakeDamage(new DamageInfo(amount, zombie.transform.position, Vector3.forward, 0f, m_player.gameObject));
    }

    [UnityTest]
    public IEnumerator Variants_DamageDeathAndPoolReuse_RestoreVisual()
    {
        StartPrototypeRun();
        yield return SpawnSix();
        var first = new Dictionary<string, ZombieController>();
        var originalMaterials = new Dictionary<string, Material[]>();
        var peaks = new Dictionary<string, int>();
        var dissolving = new HashSet<string>();
        var effects = new Dictionary<string, DissolveEffect>();
        var systems = new Dictionary<string, ParticleSystem>();
        foreach (string variant in Variants)
        {
            var zombie = FindSpawn(variant);
            first.Add(variant, zombie);
            var body = zombie.GetComponentInChildren<SkinnedMeshRenderer>();
            var expected = Prototype(variant).GetComponentInChildren<SkinnedMeshRenderer>();
            Assert.That(body.sharedMesh, Is.SameAs(expected.sharedMesh), variant);
            var flash = zombie.GetComponentInChildren<HitFlashEffect>();
            var dissolve = zombie.GetComponentInChildren<DissolveEffect>();
            var particles = Reference<ParticleSystem>(dissolve, "m_dissolveParticleSystem");
            Assert.That(Reference<Renderer>(flash, "m_targetRenderer"), Is.SameAs(body), variant);
            Assert.That(Reference<Renderer>(dissolve, "m_targetRenderer"), Is.SameAs(body), variant);
            Assert.That(particles.shape.skinnedMeshRenderer, Is.SameAs(body), variant);
            Assert.That(particles.shape.shapeType, Is.EqualTo(ParticleSystemShapeType.SkinnedMeshRenderer));
            Assert.That(body.sharedMesh.subMeshCount == 1 || !particles.shape.useMeshMaterialIndex, Is.True,
                variant + " dissolve particles must sample every material slot of a multi-material mesh.");
            originalMaterials.Add(variant, body.sharedMaterials);
            effects.Add(variant, dissolve);
            systems.Add(variant, particles);
            peaks.Add(variant, 0);
            Damage(zombie, 1f);
            Assert.That(zombie.Stats.IsAlive, Is.True, variant);
            Assert.That(body.sharedMaterials, Is.All.EqualTo(Reference<Material>(flash, "m_onDamageVFXMaterial")), variant);
            Damage(zombie, zombie.Stats.CurrentHealth);
            Assert.That(zombie.Stats.IsDead, Is.True, variant);
        }

        float deadline = Time.realtimeSinceStartup + 18f;
        while (first.Values.Any(z => z.gameObject.activeSelf) && Time.realtimeSinceStartup < deadline)
        {
            foreach (string variant in Variants)
            {
                if (effects[variant].IsPlaying)
                    dissolving.Add(variant);
                peaks[variant] = Mathf.Max(peaks[variant], systems[variant].particleCount);
            }
            yield return null;
        }
        foreach (string variant in Variants)
        {
            Assert.That(first[variant].gameObject.activeSelf, Is.False, variant);
            Assert.That(dissolving, Does.Contain(variant));
            Assert.That(peaks[variant], Is.Positive, variant);
        }
        Assert.That(m_spawner.BeginRun(m_player.transform, m_player.Stats), Is.True);
        m_spawner.SetGameplayEnabled(true);
        yield return SpawnSix();
        foreach (string variant in Variants)
        {
            var zombie = FindSpawn(variant);
            Assert.That(zombie, Is.SameAs(first[variant]), variant);
            var body = zombie.GetComponentInChildren<SkinnedMeshRenderer>();
            Assert.That(zombie.Stats.CurrentHealth, Is.EqualTo(zombie.Stats.MaxHealth), variant);
            Assert.That(body.enabled, Is.True, variant);
            Assert.That(body.sharedMaterials, Is.EqualTo(originalMaterials[variant]), variant);
            Assert.That(body.sharedMesh, Is.SameAs(Prototype(variant).GetComponentInChildren<SkinnedMeshRenderer>().sharedMesh), variant);
            Assert.That(body.sharedMaterials.Length, Is.EqualTo(body.sharedMesh.subMeshCount), variant);
            Assert.That(effects[variant].IsPlaying, Is.False, variant);
            Assert.That(systems[variant].particleCount, Is.Zero, variant);
            Debug.Log($"MODEL LIFECYCLE {variant} sameInstance={zombie.GetEntityId()} peakParticles={peaks[variant]}");
        }
    }

    private void Place(ZombieController zombie, Vector3 offset)
    {
        Assert.That(NavMesh.SamplePosition(m_player.transform.position + offset, out var point, 2f, NavMesh.AllAreas), Is.True);
        Assert.That(zombie.GetComponent<NavMeshAgent>().Warp(point.position), Is.True, zombie.name);
    }

    private static IEnumerator Capture(string name)
    {
        string directory = ".verification/zombie-models/task4-" + TestContext.CurrentContext.Test.ID;
        Directory.CreateDirectory(directory);
        string path = Path.Combine(directory, $"{System.DateTime.UtcNow:yyyyMMddTHHmmssfff}-{name}.png");
        if (Application.isBatchMode)
        {
            var camera = Camera.main;
            var previousTarget = camera.targetTexture;
            var previousActive = RenderTexture.active;
            int width = camera.pixelWidth;
            int height = camera.pixelHeight;
            var target = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32);
            var frame = new Texture2D(width, height, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = target;
                camera.Render();
                RenderTexture.active = target;
                frame.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                frame.Apply();
                File.WriteAllBytes(path, frame.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = previousTarget;
                RenderTexture.active = previousActive;
                RenderTexture.ReleaseTemporary(target);
                Object.Destroy(frame);
            }
            yield break;
        }
        ScreenCapture.CaptureScreenshot(path);
        float deadline = Time.realtimeSinceStartup + 8f;
        while (!File.Exists(path) && Time.realtimeSinceStartup < deadline)
            yield return null;
        Assert.That(File.Exists(path), Is.True, path);
    }

    [UnityTest]
    public IEnumerator Encounter_PrototypeLineupMovementDropsAndStomp_AppearInGameView()
    {
        StartPrototypeRun();
        yield return SpawnSix();
        var camera = Camera.main;
        var forward = Vector3.ProjectOnPlane(camera.transform.forward, Vector3.up).normalized;

        var lineup = new[] { "Walker", "Runner", "BossBrute", "Tank", "RifleCarrier", "ShotgunCarrier" };
        float[] columns = { 0.16f, 0.16f, 0.43f, 0.57f, 0.74f, 0.74f };
        var plane = new Plane(Vector3.up, m_player.transform.position);
        foreach (int direction in new[] { -1, 1 })
        {
            for (int i = 0; i < lineup.Length; i++)
            {
                var zombie = FindSpawn(lineup[i]);
                zombie.SetGameplayEnabled(false);
                var ray = camera.ViewportPointToRay(new Vector3(columns[i], i % 2 == 0 ? 0.66f : 0.30f, 0f));
                Assert.That(plane.Raycast(ray, out float distance), Is.True);
                Place(zombie, ray.GetPoint(distance) - m_player.transform.position);
                zombie.transform.rotation = Quaternion.LookRotation(forward * direction);
            }
            yield return null;
            foreach (string name in lineup)
            {
                var body = FindSpawn(name).GetComponentInChildren<SkinnedMeshRenderer>();
                var sampled = new Mesh();
                try
                {
                    body.BakeMesh(sampled);
                    foreach (var vertex in sampled.vertices)
                    {
                        var viewport = camera.WorldToViewportPoint(body.transform.TransformPoint(vertex));
                        if (viewport.z <= 0f || viewport.x < 0.015f || viewport.x > 0.985f ||
                            viewport.y < 0.015f || viewport.y > 0.985f)
                            Assert.Fail($"{name} silhouette clipped at viewport {viewport}");
                    }
                }
                finally
                {
                    Object.Destroy(sampled);
                }
            }
            yield return Capture(direction == -1 ? "lineup-front" : "lineup-back");
        }
        var walker = FindSpawn("Walker");
        walker.SetGameplayEnabled(true);
        var start = walker.transform.position;
        float deadline = Time.realtimeSinceStartup + 8f;
        while (Vector3.Distance(start, walker.transform.position) < 0.5f && Time.realtimeSinceStartup < deadline)
            yield return null;
        Assert.That(Vector3.Distance(start, walker.transform.position), Is.GreaterThanOrEqualTo(0.5f));
        yield return Capture("walker-moving");
        walker.SetGameplayEnabled(false);
        foreach (string name in new[] { "RifleCarrier", "ShotgunCarrier" })
        {
            var carrier = FindSpawn(name);
            carrier.SetGameplayEnabled(true);
            var before = Object.FindObjectsByType<WeaponPickup>();
            Damage(carrier, carrier.Stats.CurrentHealth);
            var drop = Object.FindObjectsByType<WeaponPickup>().Except(before).Single();
            Assert.That(Reference<WeaponScriptableObject>(drop, "m_weaponData"), Is.SameAs(carrier.Stats.Data.GuaranteedGunDrop));
            deadline = Time.realtimeSinceStartup + 18f;
            while (carrier.gameObject.activeSelf && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(carrier.gameObject.activeSelf, Is.False, name);
            Assert.That(drop.isActiveAndEnabled, Is.True, name);
            yield return Capture(name + "-drop");
        }
        var boss = FindSpawn("BossBrute");
        Place(boss, forward * 2f);
        boss.SetGameplayEnabled(true);
        var stomp = boss.GetComponent<BossAoEController>();
        float windupStartDeadline = Time.realtimeSinceStartup + 8f;
        while (!stomp.IsWindingUp && Time.realtimeSinceStartup < windupStartDeadline)
            yield return null;
        Assert.That(stomp.IsWindingUp, Is.True);
        float health = m_player.Stats.CurrentHealth;
        yield return Capture("stomp-windup");
        float stompCompletionDeadline = Time.realtimeSinceStartup + 8f;
        while (stomp.IsWindingUp && Time.realtimeSinceStartup < stompCompletionDeadline)
            yield return null;
        Assert.That(stomp.IsWindingUp, Is.False, "Boss stomp did not finish its windup.");
        Assert.That(m_player.Stats.CurrentHealth, Is.LessThan(health));
        yield return Capture("stomp-impact");
    }
}
#endif
