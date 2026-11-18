#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

public class PickupLifecycleTests : LootTestFixture
{
    [UnityTest]
    public IEnumerator AmmoTrigger_HolsteredRifle_CollectsWithoutSwitching()
    {
        var player = StartRun();
        var pistol = player.ActiveWeapon;
        Assert.That(player.TryCollectWeapon(WeaponData("Rifle")), Is.True);
        var rifle = player.ActiveWeapon;
        SetReserve(rifle, 0);
        player.SwitchWeapon();

        PlaceAmmoAtPlayer(player, WeaponKind.Rifle, 12);
        yield return new WaitForFixedUpdate();
        yield return new WaitForFixedUpdate();

        Assert.That(rifle.ReserveAmmo, Is.EqualTo(12), "The overlap should fill the holstered Rifle reserve.");
        Assert.That(player.ActiveWeapon, Is.SameAs(pistol));
    }

    [UnityTest]
    public IEnumerator AmmoTrigger_FullAtEnter_RetriesWhileStillOverlapping()
    {
        var player = StartRun();
        var pistol = player.ActiveWeapon;
        SetReserve(pistol, pistol.ReserveCapacity);
        var pickup = PlaceAmmoAtPlayer(player, WeaponKind.Pistol, 12);
        yield return new WaitForFixedUpdate();
        yield return new WaitForFixedUpdate();
        Assert.That(pickup.gameObject.activeSelf, Is.True, "A full reserve must leave the pickup in place.");
        Assert.That(pickup.RemainingRounds, Is.EqualTo(12));

        SetReserve(pistol, 0);
        yield return new WaitForFixedUpdate();
        yield return new WaitForFixedUpdate();

        Assert.That(pistol.ReserveAmmo, Is.EqualTo(12), "Trigger Stay should collect when reserve room opens.");
        Assert.That(pickup.gameObject.activeSelf, Is.False);
    }

    [UnityTest]
    public IEnumerator AmmoTrigger_PartialRoom_AcceptsOnlyRoomAndKeepsRemainder()
    {
        var player = StartRun();
        var pistol = player.ActiveWeapon;
        SetReserve(pistol, 23);
        var pickup = PlaceAmmoAtPlayer(player, WeaponKind.Pistol, 12);
        yield return new WaitForFixedUpdate();
        yield return new WaitForFixedUpdate();

        Assert.That(pistol.ReserveAmmo, Is.EqualTo(24), "One round should fill the last reserve slot.");
        Assert.That(pickup.gameObject.activeSelf, Is.True);
        Assert.That(pickup.RemainingRounds, Is.EqualTo(11));
    }

    [UnityTest]
    public IEnumerator AmmoTrigger_UnownedKind_KeepsPacketUntilPlayerOwnsTheGun()
    {
        var player = StartRun();
        var pistol = player.ActiveWeapon;
        SetReserve(pistol, 0);
        var pickup = PlaceAmmoAtPlayer(player, WeaponKind.Rifle, 12);
        yield return new WaitForFixedUpdate();
        yield return new WaitForFixedUpdate();
        Assert.That(pistol.ReserveAmmo, Is.Zero);
        Assert.That(pickup.TryCollect(player), Is.Zero);
        Assert.That(pickup.RemainingRounds, Is.EqualTo(12));
        Assert.That(pickup.gameObject.activeSelf, Is.True);

        Assert.That(player.TryCollectWeapon(WeaponData("Rifle")), Is.True);
        SetReserve(player.ActiveWeapon, 0);
        yield return new WaitForFixedUpdate();
        yield return new WaitForFixedUpdate();
        Assert.That(player.ActiveWeapon.ReserveAmmo, Is.EqualTo(12));
        Assert.That(pickup.gameObject.activeSelf, Is.False);
    }

