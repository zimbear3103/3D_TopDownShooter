#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

public class BossStompTests : BossEncounterTestFixture
{
    [UnityTest]
    public IEnumerator TryValidate_BossEncounterUsesNormalZombie_RejectsMissingStomp()
    {
        StartEncounterRun();
        var level = Object.Instantiate(LevelManager.Instance.CurrentLevel);
        try
        {
            var serialized = new SerializedObject(level);
            SerializedProperty encounters = serialized.FindProperty("m_namedEncounters");
            int bossIndex = 0;
            while (bossIndex < level.NamedEncounters.Count && level.NamedEncounters[bossIndex].Id != "boss")
                bossIndex++;
            Assert.That(bossIndex, Is.LessThan(encounters.arraySize));

            var normalPrefab = level.Waves[0].ZombieGroups[0].ZombiePrefab;
            encounters.GetArrayElementAtIndex(bossIndex).FindPropertyRelative("m_prefab").objectReferenceValue =
                normalPrefab.GetComponent<ZombieController>();
            serialized.ApplyModifiedPropertiesWithoutUndo();

            Assert.That(level.TryValidate(out string error), Is.False, "A plain zombie cannot serve as the named boss.");
            Assert.That(error, Does.Contain("boss").IgnoreCase);
        }
        finally
        {
            Object.Destroy(level);
        }
        yield return null;
    }

    [UnityTest]
    public IEnumerator TickAttack_InsideAndOnTheXZBoundary_DealOneHit()
    {
        yield return SpawnBoss();
        var stomp = new StompApi(Boss);
        var target = Game.Player.Stats;

        foreach (float distance in new[] { 2f, 3f })
        {
            target.RestoreFullHealth();
            PutPlayerAt(distance, 4f);
            stomp.Reset(target);

            Assert.That(stomp.Tick(0.01f), Is.True, $"Start range {distance}m in XZ.");
            Assert.That(stomp.IsWindingUp, Is.True);
            Assert.That(stomp.Tick(0.6f), Is.True);
            Assert.That(target.CurrentHealth, Is.EqualTo(100f));
            Boss.OnAttackHit();
            Boss.OnAttackHit();
            Assert.That(target.CurrentHealth, Is.EqualTo(100f), "Normal melee animation events cannot resolve a stomp.");
            Assert.That(stomp.Tick(0.6f), Is.False);
            Assert.That(stomp.IsWindingUp, Is.False);
            Boss.OnAttackHit();
            stomp.Tick(0.01f);
            Assert.That(target.CurrentHealth, Is.EqualTo(75f), $"One stomp at {distance}m in XZ.");
        }
    }

    [UnityTest]
    public IEnumerator TickAttack_OutsideStartRange_DoesNotBeginWindUp()
    {
        yield return SpawnBoss();
        var stomp = new StompApi(Boss);
        PutPlayerAt(3.01f);

        Assert.That(stomp.Tick(0.01f), Is.False);
        Assert.That(stomp.IsWindingUp, Is.False);
        Assert.That(Game.Player.Stats.CurrentHealth, Is.EqualTo(100f));
    }

    [UnityTest]
    public IEnumerator TickAttack_PlayerLeavesOriginalDisk_MissesAndStartsSixSecondCooldown()
    {
        yield return SpawnBoss();
        var stomp = new StompApi(Boss);
        Vector3 center = Boss.transform.position;
        PutPlayerAt(2f);
        Assert.That(stomp.Tick(0.01f), Is.True);

        // Move both transforms without a frame between them. The stored XZ disk must remain at its start position.
        Boss.transform.position = center + 2f * Vector3.right;
        Game.Player.transform.position = center + 3.25f * Vector3.right;
        Assert.That(stomp.Tick(1.2f), Is.False);
        Assert.That(Game.Player.Stats.CurrentHealth, Is.EqualTo(100f));

        Assert.That(stomp.Tick(5.9f), Is.False);
        Assert.That(stomp.IsWindingUp, Is.False);
        Assert.That(stomp.Tick(0.11f), Is.True);
        Assert.That(stomp.IsWindingUp, Is.True);
    }

