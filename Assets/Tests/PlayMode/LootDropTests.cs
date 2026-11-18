#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

public class LootDropTests : LootTestFixture
{
    [UnityTest]
    public IEnumerator Kill_WithRoomForOnlyOwnedPistol_DropsPistolPacket()
    {
        var player = StartRun();
        SetReserve(player.ActiveWeapon, 0);
        Kill(SpawnZombie(), 1f);

        var drops = ActiveAmmo();
        Assert.That(drops, Has.Length.EqualTo(1), "One accepted kill at 100% chance should drop Pistol ammo.");
        Assert.That(drops[0].name, Does.StartWith("PistolAmmo"));
        Assert.That(drops[0].RemainingRounds, Is.EqualTo(12));
        Assert.That(player.HasWeapon(WeaponKind.Rifle), Is.False);
        yield return null;
    }

    [UnityTest]
    public IEnumerator Kill_OwnedReserveFull_SkipsDropButCanDropOnceRoomOpens()
    {
        var player = StartRun();
        int rolls = 0;
        int selections = 0;
        Loot.AmmoChanceRoll = () => { rolls++; return 0f; };
        Loot.AmmoKindIndex = count => { selections++; return 0; };
        SetReserve(player.ActiveWeapon, player.ActiveWeapon.ReserveCapacity);
        Kill(SpawnZombie(), 1f);
        Assert.That(ActiveAmmo(), Is.Empty);
        Assert.That(rolls, Is.EqualTo(1));
        Assert.That(selections, Is.Zero);

        SetReserve(player.ActiveWeapon, 0);
        Kill(SpawnZombie(), 1f);
        Assert.That(ActiveAmmo(), Has.Length.EqualTo(1), "A later kill should drop ammo after room opens.");
        Assert.That(rolls, Is.EqualTo(2));
        Assert.That(selections, Is.EqualTo(1));
        Assert.That(GamePlayController.Instance.KillCount, Is.EqualTo(2));
        yield return null;
    }

    [UnityTest]
    public IEnumerator Kill_HolsteredRifleOnlyHasRoom_DropsRiflePacket()
    {
        var player = StartRun();
        var pistol = player.ActiveWeapon;
        SetReserve(pistol, pistol.ReserveCapacity);
        Assert.That(player.TryCollectWeapon(WeaponData("Rifle")), Is.True);
        SetReserve(player.ActiveWeapon, 0);
        player.SwitchWeapon();
        Assert.That(player.ActiveWeapon, Is.SameAs(pistol));

        Kill(SpawnZombie(), 1f);

        var drops = ActiveAmmo();
        Assert.That(drops, Has.Length.EqualTo(1), "Holstered Rifle should be eligible.");
        Assert.That(drops[0].name, Does.StartWith("RifleAmmo"));
        Assert.That(drops[0].RemainingRounds, Is.EqualTo(12));
        yield return null;
    }

    [UnityTest]
    public IEnumerator Kill_ThreeOwnedKinds_RollsOncePerKillAndUsesExclusiveThreshold()
    {
        var player = StartRun();
        SetReserve(player.ActiveWeapon, 0);
        Assert.That(player.TryCollectWeapon(WeaponData("Rifle")), Is.True);
        SetReserve(player.ActiveWeapon, 0);
        Assert.That(player.TryCollectWeapon(WeaponData("Shotgun")), Is.True);
        SetReserve(player.ActiveWeapon, 0);
        int rollCalls = 0;
        int kindCalls = 0;
        float roll = 0.24999f;
        Loot.AmmoChanceRoll = () => { rollCalls++; return roll; };
        Loot.AmmoKindIndex = count =>
        {
            kindCalls++;
            Assert.That(count, Is.EqualTo(3));
            return 2;
        };

        Kill(SpawnZombie(), 0.25f);
        Assert.That(rollCalls, Is.EqualTo(1));
        Assert.That(kindCalls, Is.EqualTo(1));
        var drops = ActiveAmmo();
        Assert.That(drops, Has.Length.EqualTo(1));
        Assert.That(drops[0].name, Does.StartWith("ShotgunAmmo"));
        Assert.That(drops[0].RemainingRounds, Is.EqualTo(3));

        roll = 0.25f;
        Kill(SpawnZombie(), 0.25f);
        Assert.That(rollCalls, Is.EqualTo(2));
        Assert.That(kindCalls, Is.EqualTo(1));
        Assert.That(ActiveAmmo(), Is.EqualTo(drops));
        yield return null;
    }