    [UnityTest]
    public IEnumerator AmmoLifetime_PauseThenThirtyGameplaySeconds_ExpiresTheDrop()
    {
        var player = StartRun();
        var game = GamePlayController.Instance;
        SetReserve(player.ActiveWeapon, 0);
        Loot.UpdateRunTime(8f);
        Kill(SpawnZombie(), 1f, WeaponData("Rifle"));
        var pickup = ActiveAmmo().Single();
        var gun = ActiveDynamicGuns().Single();
        Loot.UpdateRunTime(37.999f);
        game.OnPause();
        game.OnUpdate();
        game.OnUpdate();
        Assert.That(game.GameState, Is.EqualTo(GamePlayController.GameStateType.Pause));
        Assert.That(Time.timeScale, Is.Zero);
        float pausedRemaining = game.RemainingTime;
        yield return new WaitForSecondsRealtime(0.1f);
        game.OnUpdate();
        Assert.That(game.RemainingTime, Is.EqualTo(pausedRemaining));
        Assert.That(pickup.TryCollect(player), Is.Zero);
        Assert.That(pickup.RemainingRounds, Is.EqualTo(12));
        Assert.That(pickup.gameObject.activeSelf, Is.True);

        game.OnResume();
        game.OnUpdate();
        game.OnUpdate();
        Loot.UpdateRunTime(38f);
        Assert.That(pickup.gameObject.activeSelf, Is.False);
        Assert.That(pickup.RemainingRounds, Is.Zero);
        Assert.That(gun.gameObject.activeSelf, Is.True);
    }

    [UnityTest]
    public IEnumerator Resolve_TimerEndsWithLivingEnemy_DespawnsLootAndWins()
    {
        var player = StartRun();
        var game = GamePlayController.Instance;
        SetReserve(player.ActiveWeapon, 0);
        Kill(SpawnZombie(), 1f, WeaponData("Rifle"));
        var unusedEnemy = SpawnZombie();
        Assert.That(unusedEnemy.Stats.IsAlive, Is.True);
        Assert.That(ActiveAmmo(), Has.Length.EqualTo(1));
        Assert.That(ActiveDynamicGuns(), Has.Length.EqualTo(1));

        typeof(GamePlayController).GetField("m_remainingTime", m_instanceFlags).SetValue(game, 0f);
        game.OnUpdate();
        Assert.That(game.LastRunResult.isWin, Is.True);
        Assert.That(game.LastRunResult.score, Is.EqualTo(1));
        Assert.That(ActiveAmmo(), Is.Empty);
        Assert.That(ActiveDynamicGuns(), Is.Empty);
        yield return null;
    }

    [UnityTest]
    public IEnumerator GunPickup_RunReset_RestoresStaticAndReusesCleanDynamicInstance()
    {
        var player = StartRun();
        var staticPickup = SpawnStaticRifle(player);
        Assert.That(staticPickup.TryCollect(player), Is.True);
        var rifle = player.ActiveWeapon;
        SetReserve(rifle, 5);

        Kill(SpawnZombie(), 0f, WeaponData("Rifle"));
        var droppedRifle = ActiveDynamicGuns().Single();
        Assert.That(droppedRifle.TryCollect(player), Is.True);
        Assert.That(player.ActiveWeapon, Is.SameAs(rifle));
        Assert.That(rifle.ReserveAmmo, Is.EqualTo(5));
        Assert.That(droppedRifle.TryCollect(player), Is.False);
        Assert.That(staticPickup.gameObject.activeSelf, Is.False);
        Assert.That(droppedRifle.gameObject.activeSelf, Is.False);

        var nextPlayer = StartRun();
        Assert.That(staticPickup.gameObject.activeSelf, Is.True);
        Assert.That(droppedRifle.gameObject.activeSelf, Is.False);
        Assert.That(droppedRifle.TryCollect(nextPlayer), Is.False);
        Kill(SpawnZombie(), 0f, WeaponData("Shotgun"));
        var droppedShotgun = ActiveDynamicGuns().Single();
        Assert.That(droppedShotgun, Is.SameAs(droppedRifle));
        Assert.That(droppedShotgun.TryCollect(nextPlayer), Is.True);
        Assert.That(nextPlayer.ActiveWeapon.Data.Kind, Is.EqualTo(WeaponKind.Shotgun));
        Assert.That(nextPlayer.HasWeapon(WeaponKind.Rifle), Is.False);
        yield return null;
    }