    [UnityTest]
    public IEnumerator TickAttack_CoverInsideDisk_DoesNotBlockDamage()
    {
        yield return SpawnBoss();
        var stomp = new StompApi(Boss);
        PutPlayerAt(2f);
        var cover = new GameObject("Stomp cover");
        try
        {
            cover.transform.position = Boss.transform.position + new Vector3(1f, 0.5f, 0f);
            var collider = cover.AddComponent<BoxCollider>();
            collider.size = new Vector3(0.3f, 2f, 2f);
            Physics.SyncTransforms();
            var attackLine = new Ray(Boss.transform.position + Vector3.up * 0.5f, Vector3.right);
            Assert.That(collider.Raycast(attackLine, out _, 1.5f), Is.True);

            Assert.That(stomp.Tick(0.01f), Is.True);
            Assert.That(stomp.Tick(1.2f), Is.False);
            Assert.That(Game.Player.Stats.CurrentHealth, Is.EqualTo(75f));
        }
        finally
        {
            Object.Destroy(cover);
        }
    }

    [UnityTest]
    public IEnumerator ApplyKnockback_DuringWindUp_BossHoldsPosition()
    {
        yield return SpawnBoss();
        var stomp = new StompApi(Boss);
        PutPlayerAt(2f);
        float deadline = Time.realtimeSinceStartup + 2f;
        while (!stomp.IsWindingUp && Time.realtimeSinceStartup < deadline)
            yield return null;
        Assert.That(stomp.IsWindingUp, Is.True, "Controller should begin winding up without a direct tick.");

        Vector3 center = Boss.transform.position;
        Assert.That(Boss.GetComponent<NavMeshAgent>().isStopped, Is.True);
        Boss.ApplyKnockback(Vector3.right, 12f);
        Boss.OnAttackHit();
        for (int i = 0; i < 3; i++)
            yield return null;

        Assert.That(stomp.IsWindingUp, Is.True);
        Assert.That(Vector3.Distance(Boss.transform.position, center), Is.LessThan(0.01f));
        Assert.That(Game.Player.Stats.CurrentHealth, Is.EqualTo(100f));
    }

    [UnityTest]
    public IEnumerator OnPause_MidWindUp_PreservesRemainingGameplayTime()
    {
        yield return SpawnBoss();
        var stomp = new StompApi(Boss);
        PutPlayerAt(2f);
        Assert.That(stomp.Tick(0.01f), Is.True);
        Assert.That(stomp.Tick(0.6f), Is.True);

        Game.OnPause();
        Assert.That(Game.IsGamePlaying, Is.False);
        yield return new WaitForSecondsRealtime(0.75f);
        Assert.That(stomp.IsWindingUp, Is.True);
        Assert.That(Game.Player.Stats.CurrentHealth, Is.EqualTo(100f));

        Game.OnResume();
        for (int i = 0; i < 4 && !Game.IsGamePlaying; i++)
            Game.OnUpdate();
        Assert.That(Game.IsGamePlaying, Is.True);
        Assert.That(Boss.GetComponent<NavMeshAgent>().isStopped, Is.True);
        Assert.That(stomp.Tick(0.59f), Is.True);
        Assert.That(Game.Player.Stats.CurrentHealth, Is.EqualTo(100f));
        Assert.That(stomp.Tick(0.02f), Is.False);
        Assert.That(Game.Player.Stats.CurrentHealth, Is.EqualTo(75f));
    }

    [UnityTest]
    public IEnumerator TakeDamage_BossDiesDuringWindUp_CancelsPendingHit()
    {
        yield return SpawnBoss();
        var stomp = new StompApi(Boss);
        PutPlayerAt(2f);
        Assert.That(stomp.Tick(0.01f), Is.True);
        Hit(Boss.Stats, 1200f);
        Hit(Boss.Stats, 1200f);

        Assert.That(stomp.IsWindingUp, Is.False);
        Assert.That(stomp.Tick(2f), Is.False);
        Assert.That(Game.Player.Stats.CurrentHealth, Is.EqualTo(100f));
        Assert.That(Game.KillCount, Is.EqualTo(1));
        Assert.That(Game.IsRunActive, Is.True);
    }

