# Task review package
Git metadata is absent. This package compares complete source manifests and file preimages.
Base manifest SHA256: 96DB3B286691C9881700D12F905E0648B3F0D26CF27A6E137BE580475AEA9E55
Current manifest SHA256: 83B2EEB3E9AF9AD918232032A0F686FDC2F8B2481EB30F516C904471726191AB
Changed/added: 4; removed: 0
## Changed-file list
- ADDED: Assets/Tests/PlayMode/AmmoInventoryTests.cs (6547 bytes)
- ADDED: Assets/Tests/PlayMode/AmmoInventoryTests.cs.meta (59 bytes)
- MODIFIED: Assets/ZombieWar/Scripts/Combat/WeaponController.cs (16615 bytes)
- MODIFIED: Assets/ZombieWar/Scripts/Player/PlayerController.cs (13908 bytes)
## Diffs
### Assets/Tests/PlayMode/AmmoInventoryTests.cs
```diff
diff --git "a/F:\\3D_TopDownShooter\\.superpowers\\sdd\\2026-11-17-zombie-shooter-scope-b\\empty-review-file" "b/F:\\3D_TopDownShooter\\Assets\\Tests\\PlayMode\\AmmoInventoryTests.cs"
index e69de29..8ae71cb 100644
--- "a/F:\\3D_TopDownShooter\\.superpowers\\sdd\\2026-11-17-zombie-shooter-scope-b\\empty-review-file"
+++ "b/F:\\3D_TopDownShooter\\Assets\\Tests\\PlayMode\\AmmoInventoryTests.cs"
@@ -0,0 +1,138 @@
+#if UNITY_EDITOR
+using System.Collections;
+using System.Reflection;
+using NUnit.Framework;
+using UnityEditor;
+using UnityEngine;
+using UnityEngine.TestTools;
+using Object = UnityEngine.Object;
+
+public class AmmoInventoryTests : ScopeBTestFixture
+{
+    private const BindingFlags m_flags = BindingFlags.Instance | BindingFlags.NonPublic;
+    private static void Reserve(WeaponController weapon, int value) => typeof(WeaponController).GetField("m_reserveAmmo", m_flags).SetValue(weapon, value);
+    private static WeaponScriptableObject Data(string name) => AssetDatabase.LoadAssetAtPath<WeaponScriptableObject>("Assets/ZombieWar/ScriptableObjects/" + name + ".asset");
+    private static PlayerController StartPlayer()
+    {
+        var game = GamePlayController.Instance;
+        Assert.That(game.TryStartLevel(out var error), Is.True, error);
+        game.OnUpdate();
+        Assert.That(game.Player.CanAct, Is.True);
+        return game.Player;
+    }
+
+    [UnityTest]
+    public IEnumerator Inventory_OwnershipAndCapacity_UsesHolsteredWeapon()
+    {
+        var player = StartPlayer();
+        var pistol = player.ActiveWeapon;
+        var rifleData = Data("Rifle");
+        Assert.That(player.HasWeapon(rifleData.Kind), Is.False);
+        Assert.That(player.GetAmmoRoom(rifleData.Kind), Is.Zero);
+        Assert.That(player.TryCollectAmmo(rifleData.Kind, 12), Is.Zero);
+        Reserve(pistol, 0);
+        Assert.That(pistol.ReserveCapacity, Is.EqualTo(24));
+        Assert.That(pistol.ReserveAmmoRoom, Is.EqualTo(24));
+        Assert.That(player.TryCollectWeapon(rifleData), Is.True);
+        var rifle = player.ActiveWeapon;
+        Reserve(rifle, 0);
+        player.SwitchWeapon();
+        Assert.That(player.ActiveWeapon, Is.SameAs(pistol));
+        Assert.That(rifle.gameObject.activeInHierarchy, Is.False);
+        Assert.That(player.HasWeapon(rifleData.Kind), Is.True);
+        Assert.That(player.GetAmmoRoom(rifleData.Kind), Is.EqualTo(60));
+        Assert.That(player.TryCollectAmmo(rifleData.Kind, 12), Is.EqualTo(12));
+        Assert.That(rifle.ReserveAmmo, Is.EqualTo(12));
+        Assert.That(player.ActiveWeapon, Is.SameAs(pistol));
+        ScreenCapture.CaptureScreenshot(".verification/scope-b/task02-pistol-active.png");
+        yield return null;
+        player.SwitchWeapon();
+        Assert.That(player.ActiveWeapon, Is.SameAs(rifle));
+        Assert.That(rifle.ReserveAmmo, Is.EqualTo(12));
+        yield return null;
+        ScreenCapture.CaptureScreenshot(".verification/scope-b/task02-rifle-equipped.png");
+        yield return null;
+        var shotgunData = Data("Shotgun");
+        Assert.That(player.TryCollectWeapon(shotgunData), Is.True);
+        var shotgun = player.ActiveWeapon;
+        Reserve(shotgun, 0);
+        Assert.That(shotgun.ReserveCapacity, Is.EqualTo(12));
+        Assert.That(player.GetAmmoRoom(shotgunData.Kind), Is.EqualTo(12));
+        yield return null;
+    }
+
+    [UnityTest]
+    public IEnumerator Collect_InvalidRequestsAndCapacity_ClampsWithoutOverflow()
+    {
+        var player = StartPlayer();
+        var weapon = player.ActiveWeapon;
+        var kind = weapon.Data.Kind;
+        Reserve(weapon, 23);
+        Assert.That(player.TryCollectAmmo(kind, -1), Is.Zero);
+        Assert.That(player.TryCollectAmmo(kind, 0), Is.Zero);
+        Assert.That(player.HasWeapon((WeaponKind)int.MaxValue), Is.False);
+        Assert.That(player.GetAmmoRoom((WeaponKind)int.MaxValue), Is.Zero);
+        Assert.That(player.TryCollectAmmo((WeaponKind)int.MaxValue, 12), Is.Zero);
+        Assert.That(player.TryCollectAmmo(kind, 12), Is.EqualTo(1));
+        Assert.That(weapon.ReserveAmmo, Is.EqualTo(24));
+        Reserve(weapon, 0);
+        Assert.That(weapon.AddReserveAmmo(int.MaxValue), Is.EqualTo(24));
+        Assert.That(weapon.ReserveAmmo, Is.EqualTo(24));
+        Reserve(weapon, 0);
+        player.SetGameplayEnabled(false);
+        Assert.That(player.TryCollectAmmo(kind, 12), Is.Zero);
+        Assert.That(weapon.ReserveAmmo, Is.Zero);
+        yield return null;
+    }
+
+    [UnityTest]
+    public IEnumerator Collect_DuringReload_PreservesShotReloadAndProjectile()
+    {
+        var player = StartPlayer();
+        var weapon = player.ActiveWeapon;
+        Reserve(weapon, 1);
+        Assert.That(weapon.TryFire(Vector3.forward, Time.time), Is.True);
+        Assert.That(weapon.TryFire(Vector3.forward, Time.time + weapon.Data.FireInterval), Is.True);
+        var bullet = Object.FindAnyObjectByType<BulletBehaviour>();
+        Assert.That(bullet, Is.Not.Null);
+        int loaded = weapon.AmmoInMagazine;
+        var deadlineField = typeof(WeaponController).GetField("m_nextShotTime", m_flags);
+        float deadline = (float)deadlineField.GetValue(weapon);
+        int changes = 0;
+        weapon.ReloadStateChanged += value => changes++;
+        Assert.That(weapon.TryReload(), Is.True);
+        var reloadField = typeof(WeaponController).GetField("m_reloadCoroutine", m_flags);
+        var reload = reloadField.GetValue(weapon);
+        Vector3 before = bullet.transform.position;
+        Assert.That(player.TryCollectAmmo(weapon.Data.Kind, 12), Is.EqualTo(12));
+        Assert.That(weapon.AmmoInMagazine, Is.EqualTo(loaded));
+        Assert.That((float)deadlineField.GetValue(weapon), Is.EqualTo(deadline));
+        Assert.That(weapon.IsReloading, Is.True);
+        Assert.That(reloadField.GetValue(weapon), Is.SameAs(reload));
+        yield return null;
+        Assert.That(bullet.gameObject.activeInHierarchy, Is.True);
+        Assert.That(bullet.transform.position, Is.Not.EqualTo(before));
+        yield return new WaitForSeconds(weapon.ReloadDuration + 0.1f);
+        Assert.That(weapon.IsReloading, Is.False);
+        Assert.That(changes, Is.EqualTo(2));
+        Assert.That(weapon.AmmoInMagazine, Is.EqualTo(loaded + 2));
+        Assert.That(weapon.ReserveAmmo, Is.EqualTo(11));
+    }
+
+    [UnityTest]
+    public IEnumerator DuplicateWeapon_Collect_EquipsExistingInstanceWithoutRefill()
+    {
+        var player = StartPlayer();
+        var pistol = player.ActiveWeapon;
+        Reserve(pistol, 7);
+        Assert.That(pistol.TryFire(Vector3.forward, Time.time), Is.True);
+        int loaded = pistol.AmmoInMagazine;
+        Assert.That(player.TryCollectWeapon(Data("Rifle")), Is.True);
+        Assert.That(player.TryCollectWeapon(Data("Pistol")), Is.True);
+        Assert.That(player.ActiveWeapon, Is.SameAs(pistol));
+        Assert.That(pistol.ReserveAmmo, Is.EqualTo(7));
+        Assert.That(pistol.AmmoInMagazine, Is.EqualTo(loaded));
+        yield return null;
+    }
+}
+#endif
\ No newline at end of file
```
### Assets/Tests/PlayMode/AmmoInventoryTests.cs.meta
```diff
diff --git "a/F:\\3D_TopDownShooter\\.superpowers\\sdd\\2026-11-17-zombie-shooter-scope-b\\empty-review-file" "b/F:\\3D_TopDownShooter\\Assets\\Tests\\PlayMode\\AmmoInventoryTests.cs.meta"
index e69de29..9807d25 100644
--- "a/F:\\3D_TopDownShooter\\.superpowers\\sdd\\2026-11-17-zombie-shooter-scope-b\\empty-review-file"
+++ "b/F:\\3D_TopDownShooter\\Assets\\Tests\\PlayMode\\AmmoInventoryTests.cs.meta"
@@ -0,0 +1,2 @@
+fileFormatVersion: 2
+guid: 498cfcb033261bc45a04dbad79892d65
\ No newline at end of file
```
### Assets/ZombieWar/Scripts/Combat/WeaponController.cs
```diff
diff --git "a/F:\\3D_TopDownShooter\\.superpowers\\sdd\\2026-11-17-zombie-shooter-scope-b\\task-02-before\\Assets\\ZombieWar\\Scripts\\Combat\\WeaponController.cs" "b/F:\\3D_TopDownShooter\\Assets\\ZombieWar\\Scripts\\Combat\\WeaponController.cs"
index 54adf51..d27c696 100644
--- "a/F:\\3D_TopDownShooter\\.superpowers\\sdd\\2026-11-17-zombie-shooter-scope-b\\task-02-before\\Assets\\ZombieWar\\Scripts\\Combat\\WeaponController.cs"
+++ "b/F:\\3D_TopDownShooter\\Assets\\ZombieWar\\Scripts\\Combat\\WeaponController.cs"
@@ -49,20 +49,30 @@ public class WeaponController : MonoBehaviour
     private Action<RaycastHit> m_bulletHitCallback;
     private Action<ProjectileBehaviour> m_releaseBulletCallback;
     private ObjectPool<BulletBehaviour> m_bulletPool;
     private BulletBehaviour m_pooledBulletPrefab;
     private Transform m_inactiveCreationRoot;
 
     public WeaponScriptableObject Data => m_weaponData;
     public int MaxMagazine => m_maxMagazine;
     public int MagazineCapacity => m_magazineCapacity;
     public int AmmoInMagazine => m_ammoInMagazine;
+    public int ReserveCapacity => m_isConfigured ? (m_maxMagazine - 1) * m_magazineCapacity : 0;
+    public int ReserveAmmoRoom => Mathf.Max(0, ReserveCapacity - m_reserveAmmo);
+
+    public int AddReserveAmmo(int requestedRounds)
+    {
+        if (requestedRounds <= 0) return 0;
+        int accepted = Mathf.Min(requestedRounds, ReserveAmmoRoom);
+        m_reserveAmmo += accepted;
+        return accepted;
+    }
     public int ReserveAmmo => m_reserveAmmo;
     public int TotalAmmo => m_ammoInMagazine + m_reserveAmmo;
     public bool IsReloading => m_isReloading;
     public float ReloadDuration => m_reloadTime;
     public Transform RightHandGrip => m_rightHandGrip;
     public Transform LeftHandGrip => m_leftHandGrip;
     public Vector3 HandLocalPosition => m_weaponData != null ? m_weaponData.HandLocalPosition : Vector3.zero;
     public Vector3 HandLocalEulerAngles => m_weaponData != null ? m_weaponData.HandLocalEulerAngles : Vector3.zero;
 
     public event Action Fired;
```
### Assets/ZombieWar/Scripts/Player/PlayerController.cs
```diff
diff --git "a/F:\\3D_TopDownShooter\\.superpowers\\sdd\\2026-11-17-zombie-shooter-scope-b\\task-02-before\\Assets\\ZombieWar\\Scripts\\Player\\PlayerController.cs" "b/F:\\3D_TopDownShooter\\Assets\\ZombieWar\\Scripts\\Player\\PlayerController.cs"
index a86eb9d..d6ffe58 100644
--- "a/F:\\3D_TopDownShooter\\.superpowers\\sdd\\2026-11-17-zombie-shooter-scope-b\\task-02-before\\Assets\\ZombieWar\\Scripts\\Player\\PlayerController.cs"
+++ "b/F:\\3D_TopDownShooter\\Assets\\ZombieWar\\Scripts\\Player\\PlayerController.cs"
@@ -186,20 +186,48 @@ public class PlayerController : MonoBehaviour
     public void EndRun()
     {
         SetGameplayEnabled(false);
         // Cancel thrown bombs and release pickup subscriptions before the map is disposed.
         RunReset?.Invoke();
         ClearLoadout();
         m_bombs.Clear();
         m_lastBombThrowFrame = -1;
     }
 
+    public bool HasWeapon(WeaponKind kind)
+    {
+        return FindOwnedWeapon(kind) != null;
+    }
+
+    public int GetAmmoRoom(WeaponKind kind)
+    {
+        var weapon = FindOwnedWeapon(kind);
+        return weapon != null ? weapon.ReserveAmmoRoom : 0;
+    }
+
+    public int TryCollectAmmo(WeaponKind kind, int requestedRounds)
+    {
+        if (!CanAct) return 0;
+        var weapon = FindOwnedWeapon(kind);
+        return weapon != null ? weapon.AddReserveAmmo(requestedRounds) : 0;
+    }
+
+    private WeaponController FindOwnedWeapon(WeaponKind kind)
+    {
+        foreach (var weapon in m_ownedWeapons)
+        {
+            if (weapon != null && weapon.Data != null && weapon.Data.Kind == kind)
+                return weapon;
+        }
+        return null;
+    }
+
     public bool TryCollectWeapon(WeaponScriptableObject data)
     {
         return CanAct && data != null && AddOrEquipWeapon(data);
     }
 
     public bool TryCollectBomb(BombController data)
     {
         if (!CanAct || data == null || m_bombs.Count >= Mathf.Max(1, m_maxBombCount)) return false;
         m_bombs.Add(data);
         return true;
```