    [UnityTest]
    public IEnumerator Kill_TwoEnemiesInSameFrame_ActivatesTwoIndependentInstances()
    {
        var player = StartRun();
        SetReserve(player.ActiveWeapon, 0);
        var first = SpawnZombie();
        var second = SpawnZombie();
        Vector3 firstPosition = first.transform.position;
        Vector3 secondPosition = second.transform.position;
        Kill(first, 1f);
        Kill(second, 1f);

        var drops = ActiveAmmo();
        Assert.That(drops, Has.Length.EqualTo(2));
        Assert.That(drops[0], Is.Not.SameAs(drops[1]));
        Assert.That(drops.Any(drop => Vector3.Distance(drop.transform.position, firstPosition) < 0.001f),
            Is.True, $"No drop at the first death position {firstPosition:F5}.");
        Assert.That(drops.Any(drop => Vector3.Distance(drop.transform.position, secondPosition) < 0.001f),
            Is.True, $"No drop at the second death position {secondPosition:F5}.");
        Assert.That(drops[0].transform.IsChildOf(LevelManager.Instance.CurrentMap.transform), Is.False);
        Assert.That(drops[1].transform.IsChildOf(LevelManager.Instance.CurrentMap.transform), Is.False);
        Assert.That(GamePlayController.Instance.KillCount, Is.EqualTo(2));
        yield return null;
    }

    [UnityTest]
    public IEnumerator Kill_Carrier_DropsGuaranteedGunAndOnlyAlreadyOwnedAmmo()
    {
        var player = StartRun();
        var rifle = WeaponData("Rifle");
        SetReserve(player.ActiveWeapon, 1);
        Loot.AmmoKindIndex = count =>
        {
            Assert.That(count, Is.EqualTo(1));
            return 0;
        };
        Kill(SpawnZombie(), 1f, rifle);
        Assert.That(player.HasWeapon(WeaponKind.Rifle), Is.False);
        Assert.That(ActiveAmmo(), Has.Length.EqualTo(1));
        Assert.That(ActiveAmmo()[0].name, Does.StartWith("PistolAmmo"));
        var guns = ActiveDynamicGuns();
        Assert.That(guns, Has.Length.EqualTo(1));
        var gun = guns[0];
        gun.transform.position = player.transform.position + Vector3.right * 2.1f;
        UIManager.Instance.ShowScreen(ScreenType.Gameplay);
        yield return null;
        yield return null;
        ScreenCapture.CaptureScreenshot(".verification/scope-b/task03-dynamic-rifle.png");
        yield return null;
        gun.transform.position = player.transform.position;
        Physics.SyncTransforms();
        yield return new WaitForFixedUpdate();
        yield return new WaitForFixedUpdate();
        Assert.That(gun.gameObject.activeSelf, Is.False, "The live player collector should collect the tagged dynamic gun.");
        Assert.That(player.ActiveWeapon.Data, Is.SameAs(rifle));
        Assert.That(GamePlayController.Instance.KillCount, Is.EqualTo(1));

        Kill(SpawnZombie(), 0f, rifle);
        Assert.That(ActiveDynamicGuns(), Has.Length.EqualTo(1));
        Assert.That(ActiveAmmo(), Has.Length.EqualTo(1));
        yield return null;
    }

    [UnityTest]
    public IEnumerator Kill_ZeroChanceBossData_SkipsRollAndKeepsRunPlaying()
    {
        var player = StartRun();
        SetReserve(player.ActiveWeapon, 0);
        Loot.AmmoChanceRoll = () => throw new AssertionException("Zero chance must skip the chance roll.");
        Loot.AmmoKindIndex = _ => throw new AssertionException("Zero chance must skip kind selection.");

        Kill(SpawnZombie(), 0f);
        Assert.That(ActiveAmmo(), Is.Empty);
        Assert.That(ActiveDynamicGuns(), Is.Empty);
        Assert.That(GamePlayController.Instance.KillCount, Is.EqualTo(1));
        Assert.That(GamePlayController.Instance.GameState, Is.EqualTo(GamePlayController.GameStateType.Playing));
        Assert.That(GamePlayController.Instance.RemainingTime, Is.EqualTo(180f));
        yield return null;
    }

    [UnityTest]
    public IEnumerator Kill_RestartInsideKindCallback_SuppressesBothOldDrops()
    {
        var player = StartRun();
        SetReserve(player.ActiveWeapon, 0);
        Loot.AmmoKindIndex = count =>
        {
            Assert.That(count, Is.EqualTo(1));
            GamePlayController.Instance.RestartLevel();
            GamePlayController.Instance.OnUpdate();
            return 0;
        };
        Kill(SpawnZombie(), 1f, WeaponData("Rifle"), expectDeadAfterCallback: false);

        Assert.That(GamePlayController.Instance.Player, Is.Not.SameAs(player));
        Assert.That(GamePlayController.Instance.Player.CanAct, Is.True);
        Assert.That(GamePlayController.Instance.KillCount, Is.Zero);
        Assert.That(ActiveAmmo(), Is.Empty);
        Assert.That(ActiveDynamicGuns(), Is.Empty);
        yield return null;
    }