    [UnityTest]
    public IEnumerator RestartLevel_DuringWindUp_CancelsAndReusesBossReady()
    {
        yield return SpawnBoss();
        var stomp = new StompApi(Boss);
        var firstBoss = Boss;
        PutPlayerAt(2f);
        Assert.That(stomp.Tick(0.01f), Is.True);
        Assert.That(stomp.Tick(0.6f), Is.True);
        var animatorWarnings = new List<string>();
        void RecordWarning(string message, string stack, LogType type)
        {
            if (message.Contains("Can't call Animator.Update on inactive object"))
                animatorWarnings.Add(message);
        }

        Application.logMessageReceived += RecordWarning;
        try
        {
            Game.RestartLevel();
            Assert.That(firstBoss.gameObject.activeSelf, Is.False);
            Assert.That(stomp.IsWindingUp, Is.False);
            Assert.That(stomp.Tick(2f), Is.False);
            yield return ReachBossWave();
            Assert.That(Boss, Is.SameAs(firstBoss));
            var animator = Boss.GetComponentInChildren<Animator>();
            Assert.That(animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.idle"), Is.True);
            Assert.That(stomp.IsWindingUp, Is.False);
            Assert.That(Game.Player.Stats.CurrentHealth, Is.EqualTo(100f));
            PutPlayerAt(2f);
            Assert.That(stomp.Tick(0.01f), Is.True, "Pool reuse starts ready.");
            Assert.That(stomp.Tick(0.6f), Is.True, "A fresh wind-up still requires the full duration.");
            Assert.That(Game.Player.Stats.CurrentHealth, Is.EqualTo(100f));
            Assert.That(animatorWarnings, Is.Empty);
        }
        finally
        {
            Application.logMessageReceived -= RecordWarning;
        }
    }

    [UnityTest]
    public IEnumerator TickAttack_HealthCallbackReusesSameBoss_DoesNotOverwriteFreshWindUp()
    {
        yield return SpawnBoss();
        var stomp = new StompApi(Boss);
        var target = Game.Player.Stats;
        PutPlayerAt(2f);
        void ReuseBoss(float current, float max)
        {
            Boss.PrepareForPool();
            Assert.That(Boss.PrepareForSpawn(target.transform, target, true), Is.True);
            Assert.That(stomp.Tick(0.01f), Is.True);
        }

        target.HealthChanged += ReuseBoss;
        try
        {
            Assert.That(stomp.Tick(0.01f), Is.True);
            stomp.Tick(1.2f);
        }
        finally
        {
            target.HealthChanged -= ReuseBoss;
        }

        Assert.That(target.CurrentHealth, Is.EqualTo(75f));
        Assert.That(stomp.IsWindingUp, Is.True);
        Assert.That(stomp.Tick(0.6f), Is.True);
        Assert.That(target.CurrentHealth, Is.EqualTo(75f));
        Assert.That(stomp.Tick(0.6f), Is.False);
        Assert.That(target.CurrentHealth, Is.EqualTo(50f));
    }

    [UnityTest]
    public IEnumerator Update_BossStompIsLethal_ResolvesRunAsLoss()
    {
        yield return SpawnBoss();
        var target = Game.Player.Stats;
        Hit(target, 75f);
        PutPlayerAt(2f);
        float deadline = Time.realtimeSinceStartup + 4f;
        while (Game.IsRunActive && Time.realtimeSinceStartup < deadline)
            yield return null;

        Assert.That(target.CurrentHealth, Is.Zero);
        Assert.That(Game.IsRunActive, Is.False);
        Assert.That(Game.LastRunResult.isWin, Is.False);
        Assert.That(Boss.gameObject.activeSelf, Is.False);
    }

    [UnityTest]
    public IEnumerator TickPlaying_TimerExpiresWithLivingBoss_ResolvesWinAndCancelsPendingHit()
    {
        yield return SpawnBoss();
        var stomp = new StompApi(Boss);
        var target = Game.Player.Stats;
        PutPlayerAt(2f);
        Assert.That(stomp.Tick(0.01f), Is.True);
        Assert.That(stomp.Tick(1.19f), Is.True);
        Assert.That(Boss.Stats.IsAlive, Is.True);

        // The fixture disables MainStateManager, so drive the terminal gameplay tick directly.
        typeof(GamePlayController).GetField("m_remainingTime", BindingFlags.Instance | BindingFlags.NonPublic)
            .SetValue(Game, 0f);
        Game.OnUpdate();

        Assert.That(Game.LastRunResult.isWin, Is.True);
        Assert.That(Game.IsRunActive, Is.False);
        Assert.That(stomp.IsWindingUp, Is.False);
        Assert.That(stomp.Tick(0.02f), Is.False);
        Assert.That(target.CurrentHealth, Is.EqualTo(100f));
    }

    private sealed class StompApi
    {
        private readonly Behaviour m_component;
        private readonly MethodInfo m_tick;
        private readonly MethodInfo m_reset;
        private readonly PropertyInfo m_isWindingUp;

        public StompApi(ZombieController boss)
        {
            // Resolve only the new API dynamically so the tests compile and fail for the missing feature during RED.
            var type = typeof(ZombieController).Assembly.GetType("BossAoEController");
            Assert.That(type, Is.Not.Null, "BossBrute needs the dedicated BossAoEController.");
            m_component = (Behaviour)boss.GetComponent(type);
            Assert.That(m_component, Is.Not.Null, "The ready BossBrute instance has no stomp component.");
            Assert.That(m_component.enabled, Is.True);
            m_tick = type.GetMethod("TickAttack", new[] { typeof(float) });
            m_reset = type.GetMethod("ResetForSpawn", new[] { typeof(PlayerStats) });
            m_isWindingUp = type.GetProperty("IsWindingUp");
            Assert.That(m_tick, Is.Not.Null);
            Assert.That(m_reset, Is.Not.Null);
            Assert.That(m_isWindingUp, Is.Not.Null);
        }

        public bool IsWindingUp => (bool)m_isWindingUp.GetValue(m_component);
        public bool Tick(float delta) => (bool)m_tick.Invoke(m_component, new object[] { delta });
        public void Reset(PlayerStats target) => m_reset.Invoke(m_component, new object[] { target });
    }
}

public abstract class BossEncounterTestFixture : ScopeBTestFixture
{
    protected GamePlayController Game { get; private set; }
    protected ZombieController Boss { get; private set; }