    [UnityTest]
    public IEnumerator StaticGunPickup_WeaponChangedPauses_ConsumesThenRestoresOnRunReset()
    {
        var player = StartRun();
        var game = GamePlayController.Instance;
        var pickup = SpawnStaticRifle(player);
        player.WeaponChanged += weapon =>
        {
            if (weapon != null && weapon.Data.Kind == WeaponKind.Rifle)
                game.OnPause();
        };

        Assert.That(pickup.TryCollect(player), Is.True);
        Assert.That(game.IsPaused, Is.True);
        Assert.That(game.Player, Is.SameAs(player));
        Assert.That(player.CanAct, Is.False);
        Assert.That(pickup.gameObject.activeSelf, Is.False, "An accepted pickup must be consumed even when equipping it pauses the run.");

        var nextPlayer = StartRun();
        Assert.That(nextPlayer, Is.Not.SameAs(player));
        Assert.That(pickup.gameObject.activeSelf, Is.True);
        yield return null;
    }

    [UnityTest]
    public IEnumerator StaticGunPickup_WeaponChangedRestarts_LeavesPickupAvailableForNewRun()
    {
        var player = StartRun();
        var game = GamePlayController.Instance;
        var pickup = SpawnStaticRifle(player);
        player.WeaponChanged += weapon =>
        {
            if (weapon != null && weapon.Data.Kind == WeaponKind.Rifle)
            {
                game.RestartLevel();
                game.OnUpdate();
            }
        };

        Assert.That(pickup.TryCollect(player), Is.True);
        Assert.That(game.Player, Is.Not.SameAs(player));
        Assert.That(pickup.gameObject.activeSelf, Is.True);
        Assert.That(pickup.TryCollect(game.Player), Is.True);
        Assert.That(pickup.gameObject.activeSelf, Is.False);
        yield return null;
    }

    [UnityTest]
    public IEnumerator GunPickup_RestartInsideWeaponChanged_OldCollectCannotReleaseReusedGun()
    {
        var player = StartRun();
        Kill(SpawnZombie(), 0f, WeaponData("Rifle"));
        var original = ActiveDynamicGuns().Single();
        PlayerController nextPlayer = null;
        player.WeaponChanged += weapon =>
        {
            if (weapon == null)
                return;

            nextPlayer = StartRun();
            Kill(SpawnZombie(), 0f, WeaponData("Shotgun"));
        };

        Assert.That(original.TryCollect(player), Is.True);
        Assert.That(nextPlayer, Is.Not.Null);
        Assert.That(ActiveDynamicGuns().Single(), Is.SameAs(original));
        Assert.That(original.TryCollect(nextPlayer), Is.True);
        Assert.That(nextPlayer.ActiveWeapon.Data.Kind, Is.EqualTo(WeaponKind.Shotgun));
        Assert.That(ActiveDynamicGuns(), Is.Empty);
        yield return null;
    }

