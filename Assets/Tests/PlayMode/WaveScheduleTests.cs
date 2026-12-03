#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

public class WaveScheduleTests : ScopeBTestFixture
{
    [UnityTest]
    public IEnumerator UpdateRunSchedule_BoundariesAndRepeatReportCurrentWave()
    {
        var game = StartRun(out var spawner);
        yield return null;
        game.SetGameState(GamePlayController.GameStateType.None);
        UIManager.Instance.ShowScreen(ScreenType.Gameplay);
        var hud = new SerializedObject(game.OnGetUIIngame());
        var waveLabel = (TMPro.TMP_Text)hud.FindProperty("m_waveText").objectReferenceValue;
        var killLabel = (TMPro.TMP_Text)hud.FindProperty("m_killText").objectReferenceValue;
        Assert.That(waveLabel.text, Is.EqualTo("Wave 1/10"));
        Assert.That(killLabel.text, Is.EqualTo("Kills 0"));
        var waves = new List<int>();
        GetEvent(spawner, "WaveChanged").AddEventHandler(spawner, (Action<int>)waves.Add);

        float[] elapsed = { 0f, 14.99f, 15f, 15f, 29.99f, 30f, 75f, 135f };
        int[] expected = { 1, 1, 2, 2, 2, 3, 6, 10 };
        for (int i = 0; i < elapsed.Length; i++)
        {
            Schedule(spawner, elapsed[i]);
            Assert.That(CurrentWave(spawner), Is.EqualTo(expected[i]), $"elapsed {elapsed[i]}");
        }
        Assert.That(waves, Is.EqualTo(new[] { 2, 3, 6, 10 }));
        Assert.That(waveLabel.text, Is.EqualTo("Wave 10/10"));
        Kill(NamedAlive().First());
        yield return null;
        Assert.That(killLabel.text, Is.EqualTo("Kills 1"));
        game.RestartLevel();
        yield return null;
        Assert.That(waveLabel.text, Is.EqualTo("Wave 1/10"));
        Assert.That(killLabel.text, Is.EqualTo("Kills 0"));
        game.OnFreeData();
        yield return null;
        Assert.That(waveLabel.text, Is.Empty);
        Assert.That(killLabel.text, Is.Empty);
    }

    [UnityTest]
    public IEnumerator UpdateRunSchedule_LongFrameQueuesBothCarriersAndRetriesUntilSafe()
    {
        var game = StartRun(out var spawner);
        yield return null;
        game.SetGameState(GamePlayController.GameStateType.None);
        var markers = LevelManager.Instance.CurrentMap.ZombieSpawnPoints;
        var original = markers.Select(marker => marker.position).ToArray();
        foreach (var marker in markers)
            marker.position = game.Player.transform.position;

        Schedule(spawner, 29f);
        Schedule(spawner, 76f);
        yield return null;
        Schedule(spawner, 76f);
        Assert.That(CurrentWave(spawner), Is.EqualTo(6));
        Assert.That(NamedAlive(), Is.Empty);
        Assert.That(spawner.IsRunning, Is.True);

        for (int i = 0; i < markers.Count; i++)
            markers[i].position = original[i];
        yield return null;
        Schedule(spawner, 76f);
        Schedule(spawner, 76f);
        Assert.That(NamedAlive().Count, Is.EqualTo(1), "One named attempt per Update.");
        yield return null;
        Schedule(spawner, 76f);
        Assert.That(NamedAlive().Select(zombie => zombie.Stats.Data.name),
            Is.EquivalentTo(new[] { "RifleCarrier", "ShotgunCarrier" }));
        foreach (var carrier in NamedAlive())
            Assert.That(carrier.IsSpawnReady, Is.True);

        var rifle = NamedAlive().Single(zombie => zombie.Stats.Data.name == "RifleCarrier");
        Kill(rifle);
        Assert.That(game.KillCount, Is.EqualTo(1));
        Schedule(spawner, 76f);
        yield return null;
        Assert.That(NamedAlive().Select(zombie => zombie.Stats.Data.name), Is.EqualTo(new[] { "ShotgunCarrier" }));

        game.RestartLevel();
        game.OnUpdate();
        yield return null;
        game.SetGameState(GamePlayController.GameStateType.None);
        Assert.That(CurrentWave(spawner), Is.EqualTo(1));
        Assert.That(game.KillCount, Is.Zero);
        Schedule(spawner, 30f);
        yield return null;
        Assert.That(NamedAlive().Select(zombie => zombie.Stats.Data.name), Is.EqualTo(new[] { "RifleCarrier" }));
    }