    [UnityTest]
    public IEnumerator Kill_EarlierSubscriberRestarts_OldMulticastCannotAffectNewRun()
    {
        var spawner = Object.FindAnyObjectByType<ZombieSpawner>();
        void Restart(ZombieController _)
        {
            spawner.ZombieKilled -= Restart;
            GamePlayController.Instance.RestartLevel();
            GamePlayController.Instance.OnUpdate();
            SetReserve(GamePlayController.Instance.Player.ActiveWeapon, 0);
        }
        spawner.ZombieKilled += Restart;
        var player = StartRun();
        Loot.AmmoChanceRoll = () => throw new AssertionException("A stale kill reached the new run.");
        SetReserve(player.ActiveWeapon, 0);

        Kill(SpawnZombie(), 1f, WeaponData("Rifle"), expectDeadAfterCallback: false);

        Assert.That(GamePlayController.Instance.Player, Is.Not.SameAs(player));
        Assert.That(GamePlayController.Instance.KillCount, Is.Zero);
        Assert.That(ActiveAmmo(), Is.Empty);
        Assert.That(ActiveDynamicGuns(), Is.Empty);
        Loot.AmmoChanceRoll = () => 0f;
        Kill(SpawnZombie(), 1f);
        Assert.That(GamePlayController.Instance.KillCount, Is.EqualTo(1));
        Assert.That(ActiveAmmo(), Has.Length.EqualTo(1));
        yield return null;
    }

    [UnityTest]
    public IEnumerator Shotgun_MultiplePelletImpacts_KillsAndRollsOnlyOnce()
    {
        var player = StartRun();
        Assert.That(player.TryCollectWeapon(WeaponData("Shotgun")), Is.True);
        var weapon = player.ActiveWeapon;
        SetReserve(weapon, 0);
        var zombie = SpawnZombie();
        SetLootData(zombie, 1f);
        int rollCalls = 0;
        Loot.AmmoChanceRoll = () => { rollCalls++; return 0f; };
        FireShotgunAt(weapon, zombie);
        Assert.That(GamePlayController.Instance.KillCount, Is.EqualTo(1));
        Assert.That(rollCalls, Is.EqualTo(1));
        Assert.That(ActiveAmmo(), Has.Length.EqualTo(1));
        yield return null;
    }

    [UnityTest]
    public IEnumerator Kill_NormalDataWithProductionRng_RecordsLiveAmmoDrops()
    {
        var player = StartRun(forceAmmoRoll: false);
        var pistol = player.ActiveWeapon;
        SetReserve(pistol, 0);
        Assert.That(player.TryCollectWeapon(WeaponData("Shotgun")), Is.True);
        var shotgun = player.ActiveWeapon;
        SetReserve(shotgun, shotgun.ReserveCapacity);
        int drops = 0;
        int shotgunKillPackets = 0;
        const int trialCount = 16;
        for (int i = 0; i < trialCount; i++)
        {
            var zombie = SpawnZombie();
            Assert.That(zombie.Stats.Data.AmmoDropChance, Is.EqualTo(0.25f));
            if (i == 0)
                FireShotgunAt(shotgun, zombie);
            else
                zombie.Stats.TakeDamage(new DamageInfo(zombie.Stats.CurrentHealth, zombie.transform.position, Vector3.forward, 0f, null));
            var livePickups = ActiveAmmo();
            if (i == 0)
                shotgunKillPackets = livePickups.Length;
            if (livePickups.Length == 0)
                continue;

            Assert.That(livePickups, Has.Length.EqualTo(1));
            drops++;
            Assert.That(livePickups[0].TryCollect(player), Is.EqualTo(12));
            SetReserve(pistol, 0);
        }
        Assert.That(GamePlayController.Instance.KillCount, Is.EqualTo(trialCount));
        Debug.Log($"TASK03_NATURAL_RNG kills={trialCount} shotgunKillPackets={shotgunKillPackets} packets={drops} roundsAccepted={drops * 12} active={ActiveAmmo().Length}");
        yield return null;
    }