    [UnityTest]
    public IEnumerator AmmoHud_ThreeForcedKinds_ShowsAcceptedRoundsAndReserveSeparately()
    {
        var player = StartRun();
        var game = GamePlayController.Instance;
        var hud = game.OnGetUIIngame();
        UIManager.Instance.ShowScreen(ScreenType.Gameplay);
        var hudProperties = new SerializedObject(hud);
        var feedback = (TextMeshProUGUI)hudProperties.FindProperty("m_ammoPickupText").objectReferenceValue;
        var stats = (TextMeshProUGUI)hudProperties.FindProperty("m_statsText").objectReferenceValue;
        var health = (TextMeshProUGUI)hudProperties.FindProperty("m_playerHealthText").objectReferenceValue;
        var timer = (TextMeshProUGUI)hudProperties.FindProperty("m_timerText").objectReferenceValue;
        Assert.That(feedback.gameObject.activeInHierarchy, Is.True);

        var pistol = player.ActiveWeapon;
        SetReserve(pistol, 23);
        Assert.That(player.TryCollectWeapon(WeaponData("Rifle")), Is.True);
        var rifle = player.ActiveWeapon;
        SetReserve(rifle, 49);
        Assert.That(player.TryCollectWeapon(WeaponData("Shotgun")), Is.True);
        var shotgun = player.ActiveWeapon;
        SetReserve(shotgun, 11);
        var guns = new[] { pistol, rifle, shotgun };
        var pickups = new AmmoPickup[3];
        var displayPositions = new Vector3[3];
        var camera = Camera.main.transform;
        Vector3 right = Vector3.ProjectOnPlane(camera.right, Vector3.up).normalized;
        Vector3 forward = Vector3.ProjectOnPlane(camera.forward, Vector3.up).normalized;
        for (int i = 0; i < guns.Length; i++)
        {
            int index = i;
            Loot.AmmoKindIndex = count =>
            {
                Assert.That(count, Is.EqualTo(3));
                return index;
            };
            Kill(SpawnZombie(), 1f);
            pickups[i] = ActiveAmmo().Single(item => item.name.StartsWith(guns[i].Data.Kind.ToString()));
            displayPositions[i] = player.transform.position + forward * 4f + right * ((i - 1) * 1.75f + 0.5f);
            pickups[i].transform.position = displayPositions[i];
        }
        Assert.That(ActiveAmmo(), Has.Length.EqualTo(3));
        yield return null;
        yield return null;
        ScreenCapture.CaptureScreenshot(".verification/scope-b/task03-ammo-kinds.png");
        yield return null;

        int[] accepted = { 1, 11, 1 };
        int[] remainders = { 11, 1, 2 };
        for (int i = 0; i < guns.Length; i++)
        {
            var weapon = guns[i];
            var kind = weapon.Data.Kind;
            if (player.ActiveWeapon != weapon)
                player.SwitchWeapon();
            Assert.That(player.ActiveWeapon, Is.SameAs(weapon));
            int loaded = weapon.AmmoInMagazine;
            int reserve = weapon.ReserveAmmo;
            pickups[i].transform.position = player.transform.position;
            Physics.SyncTransforms();
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            yield return null;

            Assert.That(weapon.AmmoInMagazine, Is.EqualTo(loaded));
            Assert.That(weapon.ReserveAmmo, Is.EqualTo(reserve + accepted[i]));
            Assert.That(pickups[i].RemainingRounds, Is.EqualTo(remainders[i]));
            Assert.That(feedback.text, Is.EqualTo($"Picked up {accepted[i]} {kind} ammo"));
            Assert.That(stats.text, Is.EqualTo($"{loaded}/{weapon.ReserveAmmo} Bomb: {player.BombCount}"));
            Assert.That(health.text, Is.EqualTo("Health: 100"));
            Assert.That(timer.text, Is.EqualTo("03:00"));
            Assert.That(game.KillCount, Is.EqualTo(3));
            Debug.Log($"TASK03_AMMO_HUD kind={kind} loaded={loaded} reserveBefore={reserve} reserveAfter={weapon.ReserveAmmo} accepted={accepted[i]} remaining={pickups[i].RemainingRounds}");
            pickups[i].transform.position = displayPositions[i];
            ScreenCapture.CaptureScreenshot($".verification/scope-b/task03-{kind.ToString().ToLowerInvariant()}-feedback.png");
            yield return null;
        }
    }

    private static AmmoPickup PlaceAmmoAtPlayer(PlayerController player, WeaponKind kind, int rounds)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<AmmoPickup>($"Assets/ZombieWar/Prefabs/Ingame/Loot/{kind}Ammo.prefab");
        var pickup = Object.Instantiate(prefab, player.transform.position, Quaternion.identity);
        pickup.Configure(kind, rounds, 1, null, null);
        Physics.SyncTransforms();
        return pickup;
    }

    private static WeaponPickup SpawnStaticRifle(PlayerController player)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<WeaponPickup>("Assets/ZombieWar/Prefabs/Ingame/RiflePickup.prefab");
        return Object.Instantiate(prefab, player.transform.position + Vector3.right * 10f, Quaternion.identity);
    }
}
#endif