    [UnityTest]
    public IEnumerator UpdateRunSchedule_FailedPreparationRetriesAfterGameplayResumes()
    {
        var game = StartRun(out var spawner);
        var rifle = LevelManager.Instance.CurrentLevel.NamedEncounters[0].Prefab;
        GameObject pooled = ObjectPooling.Instance.AcquireInactive(rifle.gameObject, spawner.transform);
        var stats = pooled.GetComponent<ZombieStats>();
        stats.enabled = false;
        spawner.UpdateRunSchedule(30f);
        Assert.That(pooled.activeSelf, Is.False);
        Assert.That(NamedAlive(), Is.Empty);
        Assert.That(spawner.IsRunning, Is.True);
        stats.enabled = true;
        spawner.UpdateRunSchedule(30f);
        Assert.That(NamedAlive(), Is.Empty, "Same-frame retry after a failed attempt.");
        game.OnPause();
        yield return null;
        spawner.UpdateRunSchedule(30f);
        Assert.That(NamedAlive(), Is.Empty, "Pause must hold pending encounters.");
        game.OnResume();
        game.OnUpdate();
        game.OnUpdate();
        spawner.UpdateRunSchedule(30f);
        Assert.That(NamedAlive().Single().gameObject, Is.SameAs(pooled));
        Assert.That(NamedAlive().Single().IsSpawnReady, Is.True);
    }

    [UnityTest]
    public IEnumerator TickPlaying_WaveCallbackRestartsWithFreshLootTime()
    {
        var game = StartRun(out var spawner);
        yield return null;
        spawner.WaveChanged += wave =>
        {
            if (wave == 2)
                game.RestartLevel();
        };
        SetField(game, "m_remainingTime", 165f);
        game.OnUpdate();
        var loot = Object.FindAnyObjectByType<LootDropController>();
        var elapsed = (float)typeof(LootDropController).GetField("m_elapsedSeconds",
            BindingFlags.Instance | BindingFlags.NonPublic).GetValue(loot);
        Assert.That(game.RemainingTime, Is.EqualTo(180f));
        Assert.That(elapsed, Is.Zero);
        Assert.That(spawner.CurrentWaveNumber, Is.EqualTo(1));
        Assert.That(spawner.AliveCount, Is.Zero);
    }

    [UnityTest]
    public IEnumerator TickPlaying_TimerExpiresBeforeNamedAttemptAndResolvesWin()
    {
        var game = StartRun(out var spawner);
        yield return null;
        int bossSpawns = 0;
        GetEvent(spawner, "BossSpawned").AddEventHandler(spawner,
            (Action<ZombieController>)(_ => bossSpawns++));
        Schedule(spawner, 135f);
        SetField(game, "m_remainingTime", 0.0001f);
        yield return null;
        game.OnUpdate();
        Assert.That(game.RemainingTime, Is.Zero);
        Assert.That(game.LastRunResult.isWin, Is.True);
        Assert.That(bossSpawns, Is.Zero);
        Assert.That(NamedAlive(), Is.Empty);
        Assert.That(spawner.IsRunning, Is.False);
    }