    private static void FireShotgunAt(WeaponController weapon, ZombieController zombie)
    {
        typeof(WeaponController).GetField("m_spreadAngle", m_instanceFlags).SetValue(weapon, 0f);
        typeof(WeaponController).GetField("m_damage", m_instanceFlags).SetValue(weapon, 10f);
        Vector3 center = zombie.GetComponent<Collider>().bounds.center;
        zombie.Stats.TakeDamage(new DamageInfo(zombie.Stats.CurrentHealth - 25f, center, Vector3.forward, 0f, null));
        int impacts = 0;
        zombie.Stats.Damaged += _ => impacts++;
        Assert.That(weapon.TryFire(Vector3.forward, Time.time), Is.True);
        var pellets = Object.FindObjectsByType<BulletBehaviour>();
        Assert.That(pellets, Has.Length.EqualTo(weapon.Data.PelletCount));

        // Align the launched pellets close to the target to control the raycast geometry.
        Vector3 pelletStart = center - Vector3.forward * 0.8f;
        foreach (var pellet in pellets)
        {
            pellet.transform.position = pelletStart;
            typeof(ProjectileBehaviour).GetField("m_checkMuzzleObstruction", m_instanceFlags).SetValue(pellet, false);
            pellet.Simulate(0.1f);
        }
        Assert.That(impacts, Is.GreaterThan(1));
        Assert.That(zombie.Stats.IsDead, Is.True);
    }
}

public abstract class LootTestFixture : ScopeBTestFixture
{
    protected const BindingFlags m_instanceFlags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    private readonly List<ZombieScriptableObject> m_enemyData = new List<ZombieScriptableObject>();
    protected static LootDropController Loot => Object.FindAnyObjectByType<LootDropController>();

    [TearDown]
    public void DestroyEnemyData()
    {
        foreach (var data in m_enemyData)
            Object.Destroy(data);
        m_enemyData.Clear();
    }

    protected static PlayerController StartRun(bool forceAmmoRoll = true)
    {
        var game = GamePlayController.Instance;
        Assert.That(game.TryStartLevel(out string error), Is.True, error);
        game.OnUpdate();
        Assert.That(game.Player.CanAct, Is.True);
        if (forceAmmoRoll)
            Loot.AmmoChanceRoll = () => 0f;
        return game.Player;
    }

    protected static void SetReserve(WeaponController weapon, int value)
    {
        typeof(WeaponController).GetField("m_reserveAmmo", m_instanceFlags).SetValue(weapon, value);
    }

    protected static WeaponScriptableObject WeaponData(string name)
    {
        return AssetDatabase.LoadAssetAtPath<WeaponScriptableObject>($"Assets/ZombieWar/ScriptableObjects/{name}.asset");
    }

    protected static ZombieController SpawnZombie()
    {
        var spawner = Object.FindAnyObjectByType<ZombieSpawner>();
        var activeZombies = (List<ZombieController>)typeof(ZombieSpawner).GetField("m_activeZombies", m_instanceFlags).GetValue(spawner);
        int previousCount = activeZombies.Count;
        typeof(ZombieSpawner).GetMethod("TrySpawnNextZombie", m_instanceFlags).Invoke(spawner, null);
        Assert.That(activeZombies.Count, Is.EqualTo(previousCount + 1), "The live test spawner could not place a zombie.");
        return activeZombies[previousCount];
    }

    protected void SetLootData(ZombieController zombie, float chance, WeaponScriptableObject gun = null)
    {
        var data = Object.Instantiate(AssetDatabase.LoadAssetAtPath<ZombieScriptableObject>("Assets/ZombieWar/ScriptableObjects/NormalZombie.asset"));
        m_enemyData.Add(data);
        typeof(ZombieScriptableObject).GetField("m_ammoDropChance", m_instanceFlags).SetValue(data, chance);
        typeof(ZombieScriptableObject).GetField("m_guaranteedGunDrop", m_instanceFlags).SetValue(data, gun);
        typeof(ZombieStats).GetField("m_zombieData", m_instanceFlags).SetValue(zombie.Stats, data);
    }

    protected void Kill(ZombieController zombie, float chance, WeaponScriptableObject gun = null,
        bool expectDeadAfterCallback = true)
    {
        SetLootData(zombie, chance, gun);
        zombie.Stats.TakeDamage(new DamageInfo(zombie.Stats.CurrentHealth, zombie.transform.position, Vector3.forward, 0f, null));
        if (expectDeadAfterCallback)
            Assert.That(zombie.Stats.IsDead, Is.True);
    }

    protected static AmmoPickup[] ActiveAmmo() => Object.FindObjectsByType<AmmoPickup>();

    protected static WeaponPickup[] ActiveDynamicGuns() => Loot.GetComponentsInChildren<WeaponPickup>();
}
#endif