    protected IEnumerator SpawnBoss()
    {
        StartEncounterRun();
        yield return ReachBossWave();
    }

    protected void StartEncounterRun()
    {
        Game = GamePlayController.Instance;
        Assert.That(Game.TryStartLevel(out string error), Is.True, error);
        Game.OnUpdate();
    }

    protected IEnumerator ReachBossWave()
    {
        Game.OnUpdate();
        Assert.That(Game.IsGamePlaying, Is.True);
        var spawner = Object.FindAnyObjectByType<ZombieSpawner>();
        Assert.That(spawner, Is.Not.Null);
        Boss = null;
        void RecordBoss(ZombieController zombie) => Boss = zombie;

        spawner.BossSpawned += RecordBoss;
        try
        {
            for (int i = 0; i < 10 && Boss == null; i++)
            {
                spawner.UpdateRunSchedule(135f);
                if (Boss == null)
                    yield return null;
            }
        }
        finally
        {
            spawner.BossSpawned -= RecordBoss;
        }

        Assert.That(Boss, Is.Not.Null, "The Wave 10 named encounter did not become ready.");
        Assert.That(Boss.IsSpawnReady, Is.True);
        Assert.That(Boss.Stats.CurrentHealth, Is.EqualTo(1200f));
        Assert.That(Boss.Stats.MaxHealth, Is.EqualTo(1200f));
    }

    protected void PutPlayerAt(float xOffset, float yOffset = 0f)
    {
        Game.Player.transform.position = Boss.transform.position + new Vector3(xOffset, yOffset, 0f);
    }

    protected static void Hit(IDamageable target, float amount)
    {
        target.TakeDamage(new DamageInfo(amount, Vector3.zero, Vector3.forward, 0f, null));
    }
}
#endif
