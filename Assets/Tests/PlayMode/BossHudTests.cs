#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class BossHudTests : BossEncounterTestFixture
{
    [UnityTest]
    public IEnumerator BossSpawned_ReadyStats_RenderCurrentAndMaxImmediately()
    {
        StartEncounterRun();
        var hud = ShowGameplayHud();
        var view = new BossHealthView(hud);
        Assert.That(view.Root.activeSelf, Is.False);

        yield return ReachBossWave();
        Assert.That(Game.ActiveBossStats, Is.SameAs(Boss.Stats));
        view.AssertHealth(1f, "1200");

        Hit(Boss.Stats, 300f);
        view.AssertHealth(0.75f, "900");
    }

    [UnityTest]
    public IEnumerator HealthChanged_BossReachesZero_HidesAndIgnoresFormerStats()
    {
        StartEncounterRun();
        var view = new BossHealthView(ShowGameplayHud());
        yield return ReachBossWave();
        Assert.That(view.Root.activeSelf, Is.True);

        Hit(Boss.Stats, 1200f);
        Assert.That(view.Root.activeSelf, Is.False);
        Assert.That(Game.ActiveBossStats, Is.Null);
        var priorStats = Boss.Stats;
        priorStats.RestoreFullHealth();
        Assert.That(view.Root.activeSelf, Is.False);
    }

    [UnityTest]
    public IEnumerator Show_AfterHidingGameplayPanel_RefreshesSurvivingBossHealth()
    {
        StartEncounterRun();
        var hud = ShowGameplayHud();
        var view = new BossHealthView(hud);
        yield return ReachBossWave();
        Assert.That(view.Root.activeSelf, Is.True);

        hud.Hide();
        Assert.That(hud.isActiveAndEnabled, Is.True, "The screen panel does not disable the HUD component.");
        Assert.That(view.Root.activeSelf, Is.False);
        Hit(Boss.Stats, 600f);
        Assert.That(view.Root.activeSelf, Is.False);
        hud.Show();
        view.AssertHealth(0.5f, "600");
    }

    [UnityTest]
    public IEnumerator OnDisable_WithBossHealthBound_HidesBossHealth()
    {
        StartEncounterRun();
        var hud = ShowGameplayHud();
        var view = new BossHealthView(hud);
        yield return ReachBossWave();
        Assert.That(view.Root.activeSelf, Is.True);

        hud.enabled = false;
        Assert.That(view.Root.activeSelf, Is.False);
        Hit(Boss.Stats, 300f);
        Assert.That(view.Root.activeSelf, Is.False);
    }

    [UnityTest]
    public IEnumerator ResolveRun_BossSurvivesWin_ClearsHudAndPreventsRebinding()
    {
        StartEncounterRun();
        var hud = ShowGameplayHud();
        var view = new BossHealthView(hud);
        yield return ReachBossWave();
        Assert.That(view.Root.activeSelf, Is.True);
        Assert.That(Boss.Stats.IsAlive, Is.True);

        Game.PlayerWin();
        Assert.That(view.Root.activeSelf, Is.False);
        Assert.That(Game.ActiveBossStats, Is.Null);
        Assert.That(Boss.gameObject.activeSelf, Is.False);
        hud.Show();
        Assert.That(view.Root.activeSelf, Is.False);
    }

    [UnityTest]
    public IEnumerator OnFreeData_WithLiveBoss_ClearsHudBeforeStatsCanBeReused()
    {
        StartEncounterRun();
        var view = new BossHealthView(ShowGameplayHud());
        yield return ReachBossWave();
        Hit(Boss.Stats, 300f);
        view.AssertHealth(0.75f, "900");
        var priorStats = Boss.Stats;

        Game.OnFreeData();
        Assert.That(view.Root.activeSelf, Is.False);
        priorStats.RestoreFullHealth();
        Assert.That(view.Root.activeSelf, Is.False);
    }

    private UIInGame ShowGameplayHud()
    {
        UIManager.Instance.ShowScreen(ScreenType.Gameplay);
        UIInGame hud = Game.OnGetUIIngame();
        Assert.That(hud, Is.Not.Null);
        Assert.That(hud.Panel.activeInHierarchy, Is.True);
        return hud;
    }

    private sealed class BossHealthView
    {
        private readonly Image m_fill;
        private readonly TMP_Text m_text;

        public BossHealthView(UIInGame hud)
        {
            var serialized = new SerializedObject(hud);
            Root = GetReference<GameObject>(serialized, "m_bossHealthRoot");
            m_fill = GetReference<Image>(serialized, "m_bossHealthFill");
            m_text = GetReference<TMP_Text>(serialized, "m_bossHealthText");
        }

        public GameObject Root { get; }

        public void AssertHealth(float fraction, string current)
        {
            Assert.That(Root.activeInHierarchy, Is.True);
            Assert.That(m_fill.fillAmount, Is.EqualTo(fraction).Within(0.001f));
            Assert.That(m_text.text, Does.Contain(current).And.Contain("1200"));
        }

        private static T GetReference<T>(SerializedObject hud, string name) where T : Object
        {
            SerializedProperty field = hud.FindProperty(name);
            Assert.That(field, Is.Not.Null, $"UIInGame needs the serialized {name} reference.");
            Assert.That(field.objectReferenceValue, Is.InstanceOf<T>(), $"Assign {name} in the HUD prefab.");
            return (T)field.objectReferenceValue;
        }
    }
}
#endif