    [UnityTest]
    public IEnumerator UpdateRun_TimedSpawnsReserveThreeSlotsAndBossDeathIsOnlyOneKill()
    {
        var game = StartRun(out var spawner);
        yield return null;
        game.SetGameState(GamePlayController.GameStateType.None);
        var level = Object.Instantiate(LevelManager.Instance.CurrentLevel);
        try
        {
            var serialized = new SerializedObject(level);
            serialized.FindProperty("m_waves").GetArrayElementAtIndex(0)
                .FindPropertyRelative("m_spawnInterval").floatValue = 0.05f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            spawner.ConfigureLevel(level, LevelManager.Instance.CurrentMap);
            Assert.That(spawner.BeginRun(game.Player.transform, game.Player.Stats), Is.True);
            spawner.SetGameplayEnabled(true);
            for (int i = 0; i < 102; i++)
            {
                Schedule(spawner, i * 0.1f);
                yield return null;
            }
            Assert.That(spawner.AliveCount, Is.EqualTo(97));
            Assert.That(NamedAlive(), Is.Empty);

            var spawnedBosses = new List<ZombieController>();
            GetEvent(spawner, "BossSpawned").AddEventHandler(spawner, (Action<ZombieController>)spawnedBosses.Add);
            Schedule(spawner, 135f);
            for (int i = 0; i < 3; i++)
            {
                yield return null;
                Schedule(spawner, 135f);
            }
            Assert.That(spawner.AliveCount, Is.EqualTo(100));
            Assert.That(NamedAlive(), Has.Count.EqualTo(3));
            Assert.That(spawnedBosses, Has.Count.EqualTo(1));
            Assert.That(spawnedBosses[0].IsSpawnReady, Is.True);

            Kill(spawnedBosses[0]);
            Kill(spawnedBosses[0]);
            Assert.That(spawner.AliveCount, Is.EqualTo(99), "Corpse does not occupy a slot.");
            Assert.That(game.KillCount, Is.EqualTo(1));
            Assert.That(game.IsRunActive, Is.True);
            Schedule(spawner, 140f);
            yield return null;
            Assert.That(spawner.AliveCount, Is.EqualTo(99));
            Assert.That(spawnedBosses, Has.Count.EqualTo(1));
        }
        finally
        {
            spawner.EndRun();
            Object.Destroy(level);
        }
    }

    [UnityTest]
    public IEnumerator UpdateRun_LegacyQuotaAdvancesAndLoopsLastWave()
    {
        var game = StartRun(out var spawner);
        yield return null;
        game.SetGameState(GamePlayController.GameStateType.None);
        var level = Object.Instantiate(AssetDatabase.LoadAssetAtPath<LevelScriptableObject>(
            "Assets/ZombieWar/ScriptableObjects/Tests/LegacyQuotaLevel.asset"));
        try
        {
            var serialized = new SerializedObject(level);
            var waves = serialized.FindProperty("m_waves");
            for (int i = 0; i < waves.arraySize; i++)
            {
                var wave = waves.GetArrayElementAtIndex(i);
                var groups = wave.FindPropertyRelative("m_zombieGroups");
                groups.arraySize = 1;
                groups.GetArrayElementAtIndex(0).FindPropertyRelative("m_zombieCount").intValue = 1;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            spawner.ConfigureLevel(level, LevelManager.Instance.CurrentMap);
            Assert.That(spawner.BeginRun(game.Player.transform, game.Player.Stats), Is.True);
            Schedule(spawner, 135f);
            Assert.That(CurrentWave(spawner), Is.EqualTo(1));
            for (int i = 0; i < 3; i++)
            {
                SetField(spawner, "m_spawnTimer", 1f);
                yield return null;
                Assert.That(spawner.AliveCount, Is.EqualTo(i + 1));
                Assert.That(CurrentWave(spawner), Is.EqualTo(2));
            }
        }
        finally
        {
            spawner.EndRun();
            Object.Destroy(level);
        }
    }

    private static GamePlayController StartRun(out ZombieSpawner spawner)
    {
        var game = GamePlayController.Instance;
        Assert.That(game.TryStartLevel(out var error), Is.True, error);
        game.OnUpdate();
        spawner = Object.FindAnyObjectByType<ZombieSpawner>();
        Assert.That(spawner, Is.Not.Null);
        return game;
    }

    private static List<ZombieController> NamedAlive()
    {
        return Object.FindObjectsByType<ZombieController>()
            .Where(zombie => zombie.Stats != null && zombie.Stats.IsAlive && zombie.Stats.Data != null &&
                (zombie.Stats.Data.GuaranteedGunDrop != null || zombie.Stats.Data.name == "BossBrute"))
            .ToList();
    }

    private static void Kill(ZombieController zombie)
    {
        zombie.Stats.TakeDamage(new DamageInfo(10000f, zombie.transform.position, Vector3.forward, 0f, null));
    }

    private static void Schedule(ZombieSpawner spawner, float elapsed)
    {
        var method = typeof(ZombieSpawner).GetMethod("UpdateRunSchedule");
        Assert.That(method, Is.Not.Null, "Missing elapsed timeline scheduler.");
        method.Invoke(spawner, new object[] { elapsed });
    }

    private static int CurrentWave(ZombieSpawner spawner)
    {
        var property = typeof(ZombieSpawner).GetProperty("CurrentWaveNumber");
        Assert.That(property, Is.Not.Null, "Missing current wave.");
        return (int)property.GetValue(spawner);
    }

    private static EventInfo GetEvent(ZombieSpawner spawner, string name)
    {
        var entry = spawner.GetType().GetEvent(name);
        Assert.That(entry, Is.Not.Null, $"Missing {name} event.");
        return entry;
    }

    private static void SetField(object target, string name, float value)
    {
        target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
    }
}

public class WaveCallbackTests : ScopeBTestFixture
{
    [UnityTest]
    public IEnumerator EarlierWaveListener_AdvancesAgainAndHudShowsCurrentWave()
    {
        var game = GamePlayController.Instance;
        var spawner = Object.FindAnyObjectByType<ZombieSpawner>();
        spawner.WaveChanged += wave =>
        {
            if (wave == 2)
                spawner.UpdateRunSchedule(30f);
        };
        Assert.That(game.TryStartLevel(out string error), Is.True, error);
        game.OnUpdate();
        spawner.UpdateRunSchedule(15f);
        Assert.That(spawner.CurrentWaveNumber, Is.EqualTo(3));
        var hud = new SerializedObject(game.OnGetUIIngame());
        Assert.That(((TMPro.TMP_Text)hud.FindProperty("m_waveText").objectReferenceValue).text, Is.EqualTo("Wave 3/10"));
        yield return null;
    }

