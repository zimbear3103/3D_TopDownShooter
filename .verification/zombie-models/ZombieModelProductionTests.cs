#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public sealed class ZombieModelProductionTests : ScopeBTestFixture
{
    private const string ScenePath = "Assets/ZombieWar/Scenes/GameplayZombie.unity";
    private const string PrefabFolder = "Assets/ZombieWar/Prefabs/Ingame/Enemies/";
    private const string BakedFolder = "Assets/ZombieWar/Model/Zombie/Baked/";
    private const string OriginalMesh = "Assets/ZombieWar/Model/Zombie/Zombie.fbx";
    private const string BoardKey = "ZombieWar.Top5.v1.level_01";
    private const string BestScoreKey = "score_level_level_01";
    private const string RunnerControllerGuid = "f3124c7451afeb444b06f6723a6f7be3";
    private static readonly string[] m_lineup =
        { "Walker", "Runner", "BossBrute", "Tank", "RifleCarrier", "ShotgunCarrier" };

    private bool m_capturedScores;
    private string m_previousBoard;
    private int? m_previousBest;

    [TearDown]
    public void RestoreProductionScores()
    {
        if (!m_capturedScores)
            return;
        if (m_previousBoard != null)
            PlayerPrefs.SetString(BoardKey, m_previousBoard);
        else
            PlayerPrefs.DeleteKey(BoardKey);
        if (m_previousBest.HasValue)
            PlayerPrefs.SetInt(BestScoreKey, m_previousBest.Value);
        else
            PlayerPrefs.DeleteKey(BestScoreKey);
        PlayerPrefs.Save();
        m_capturedScores = false;
    }

    [UnityTest]
    public IEnumerator HomeStart_ProductionSpawnerUsesApprovedVisuals()
    {
        m_previousBoard = PlayerPrefs.HasKey(BoardKey) ? PlayerPrefs.GetString(BoardKey) : null;
        m_previousBest = PlayerPrefs.HasKey(BestScoreKey) ? PlayerPrefs.GetInt(BestScoreKey) : (int?)null;
        m_capturedScores = true;
        yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
        var state = Object.FindAnyObjectByType<MainStateManager>();
        Assert.That(state, Is.Not.Null);
        state.enabled = true;
        yield return WaitFor(() => state.MainState == MainStateManager.MainStateType.MainMenu &&
            state.MainStatus == MainStateManager.MainStatusType.Update, "production Home");

        var home = UIManager.Instance.GetUIScreen(ScreenType.Home);
        using var homeData = new SerializedObject(home);
        var start = (Button)homeData.FindProperty("m_playButton").objectReferenceValue;
        Assert.That(home.Panel.activeInHierarchy && start.isActiveAndEnabled && start.IsInteractable(), Is.True);
        start.onClick.Invoke();

        var game = GamePlayController.Instance;
        var level = LevelManager.Instance.SelectedLevel;
        Assert.That(AssetDatabase.GetAssetPath(level), Is.EqualTo("Assets/ZombieWar/ScriptableObjects/LevelData.asset"));
        Assert.That(level.LevelId, Is.EqualTo("level_01"));
        yield return WaitFor(() => game.IsGamePlaying && game.OnGetUIIngame().Panel.activeInHierarchy,
            "production Playing: " + game.LastSetupError);
        Assert.That(home.Panel.activeInHierarchy, Is.False);
        var camera = Camera.main;
        Assert.That(camera, Is.Not.Null);

        var clock = typeof(GamePlayController).GetField("m_remainingTime", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(clock, Is.Not.Null);
        yield return WaitFor(() => FindSpawn("Walker") != null, "first Walker from the live schedule");

        // Advance only the gameplay clock. MainStateManager, waves and pool still run the production flow.
        foreach (float elapsed in new[] { 30f, 32f, 34f, 36f, 38f, 60f, 62f, 64f, 66f, 68f, 70f, 72f, 75f, 135f })
        {
            clock.SetValue(game, level.SurvivalDuration - elapsed);
            yield return null;
        }

        var actors = new Dictionary<string, ZombieController>();
        foreach (string name in m_lineup)
        {
            yield return WaitFor(() => FindSpawn(name) != null, name + " from the production schedule");
            var zombie = FindSpawn(name);
            actors.Add(name, zombie);
            AssertApprovedVisual(name, zombie);
        }

        string output = Path.Combine(".verification", "zombie-models",
            $"task5-production-{DateTime.UtcNow:yyyyMMddTHHmmssfff}");
        Directory.CreateDirectory(output);
        CaptureCamera(camera, Path.Combine(output, "live-before-framing.png"));
        var forward = Vector3.ProjectOnPlane(camera.transform.forward, Vector3.up).normalized;
        var plane = new Plane(Vector3.up, game.Player.transform.position);
        var columns = new[] { 0.22f, 0.22f, 0.43f, 0.62f, 0.78f, 0.78f };
        foreach (int direction in new[] { -1, 1 })
        {
            // Frame living, production-spawned zombies inside the unchanged gameplay camera.
            for (int i = 0; i < m_lineup.Length; i++)
            {
                var zombie = actors[m_lineup[i]];
                zombie.SetGameplayEnabled(false);
                float y = i % 2 == 0 ? 0.65f : 0.27f;
                var ray = camera.ViewportPointToRay(new Vector3(columns[i], y, 0f));
                Assert.That(plane.Raycast(ray, out float distance), Is.True);
                Assert.That(NavMesh.SamplePosition(ray.GetPoint(distance), out var ground, 3f, NavMesh.AllAreas),
                    Is.True, zombie.name);
                Assert.That(zombie.GetComponent<NavMeshAgent>().Warp(ground.position), Is.True, zombie.name);
                zombie.transform.rotation = Quaternion.LookRotation(forward * direction);
            }

            yield return null;
            CaptureCamera(camera, Path.Combine(output, direction < 0 ? "front.png" : "back.png"));
        }
        TestContext.WriteLine($"Production camera captures: {output} ({camera.pixelWidth}x{camera.pixelHeight}, FOV {camera.fieldOfView:F1})");
    }

    private static ZombieController FindSpawn(string name)
    {
        return Object.FindObjectsByType<ZombieController>().FirstOrDefault(zombie =>
            zombie.IsSpawnReady && zombie.Stats.Data.name == name && zombie.Stats.IsAlive);
    }

    private static void AssertApprovedVisual(string name, ZombieController zombie)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + name + ".prefab");
        var body = zombie.GetComponentsInChildren<SkinnedMeshRenderer>().Single();
        var originalBody = prefab.GetComponentInChildren<SkinnedMeshRenderer>();
        var prototype = AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/ZombieWar/Prefabs/Tests/ZombieModels/" + name + ".prefab");
        var prototypeBody = prototype.GetComponentInChildren<SkinnedMeshRenderer>();
        string expectedMesh = name == "Walker" || name == "Runner" ? OriginalMesh : BakedFolder + name + ".asset";
        var poolsField = typeof(ObjectPooling).GetField("m_pools", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(poolsField, Is.Not.Null);
        var pools = (Dictionary<GameObject, List<GameObject>>)poolsField.GetValue(ObjectPooling.Instance);
        Assert.That(pools.ContainsKey(prefab) && pools[prefab].Contains(zombie.gameObject), Is.True, name + " production pool");
        Assert.That(AssetDatabase.GetAssetPath(body.sharedMesh), Is.EqualTo(expectedMesh), name);
        Assert.That(body.sharedMesh, Is.SameAs(originalBody.sharedMesh), name);
        Assert.That(body.sharedMesh, Is.SameAs(prototypeBody.sharedMesh), name);
        Assert.That(body.sharedMaterials, Is.EqualTo(prototypeBody.sharedMaterials), name);
        Assert.That(body.sharedMaterials, Has.Length.EqualTo(body.sharedMesh.subMeshCount), name);
        Assert.That(body.rootBone, Is.Not.Null, name);
        Assert.That(body.bones, Has.Length.EqualTo(body.sharedMesh.bindposeCount), name);
        var animator = zombie.GetComponentInChildren<Animator>();
        if (name == "Runner" || name == "RifleCarrier")
        {
            Assert.That(AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(animator.runtimeAnimatorController)),
                Is.EqualTo(RunnerControllerGuid), name);
        }
        TestContext.WriteLine($"{name} prefab={AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(prefab))} " +
            $"mesh={expectedMesh} bones={body.bones.Length} materialSlots={body.sharedMaterials.Length}");
    }

    private static void CaptureCamera(Camera camera, string path)
    {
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
    }

    private static IEnumerator WaitFor(Func<bool> check, string message)
    {
        float deadline = Time.realtimeSinceStartup + 12f;
        while (!check() && Time.realtimeSinceStartup < deadline)
            yield return null;
        Assert.That(check(), Is.True, message);
    }
}
#endif
