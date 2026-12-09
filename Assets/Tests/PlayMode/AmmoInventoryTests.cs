#if UNITY_EDITOR
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

public class AmmoInventoryTests : ScopeBTestFixture
{
    private const BindingFlags m_flags = BindingFlags.Instance | BindingFlags.NonPublic;
    private static void Reserve(WeaponController weapon, int value) => typeof(WeaponController).GetField("m_reserveAmmo", m_flags).SetValue(weapon, value);
    private static WeaponScriptableObject Data(string name) => AssetDatabase.LoadAssetAtPath<WeaponScriptableObject>("Assets/ZombieWar/ScriptableObjects/" + name + ".asset");
    private static PlayerController StartPlayer()
    {
        var game = GamePlayController.Instance;
        Assert.That(game.TryStartLevel(out var error), Is.True, error);
        game.OnUpdate();
        Assert.That(game.Player.CanAct, Is.True);
        return game.Player;
    }

    [UnityTest]
    public IEnumerator Inventory_OwnershipAndCapacity_UsesHolsteredWeapon()
    {
        var player = StartPlayer();
        var pistol = player.ActiveWeapon;
        var rifleData = Data("Rifle");
        Assert.That(player.HasWeapon(rifleData.Kind), Is.False);
        Assert.That(player.GetAmmoRoom(rifleData.Kind), Is.Zero);
        Assert.That(player.TryCollectAmmo(rifleData.Kind, 12), Is.Zero);
        Reserve(pistol, 0);
        Assert.That(pistol.ReserveCapacity, Is.EqualTo(24));
        Assert.That(pistol.ReserveAmmoRoom, Is.EqualTo(24));
        Assert.That(player.TryCollectWeapon(rifleData), Is.True);
        var rifle = player.ActiveWeapon;
        Reserve(rifle, 0);
        player.SwitchWeapon();
        Assert.That(player.ActiveWeapon, Is.SameAs(pistol));
        Assert.That(rifle.gameObject.activeInHierarchy, Is.False);
        Assert.That(player.HasWeapon(rifleData.Kind), Is.True);
        Assert.That(player.GetAmmoRoom(rifleData.Kind), Is.EqualTo(60));
        Assert.That(player.TryCollectAmmo(rifleData.Kind, 12), Is.EqualTo(12));
        Assert.That(rifle.ReserveAmmo, Is.EqualTo(12));
        Assert.That(player.ActiveWeapon, Is.SameAs(pistol));
        ScreenCapture.CaptureScreenshot(".verification/scope-b/task02-pistol-active.png");
        yield return null;
        player.SwitchWeapon();
        Assert.That(player.ActiveWeapon, Is.SameAs(rifle));
        Assert.That(rifle.ReserveAmmo, Is.EqualTo(12));
        yield return null;
        ScreenCapture.CaptureScreenshot(".verification/scope-b/task02-rifle-equipped.png");
        yield return null;
        var shotgunData = Data("Shotgun");
        Assert.That(player.TryCollectWeapon(shotgunData), Is.True);
        var shotgun = player.ActiveWeapon;
        Reserve(shotgun, 0);
        Assert.That(shotgun.ReserveCapacity, Is.EqualTo(12));
        Assert.That(player.GetAmmoRoom(shotgunData.Kind), Is.EqualTo(12));
        yield return null;
    }

    [UnityTest]
    public IEnumerator Collect_InvalidRequestsAndCapacity_ClampsWithoutOverflow()
    {
        var player = StartPlayer();
        var weapon = player.ActiveWeapon;
        var kind = weapon.Data.Kind;
        Reserve(weapon, 23);
        Assert.That(player.TryCollectAmmo(kind, -1), Is.Zero);
        Assert.That(player.TryCollectAmmo(kind, 0), Is.Zero);
        Assert.That(player.HasWeapon((WeaponKind)int.MaxValue), Is.False);
        Assert.That(player.GetAmmoRoom((WeaponKind)int.MaxValue), Is.Zero);
        Assert.That(player.TryCollectAmmo((WeaponKind)int.MaxValue, 12), Is.Zero);
        Assert.That(player.TryCollectAmmo(kind, 12), Is.EqualTo(1));
        Assert.That(weapon.ReserveAmmo, Is.EqualTo(24));
        Reserve(weapon, 0);
        Assert.That(weapon.AddReserveAmmo(int.MaxValue), Is.EqualTo(24));
        Assert.That(weapon.ReserveAmmo, Is.EqualTo(24));
        Reserve(weapon, 0);
        player.SetGameplayEnabled(false);
        Assert.That(player.TryCollectAmmo(kind, 12), Is.Zero);
        Assert.That(weapon.ReserveAmmo, Is.Zero);
        yield return null;
    }

    [UnityTest]
    public IEnumerator Collect_DuringReload_PreservesShotReloadAndProjectile()
    {
        var player = StartPlayer();
        var weapon = player.ActiveWeapon;
        Reserve(weapon, 1);
        Assert.That(weapon.TryFire(Vector3.forward, Time.time), Is.True);
        Assert.That(weapon.TryFire(Vector3.forward, Time.time + weapon.Data.FireInterval), Is.True);
        var bullet = Object.FindAnyObjectByType<BulletBehaviour>();
        Assert.That(bullet, Is.Not.Null);
        int loaded = weapon.AmmoInMagazine;
        var deadlineField = typeof(WeaponController).GetField("m_nextShotTime", m_flags);
        float deadline = (float)deadlineField.GetValue(weapon);
        int changes = 0;
        weapon.ReloadStateChanged += value => changes++;
        Assert.That(weapon.TryReload(), Is.True);
        var reloadField = typeof(WeaponController).GetField("m_reloadCoroutine", m_flags);
        var reload = reloadField.GetValue(weapon);
        Vector3 before = bullet.transform.position;
        Assert.That(player.TryCollectAmmo(weapon.Data.Kind, 12), Is.EqualTo(12));
        Assert.That(weapon.AmmoInMagazine, Is.EqualTo(loaded));
        Assert.That((float)deadlineField.GetValue(weapon), Is.EqualTo(deadline));
        Assert.That(weapon.IsReloading, Is.True);
        Assert.That(reloadField.GetValue(weapon), Is.SameAs(reload));
        yield return null;
        Assert.That(bullet.gameObject.activeInHierarchy, Is.True);
        Assert.That(bullet.transform.position, Is.Not.EqualTo(before));
        yield return new WaitForSeconds(weapon.ReloadDuration + 0.1f);
        Assert.That(weapon.IsReloading, Is.False);
        Assert.That(changes, Is.EqualTo(2));
        Assert.That(weapon.AmmoInMagazine, Is.EqualTo(loaded + 2));
        Assert.That(weapon.ReserveAmmo, Is.EqualTo(11));
    }

    [UnityTest]
    public IEnumerator DuplicateWeapon_Collect_EquipsExistingInstanceWithoutRefill()
    {
        var player = StartPlayer();
        var pistol = player.ActiveWeapon;
        Reserve(pistol, 7);
        Assert.That(pistol.TryFire(Vector3.forward, Time.time), Is.True);
        int loaded = pistol.AmmoInMagazine;
        Assert.That(player.TryCollectWeapon(Data("Rifle")), Is.True);
        Assert.That(player.TryCollectWeapon(Data("Pistol")), Is.True);
        Assert.That(player.ActiveWeapon, Is.SameAs(pistol));
        Assert.That(pistol.ReserveAmmo, Is.EqualTo(7));
        Assert.That(pistol.AmmoInMagazine, Is.EqualTo(loaded));
        yield return null;
    }
}
#endif