    [UnityTest]
    public IEnumerator EarlierBossListener_KillsDuringEventAndHudKeepsBossCleared()
    {
        var game = GamePlayController.Instance;
        var spawner = Object.FindAnyObjectByType<ZombieSpawner>();
        spawner.BossSpawned += boss =>
            boss.Stats.TakeDamage(new DamageInfo(10000f, boss.transform.position, Vector3.forward, 0f, null));
        Assert.That(game.TryStartLevel(out string error), Is.True, error);
        game.OnUpdate();
        for (int i = 0; i < 3; i++)
        {
            spawner.UpdateRunSchedule(135f);
            yield return null;
        }
        Assert.That(game.KillCount, Is.EqualTo(1));
        Assert.That(game.IsRunActive, Is.True);
        Assert.That(game.ActiveBossStats, Is.Null);
    }

    [UnityTest]
    public IEnumerator BeginRun_WaveOneListenerCannotSpawnBeforePlaying()
    {
        var game = GamePlayController.Instance;
        var spawner = Object.FindAnyObjectByType<ZombieSpawner>();
        int firstEvents = 0;
        spawner.WaveChanged += wave =>
        {
            if (wave == 1)
            {
                firstEvents++;
                if (!game.IsGamePlaying)
                    spawner.UpdateRunSchedule(30f);
            }
        };
        Assert.That(game.TryStartLevel(out string error), Is.True, error);
        Assert.That(firstEvents, Is.Zero);
        spawner.UpdateRunSchedule(30f);
        Assert.That(spawner.AliveCount, Is.Zero);
        Assert.That(spawner.CurrentWaveNumber, Is.EqualTo(1));
        game.OnUpdate();
        Assert.That(firstEvents, Is.EqualTo(1));
        yield return null;
    }

    [UnityTest]
    public IEnumerator WaveOneListener_FreeDataLeavesSessionClosed()
    {
        var game = GamePlayController.Instance;
        var spawner = Object.FindAnyObjectByType<ZombieSpawner>();
        spawner.WaveChanged += wave => { if (wave == 1) game.OnFreeData(); };
        Assert.That(game.TryStartLevel(out string error), Is.True, error);
        game.OnUpdate();
        Assert.That(game.IsRunActive, Is.False);
        Assert.That(spawner.IsRunning, Is.False);
        Assert.That(spawner.AliveCount, Is.Zero);
        yield return null;
    }

