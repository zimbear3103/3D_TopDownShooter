#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class DamagePresentationTests : LootTestFixture
{
    [UnityTest]
    public IEnumerator Damage_AcceptedOverkill_ShowsIncomingAmountAndRejectsCorpseHits()
    {
        var hud = StartWithHud();
        var zombie = SpawnZombie();
        PlaceInView(zombie);
        int accepted = 0;
        zombie.Stats.Damaged += _ => accepted++;
        float health = zombie.Stats.CurrentHealth;

        zombie.Stats.SetDamageEnabled(false);
        Hit(zombie, 1f);
        zombie.Stats.SetDamageEnabled(true);
        Hit(zombie, 0f);
        Hit(zombie, float.NaN);
        Assert.That(zombie.Stats.CurrentHealth, Is.EqualTo(health));
        Assert.That(accepted, Is.Zero);
        Assert.That(Numbers(hud), Is.Empty);

        Hit(zombie, 999f);
        Hit(zombie, 8f);
        Assert.That(accepted, Is.EqualTo(1));
        Assert.That(zombie.Stats.CurrentHealth, Is.Zero);
        Assert.That(Numbers(hud).Select(label => label.text), Is.EqualTo(new[] { "999" }));
        yield return null;
    }

    [UnityTest]
    public IEnumerator Damage_ZombieReturnedAndReused_LeavesPreviousNumberAtHitPosition()
    {
        var hud = StartWithHud();
        var zombie = SpawnZombie();
        PlaceInView(zombie);
        Hit(zombie, 999f);
        Assert.That(Numbers(hud), Has.Length.EqualTo(1));
        var number = Numbers(hud)[0];
        var position = number.rectTransform.anchoredPosition;

        zombie.gameObject.SetActive(false);
        var reused = SpawnZombie();
        Assert.That(reused, Is.SameAs(zombie));
        Assert.That(reused.Stats.IsAlive, Is.True);
        reused.transform.position += Vector3.right * 3f;
        yield return null;
        Assert.That(number.gameObject.activeInHierarchy, Is.True);
        Assert.That(number.text, Is.EqualTo("999"));
        Assert.That(number.rectTransform.anchoredPosition.x, Is.EqualTo(position.x).Within(0.01f));
    }

    [UnityTest]
    public IEnumerator Damage_RunResolveRestartAndHudHide_ClearSynchronously()
    {
        var hud = StartWithHud();
        var game = GamePlayController.Instance;
        var zombie = SpawnZombie();
        PlaceInView(zombie);
        Hit(zombie, 4f);
        Assert.That(Numbers(hud), Has.Length.EqualTo(1));
        game.PlayerWin();
        Assert.That(hud.Panel.activeInHierarchy, Is.True);
        Assert.That(Numbers(hud), Is.Empty);

        game.RestartLevel();
        game.OnUpdate();
        zombie = SpawnZombie();
        PlaceInView(zombie);
        Hit(zombie, 6f);
        Assert.That(Numbers(hud), Has.Length.EqualTo(1));
        game.RestartLevel();
        game.OnUpdate();
        Assert.That(Numbers(hud), Is.Empty);

        zombie = SpawnZombie();
        PlaceInView(zombie);
        Hit(zombie, 7f);
        Assert.That(Numbers(hud), Has.Length.EqualTo(1));
        UIManager.Instance.ShowScreen(ScreenType.Home);
        Assert.That(hud.isActiveAndEnabled, Is.True);
        UIManager.Instance.ShowScreen(ScreenType.Gameplay);
        Assert.That(Numbers(hud), Is.Empty);
        yield return null;
    }

    [UnityTest]
    public IEnumerator Damage_WhenPaused_FreezesPositionAndLifetimeUntilResume()
    {
        var hud = StartWithHud();
        var zombie = SpawnZombie();
        PlaceInView(zombie);
        Hit(zombie, 11f);
        var number = Numbers(hud).Single();
        var position = number.rectTransform.anchoredPosition;
        var game = GamePlayController.Instance;

        game.OnPause();
        Assert.That(Time.timeScale, Is.Zero);
        yield return new WaitForSecondsRealtime(0.75f);
        Assert.That(Numbers(hud), Is.EqualTo(new[] { number }));
        Assert.That(number.rectTransform.anchoredPosition, Is.EqualTo(position));
        Assert.That(number.alpha, Is.EqualTo(1f));

        game.OnResume();
        for (int frame = 0; frame < 4; frame++)
            game.OnUpdate();
        yield return new WaitForSeconds(0.75f);
        Assert.That(Numbers(hud), Is.Empty);
    }

    [UnityTest]
    public IEnumerator Presenter_WithScaledOverlay_ProjectsVisibleHitsAndRejectsInvalidPositions()
    {
        var hud = StartWithHud();
        var layer = NumberLayer(hud);
        var canvas = layer.GetComponentInParent<Canvas>();
        Assert.That(canvas.renderMode, Is.EqualTo(RenderMode.ScreenSpaceOverlay));
        var scaler = canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
        scaler.scaleFactor = 1.75f;
        yield return null;
        Canvas.ForceUpdateCanvases();
        Assert.That(canvas.scaleFactor, Is.EqualTo(1.75f));

        Camera camera = Camera.main;
        Assert.That(camera, Is.Not.Null);
        Vector3 world = camera.ViewportToWorldPoint(new Vector3(0.62f, 0.43f, 10f));
        Vector3 pixel = camera.WorldToScreenPoint(world);
        Assert.That(RectTransformUtility.ScreenPointToLocalPointInRectangle(layer, pixel, null, out Vector2 expected), Is.True);
        hud.ShowDamageNumber(15f, world);
        var number = Numbers(hud).Single();
        Assert.That(number.rectTransform.anchoredPosition.x, Is.EqualTo(expected.x).Within(0.1f));
        Assert.That(number.rectTransform.anchoredPosition.y, Is.EqualTo(expected.y).Within(0.1f));
        Assert.That(number.raycastTarget, Is.False);

        hud.ShowDamageNumber(16f, camera.transform.position - camera.transform.forward * 2f);
        hud.ShowDamageNumber(17f, new Vector3(float.NaN, 0f, 0f));
        hud.ShowDamageNumber(float.PositiveInfinity, world);
        camera.enabled = false;
        try
        {
            Assert.That(Camera.main, Is.Null);
            hud.ShowDamageNumber(18f, world);
        }
        finally
        {
            camera.enabled = true;
        }

        Assert.That(Numbers(hud), Is.EqualTo(new[] { number }));
    }

    [UnityTest]
    public IEnumerator Presenter_WhenFull_RecyclesOldestAndSupportsRepeatedClear()
    {
        var hud = StartWithHud();
        var layer = NumberLayer(hud);
        Assert.That(layer.childCount, Is.EqualTo(64));
        Assert.That(Numbers(hud), Is.Empty);
        Vector3 world = Camera.main.ViewportToWorldPoint(new Vector3(0.5f, 0.5f, 10f));

        for (int amount = 1; amount <= 64; amount++)
            hud.ShowDamageNumber(amount, world);

        var numbers = Numbers(hud);
        Assert.That(numbers, Has.Length.EqualTo(64));
        var oldest = numbers.Single(label => label.text == "1");
        hud.ShowDamageNumber(65f, world);
        Assert.That(layer.childCount, Is.EqualTo(64));
        Assert.That(Numbers(hud), Has.Length.EqualTo(64));
        Assert.That(oldest.text, Is.EqualTo("65"));

        hud.ClearDamageNumbers();
        hud.ClearDamageNumbers();
        Assert.That(Numbers(hud), Is.Empty);
        hud.ShowDamageNumber(66f, world);
        Assert.That(Numbers(hud).Single().text, Is.EqualTo("66"));
        hud.enabled = false;
        Assert.That(Numbers(hud), Is.Empty);
        yield return null;
    }

    [UnityTest]
    public IEnumerator Shotgun_RealPellets_ShowExactlyTheAcceptedHits()
    {
        var hud = StartWithHud();
        var weapon = EquipShotgun();
        var zombie = SpawnZombie();
        PlaceInView(zombie);
        zombie.Stats.TakeDamage(new DamageInfo(zombie.Stats.CurrentHealth - 25f, zombie.transform.position, Vector3.forward, 0f, null));
        hud.ClearDamageNumbers();
        int accepted = 0;
        zombie.Stats.Damaged += _ => accepted++;

        FireAlignedShotgun(weapon, zombie);

        var numbers = Numbers(hud);
        Assert.That(accepted, Is.EqualTo(3));
        Assert.That(numbers, Has.Length.EqualTo(accepted));
        Assert.That(numbers.All(label => label.text == "10"), Is.True);
        Assert.That(numbers.Select(label => label.rectTransform.anchoredPosition).Distinct().Count(), Is.EqualTo(accepted));
        Assert.That(zombie.Stats.IsDead, Is.True);
        yield return null;
    }

    [UnityTest]
    public IEnumerator Grenade_RealExplosion_ShowsOneNumberPerAcceptedTarget()
    {
        var hud = StartWithHud();
        var player = GamePlayController.Instance.Player;
        var first = SpawnZombie();
        var second = SpawnZombie();
        PlaceInView(first);
        PlaceInView(second);
        first.transform.position -= Vector3.right * 0.75f;
        second.transform.position += Vector3.right * 0.75f;
        var bomb = PlaceGrenade(player);
        Physics.SyncTransforms();
        var accepted = new System.Collections.Generic.List<float>();
        first.Stats.Damaged += damage => accepted.Add(damage.amount);
        second.Stats.Damaged += damage => accepted.Add(damage.amount);

        bomb.Explode();

        Assert.That(accepted, Has.Count.EqualTo(2));
        Assert.That(Numbers(hud).Select(label => float.Parse(label.text)), Is.EquivalentTo(accepted));
        yield return null;
    }

    [UnityTest]
    public IEnumerator Feedback_AtFortyDegrees_CapturesLiveCombatAndAmmo()
    {
        var hud = StartWithHud();
        var player = GamePlayController.Instance.Player;
        var weapon = player.ActiveWeapon;
        var effect = weapon.GetComponentInChildren<MuzzleEffect>(true);
        var muzzle = (Transform)new SerializedObject(weapon).FindProperty("m_muzzle").objectReferenceValue;
        Assert.That(effect, Is.Not.Null);
        Assert.That(muzzle, Is.Not.Null);
        yield return new WaitForSeconds(1f);
        Assert.That(Camera.main.transform.eulerAngles.x, Is.EqualTo(40f).Within(0.5f));
        string stamp = System.DateTime.UtcNow.ToString("yyyyMMddHHmmssfff");
        Vector3 direction = new Vector3(-1f, 0f, 0.1f).normalized;
        typeof(PlayerController).GetField("m_lastFacing", m_instanceFlags).SetValue(player, direction);
        player.FacingRoot.rotation = Quaternion.LookRotation(direction);
        yield return null;
        var target = SpawnZombie();
        var targetAgent = target.GetComponent<NavMeshAgent>();
        var targetPosition = muzzle.position + direction * 4.8f;
        targetPosition.y = player.transform.position.y;
        Assert.That(targetAgent.Warp(targetPosition), Is.True);
        targetAgent.speed = 0f;
        yield return null;
        Physics.SyncTransforms();

        int accepted = 0;
        target.Stats.Damaged += _ => accepted++;
        int trailVertices = 0;
        float originalScale = Time.timeScale;
        float originalCaptureDelta = Time.captureDeltaTime;
        Time.timeScale = 0.25f;
        Time.captureDeltaTime = 1f / 60f;
        try
        {
            Assert.That(weapon.TryFire(direction, Time.time), Is.True);
            Assert.That(effect.GetComponentsInChildren<ParticleSystem>(true).Any(system => system.isPlaying), Is.True);
            var flight = Object.FindAnyObjectByType<BulletBehaviour>();
            Assert.That(flight, Is.Not.Null);
            var trail = flight.GetComponent<TrailRenderer>();
            float flightDeadline = Time.time + 0.5f;
            yield return Capture(stamp, "muzzle");
            while (flight.IsFlying && Time.time < flightDeadline)
            {
                trailVertices = Mathf.Max(trailVertices, trail.positionCount);
                if (trailVertices >= 2)
                {
                    yield return Capture(stamp, "trail");
                    break;
                }
                yield return new WaitForEndOfFrame();
            }

            while (accepted == 0 && Time.time < flightDeadline)
                yield return null;
            Assert.That(accepted, Is.EqualTo(1), "Visual sample must hit through the live projectile loop.");
            Assert.That(Numbers(hud).Single().text, Is.EqualTo(weapon.Data.Damage.ToString()));
            var flash = target.GetComponentInChildren<HitFlashEffect>(true);
            Assert.That((bool)typeof(HitFlashEffect).GetField("m_isFlashing", m_instanceFlags).GetValue(flash), Is.True);
            yield return Capture(stamp, "accepted-hit");
        }
        finally
        {
            Time.captureDeltaTime = originalCaptureDelta;
            Time.timeScale = originalScale;
        }

        var bomb = PlaceGrenade(player);
        bomb.transform.position = target.transform.position + Vector3.forward * 0.9f;
        Physics.SyncTransforms();
        uint activeBlastBefore = (uint)Object.FindObjectsByType<ParticleSystem>().Count(system => system.isPlaying);
        bomb.Explode();
        Assert.That(accepted, Is.EqualTo(2));
        Assert.That(Numbers(hud).Any(label => label.text == "80"), Is.True);
        yield return null;
        Assert.That(Object.FindObjectsByType<ParticleSystem>().Count(system => system.isPlaying), Is.GreaterThan(activeBlastBefore));
        yield return Capture(stamp, "explosion");

        var dissolve = target.GetComponentInChildren<DissolveEffect>(true);
        float deadline = Time.time + 6f;
        while (!dissolve.IsPlaying && Time.time < deadline)
            yield return null;
        Assert.That(target.Stats.IsDead && dissolve.IsPlaying, Is.True);
        yield return new WaitForSeconds(0.35f);
        yield return Capture(stamp, "dissolve");

        SetReserve(weapon, 23);
        Assert.That(player.TryCollectWeapon(WeaponData("Rifle")), Is.True);
        SetReserve(player.ActiveWeapon, 59);
        Assert.That(player.TryCollectWeapon(WeaponData("Shotgun")), Is.True);
        SetReserve(player.ActiveWeapon, 11);
        var kindOrder = new[] { WeaponKind.Pistol, WeaponKind.Rifle, WeaponKind.Shotgun };
        var pickups = new AmmoPickup[kindOrder.Length];
        Loot.AmmoChanceRoll = () => 0f;
        for (int index = 0; index < pickups.Length; index++)
        {
            int choice = index;
            Loot.AmmoKindIndex = _ => choice;
            Kill(SpawnZombie(), 1f);
            var kind = kindOrder[index];
            pickups[index] = ActiveAmmo().Single(item => item.name.StartsWith(kind.ToString()));
            pickups[index].transform.position = player.transform.position + Vector3.forward * 1.65f + Vector3.right * ((index - 1) * 1.8f);
        }
        hud.ClearDamageNumbers();
        yield return null;
        yield return Capture(stamp, "ammo-labels");
        pickups[0].transform.position = player.transform.position;
        Physics.SyncTransforms();
        yield return new WaitForFixedUpdate();
        yield return new WaitForFixedUpdate();
        Assert.That(weapon.ReserveAmmo, Is.EqualTo(24));
        Assert.That(pickups[0].RemainingRounds, Is.EqualTo(11));
        Assert.That(hud.Panel.GetComponentsInChildren<TextMeshProUGUI>().Any(label => label.text == "Picked up 1 Pistol ammo"), Is.True);
        yield return Capture(stamp, "ammo-feedback");
        Assert.That(trailVertices, Is.GreaterThanOrEqualTo(2), "Real TrailRenderer must add in-flight geometry.");
    }

    private static UIInGame StartWithHud()
    {
        UIManager.Instance.ShowScreen(ScreenType.Gameplay);
        StartRun(forceAmmoRoll: false);
        Canvas.ForceUpdateCanvases();
        return GamePlayController.Instance.OnGetUIIngame();
    }

    private static void PlaceInView(ZombieController zombie)
    {
        var player = GamePlayController.Instance.Player;
        zombie.transform.position = player.transform.position + Vector3.forward * 2f;
    }

    private static void Hit(ZombieController zombie, float amount)
    {
        zombie.Stats.TakeDamage(new DamageInfo(amount, zombie.transform.position + Vector3.up, Vector3.forward, 0f, null));
    }

    private static RectTransform NumberLayer(UIInGame hud)
    {
        return (RectTransform)hud.Panel.GetComponentInChildren<DamageNumberPresenter>().transform;
    }

    private static WeaponController EquipShotgun()
    {
        var player = GamePlayController.Instance.Player;
        Assert.That(player.TryCollectWeapon(WeaponData("Shotgun")), Is.True);
        return player.ActiveWeapon;
    }

    private static void FireAlignedShotgun(WeaponController weapon, ZombieController zombie)
    {
        typeof(WeaponController).GetField("m_spreadAngle", m_instanceFlags).SetValue(weapon, 0f);
        typeof(WeaponController).GetField("m_damage", m_instanceFlags).SetValue(weapon, 10f);
        Physics.SyncTransforms();
        Vector3 center = zombie.GetComponent<Collider>().bounds.center;
        Assert.That(weapon.TryFire(Vector3.forward, Time.time), Is.True);
        var pellets = Object.FindObjectsByType<BulletBehaviour>();
        Assert.That(pellets, Has.Length.EqualTo(weapon.Data.PelletCount));

        Vector3 pelletStart = center - Vector3.forward * 0.8f;
        foreach (var pellet in pellets)
        {
            pellet.transform.position = pelletStart;
            typeof(ProjectileBehaviour).GetField("m_checkMuzzleObstruction", m_instanceFlags).SetValue(pellet, false);
            pellet.Simulate(0.1f);
        }
    }

    private static BombController PlaceGrenade(PlayerController player)
    {
        player.OnThrowBomb();
        var bomb = Object.FindAnyObjectByType<BombController>();
        Assert.That(bomb, Is.Not.Null);
        bomb.transform.position = player.transform.position + Vector3.forward * 3f;
        return bomb;
    }

    private static IEnumerator Capture(string stamp, string stage)
    {
        string path = ".verification/scope-b/task05-view-" + stamp + "-" + stage + ".png";
        ScreenCapture.CaptureScreenshot(path);
        Debug.Log("DAMAGE_FEEDBACK_CAPTURE " + path);
        yield return new WaitForEndOfFrame();
    }

    private static TextMeshProUGUI[] Numbers(UIInGame hud)
    {
        return hud.Panel.GetComponentsInChildren<TextMeshProUGUI>()
            .Where(label => float.TryParse(label.text, out _)).ToArray();
    }
}
#endif