    [UnityTest]
    public IEnumerator EarlierWaveListener_RestartsWithoutOverwritingSeededHud()
    {
        var game = GamePlayController.Instance;
        var spawner = Object.FindAnyObjectByType<ZombieSpawner>();
        spawner.WaveChanged += wave => { if (wave == 2) game.RestartLevel(); };
        Assert.That(game.TryStartLevel(out string error), Is.True, error);
        game.OnUpdate();
        spawner.UpdateRunSchedule(15f);
        var hud = new SerializedObject(game.OnGetUIIngame());
        Assert.That(((TMPro.TMP_Text)hud.FindProperty("m_waveText").objectReferenceValue).text, Is.EqualTo("Wave 1/10"));
        Assert.That(spawner.CurrentWaveNumber, Is.EqualTo(1));
        yield return null;
    }

    [UnityTest]
    public IEnumerator EarlierBossListener_RestartsWithoutBindingOldBoss()
    {
        var game = GamePlayController.Instance;
        var spawner = Object.FindAnyObjectByType<ZombieSpawner>();
        spawner.BossSpawned += _ => game.RestartLevel();
        Assert.That(game.TryStartLevel(out string error), Is.True, error);
        game.OnUpdate();
        for (int i = 0; i < 3; i++)
        {
            spawner.UpdateRunSchedule(135f);
            yield return null;
        }
        Assert.That(spawner.CurrentWaveNumber, Is.EqualTo(1));
        Assert.That(game.ActiveBossStats, Is.Null);
        Assert.That(spawner.AliveCount, Is.Zero);
    }

    [UnityTest]
    public IEnumerator PreparingCarrier_EndsRunWithoutCommittingOrActivatingOldInstance()
    {
        var game = GamePlayController.Instance;
        Assert.That(game.TryStartLevel(out string error), Is.True, error);
        game.OnUpdate();
        var spawner = Object.FindAnyObjectByType<ZombieSpawner>();
        var prefab = LevelManager.Instance.CurrentLevel.NamedEncounters[0].Prefab;
        var candidate = ObjectPooling.Instance.AcquireInactive(prefab.gameObject, spawner.transform);
        ZombieStats stats = candidate.GetComponent<ZombieStats>();
        bool endedDuringPreparation = false;
        void StopDuringPreparation(float health, float maximum)
        {
            stats.HealthChanged -= StopDuringPreparation;
            endedDuringPreparation = !candidate.activeSelf;
            spawner.EndRun();
        }
        stats.HealthChanged += StopDuringPreparation;
        spawner.UpdateRunSchedule(30f);
        Assert.That(endedDuringPreparation, Is.True);
        Assert.That(spawner.IsRunning, Is.False);
        Assert.That(spawner.AliveCount, Is.Zero);
        Assert.That(candidate.activeSelf, Is.False);
        yield return null;
    }
}

public class WaveTimelineCaptureTests : ScopeBTestFixture
{
    [UnityTest]
    public IEnumerator BossApproach_ReadyBossEntersCameraWithWaveTenHud()
    {
        var game = GamePlayController.Instance;
        Assert.That(game.TryStartLevel(out string error), Is.True, error);
        game.OnUpdate();
        UIManager.Instance.ShowScreen(ScreenType.Gameplay);
        var spawner = Object.FindAnyObjectByType<ZombieSpawner>();
        Vector3 center = game.Player.transform.position;
        Assert.That(NavMesh.SamplePosition(center + new Vector3(2.5f, 0f, -5.5f),
            out NavMeshHit approach, 0.5f, NavMesh.AllAreas), Is.True);
        Assert.That(Vector3.Distance(approach.position, center), Is.GreaterThan(5f));
        // Only this disposable map instance uses a fixed approach for the portrait.
        foreach (var point in LevelManager.Instance.CurrentMap.ZombieSpawnPoints)
            point.position = approach.position;
        typeof(GamePlayController).GetField("m_remainingTime", BindingFlags.Instance | BindingFlags.NonPublic)
            .SetValue(game, 45f);
        ZombieController boss = null;
        spawner.BossSpawned += ready => boss = ready;
        float deadline = Time.time + 12f;
        while (Time.time < deadline)
        {
            game.OnUpdate();
            foreach (var carrier in Object.FindObjectsByType<ZombieController>())
            {
                if (carrier.IsSpawnReady && carrier.Stats.IsAlive && carrier.Stats.Data.GuaranteedGunDrop != null)
                    carrier.Stats.TakeDamage(new DamageInfo(10000f, carrier.transform.position, Vector3.forward, 0f, null));
            }
            yield return null;
            if (boss != null && Vector3.Distance(boss.transform.position, center) < 3.2f)
                break;
        }
        Assert.That(boss, Is.Not.Null);
        Assert.That(boss.IsSpawnReady, Is.True);
        Assert.That(boss.Stats, Is.SameAs(game.ActiveBossStats));
        Assert.That(Vector3.Distance(boss.transform.position, center), Is.LessThan(3.2f));
        var hud = new SerializedObject(game.OnGetUIIngame());
        Assert.That(((TMPro.TMP_Text)hud.FindProperty("m_waveText").objectReferenceValue).text, Is.EqualTo("Wave 10/10"));
        Assert.That(((TMPro.TMP_Text)hud.FindProperty("m_killText").objectReferenceValue).text, Is.EqualTo("Kills 2"));
        Vector3 viewport = Camera.main.WorldToViewportPoint(boss.GetComponent<CapsuleCollider>().bounds.center);
        Assert.That(viewport.x, Is.InRange(0.15f, 0.85f));
        Assert.That(viewport.y, Is.InRange(0.15f, 0.85f));
        Assert.That(viewport.z, Is.Positive);
        string path = ".verification/scope-b/task06-approach-" + DateTime.UtcNow.ToString("yyyyMMddHHmmssfff") + "-BossBrute.png";
        yield return new WaitForEndOfFrame();
        Texture2D image = ScreenCapture.CaptureScreenshotAsTexture();
        try
        {
            File.WriteAllBytes(path, image.EncodeToPNG());
            Debug.Log($"TASK06_BOSS_APPROACH {path} at {boss.transform.position}, viewport {viewport}, HP {boss.Stats.CurrentHealth}, timer {game.RemainingTime:F2}s.");
        }
        finally
        {
            Object.Destroy(image);
        }
    }

    [UnityTest, Timeout(900000)]
    public IEnumerator Playing_RealClockReachesAllPhasesAndNamedEncounters()
    {
        var game = GamePlayController.Instance;
        Assert.That(game.TryStartLevel(out string error), Is.True, error);
        game.OnUpdate();
        UIManager.Instance.ShowScreen(ScreenType.Gameplay);
        var spawner = Object.FindAnyObjectByType<ZombieSpawner>();
        var phases = new List<int> { spawner.CurrentWaveNumber };
        var seen = new HashSet<string>();
        var moving = new HashSet<string>();
        var portraits = new HashSet<string>();
        var pad = InputSystem.AddDevice<Gamepad>();
        var player = game.Player;
        Vector3 center = player.transform.position;
        float nextObservation = 0f;
        Vector2 aim = Vector2.zero;
        float angle = 0f;
        int safetyHeals = 0;
        int peakLiving = 0;
        string stem = ".verification/scope-b/task06-live-" + DateTime.UtcNow.ToString("yyyyMMddHHmmssfff");
        string log = stem + ".txt";
        File.WriteAllText(log, "Real gameplay time, timeScale=1; circular gamepad movement and aim assist. Safety heals counted below.\n");
        spawner.WaveChanged += wave =>
        {
            phases.Add(wave);
            File.AppendAllText(log, $"Wave {wave} at {180f - game.RemainingTime:F2}s, alive {spawner.AliveCount}, HP {player.Stats.CurrentHealth}, kills {game.KillCount}\n");
        };
        try
        {
            player.GetComponent<PlayerInput>().SwitchCurrentControlScheme("GamePad", pad);
            Assert.That(Time.timeScale, Is.EqualTo(1f));
            while (game.IsRunActive)
            {
                float elapsed = 180f - game.RemainingTime;
                if (elapsed >= nextObservation)
                {
                    nextObservation = elapsed + 0.25f;
                    peakLiving = Mathf.Max(peakLiving, spawner.AliveCount);
                    float closest = float.PositiveInfinity;
                    foreach (var zombie in Object.FindObjectsByType<ZombieController>())
                    {
                        if (!zombie.IsSpawnReady || !zombie.Stats.IsAlive)
                            continue;
                        string kind = zombie.Stats.Data.name;
                        if (seen.Add(kind))
                        {
                            var agent = zombie.GetComponent<NavMeshAgent>();
                            var capsule = zombie.GetComponent<CapsuleCollider>();
                            var model = zombie.transform.Find("Zombie");
                            File.AppendAllText(log, $"{kind} ready at {elapsed:F2}s wave {spawner.CurrentWaveNumber}, speed {agent.speed:F2}, agent radius {agent.radius:F2}, capsule height {capsule.bounds.size.y:F2}, model scale {model.lossyScale}\n");
                        }
                        if (!moving.Contains(kind))
                        {
                            var agent = zombie.GetComponent<NavMeshAgent>();
                            var animator = zombie.GetComponent<Animator>();
                            if (agent.velocity.magnitude > 0.5f && moving.Add(kind))
                                File.AppendAllText(log, $"{kind} locomotion at {elapsed:F2}s velocity {agent.velocity.magnitude:F2}m/s, playback {animator.GetFloat("movementPlaybackSpeed"):F2}\n");
                        }
                        Vector3 offset = zombie.transform.position - player.transform.position;
                        Vector3 viewport = Camera.main.WorldToViewportPoint(zombie.transform.position + Vector3.up);
                        if (viewport.z > 0f && viewport.x > 0.13f && viewport.x < 0.87f &&
                            viewport.y > 0.22f && viewport.y < 0.78f && offset.sqrMagnitude < 49f && portraits.Add(kind))
                        {
                            string path = stem + "-" + kind + ".png";
                            ScreenCapture.CaptureScreenshot(path);
                            File.AppendAllText(log, $"Game view {kind} at {elapsed:F2}s viewport ({viewport.x:F2}, {viewport.y:F2}) distance {offset.magnitude:F2}m: {path}\n");
                        }
                        if (offset.sqrMagnitude < closest)
                        {
                            closest = offset.sqrMagnitude;
                            aim = new Vector2(offset.x, offset.z).normalized;
                        }
                    }
                    if (player.ActiveWeapon.AmmoInMagazine == 0)
                        player.onReloadGun();
                }
                Vector3 waypoint = center + new Vector3(8f * Mathf.Cos(angle), 0f, 6f * Mathf.Sin(angle));
                Vector3 direction = waypoint - player.transform.position;
                if (direction.x * direction.x + direction.z * direction.z < 2.25f)
                    angle += Mathf.PI / 4f;
                InputSystem.QueueStateEvent(pad, new GamepadState
                {
                    leftStick = new Vector2(direction.x, direction.z).normalized,
                    rightStick = aim
                });
                if (player.Stats.CurrentHealth < 50f)
                {
                    player.Stats.RestoreFullHealth();
                    safetyHeals++;
                }
                game.OnUpdate();
                yield return null;
            }
            File.AppendAllText(log, $"Elapsed {180f - game.RemainingTime:F2}s Win {game.LastRunResult.isWin}, kills {game.KillCount}, peak living {peakLiving}, safety heals {safetyHeals}\n");
            Assert.That(game.LastRunResult.isWin, Is.True);
            Assert.That(phases, Is.EqualTo(Enumerable.Range(1, 10)));
            Assert.That(seen, Is.EquivalentTo(new[] { "Walker", "Runner", "Tank", "RifleCarrier", "ShotgunCarrier", "BossBrute" }));
        }
        finally
        {
            InputSystem.RemoveDevice(pad);
        }
    }
}
#endif
