#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Christina.UI;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

public sealed class WelcomeVisualTests
{
    private const string k_loadPath = "Assets/ZombieWar/Scenes/LoadScene.unity";
    private readonly Dictionary<string, int?> m_prefs = new Dictionary<string, int?>();
    private string m_boardKey;
    private bool m_hadBoard;
    private string m_savedBoard;
    private LevelScriptableObject m_isolatedLevel;
    private string m_captureStem;
    private float m_timeScale;
    private int m_frameRate;
    private Random.State m_random;
    private SceneController m_system;

    [SetUp]
    public void PreserveProfile()
    {
        m_timeScale = Time.timeScale;
        m_frameRate = Application.targetFrameRate;
        m_random = Random.state;
        foreach (string key in new[] { "UserDataSeeded", "UserCoin", "UserLevel", "UserStars",
                     "UserOnMusic", "UserOnSFX", "UserOnVibration" })
            PreserveInt(key);

        PlayerPrefs.SetInt("UserDataSeeded", 1);
        PlayerPrefs.SetInt("UserOnMusic", 1);
        string directory = Path.GetFullPath(".verification/scope-b");
        Directory.CreateDirectory(directory);
        m_captureStem = Path.Combine(directory, "task08-flow-" + DateTime.UtcNow.ToString("yyyyMMddHHmmssfff"));
    }

    [UnityTest, Timeout(90000)]
    public IEnumerator LoadScene_ClickThroughSettingsAndResult_RestartsWithFreshHud()
    {
        Assert.That(Object.FindAnyObjectByType<SceneController>(), Is.Null);
        yield return EditorSceneManager.LoadSceneAsyncInPlayMode(k_loadPath, new LoadSceneParameters(LoadSceneMode.Single));
        m_system = Object.FindAnyObjectByType<SceneController>();
        Assert.That(m_system, Is.Not.Null);
        var state = m_system.GetComponent<MainStateManager>();
        yield return WaitFor(() => state.MainState == MainStateManager.MainStateType.Loading &&
            state.MainStatus == MainStateManager.MainStatusType.Update, "Welcome");
        var welcome = LoadingController.Instance;
        Assert.That(Reference<GameObject>(welcome, "m_splashScreen").activeInHierarchy, Is.True);
        Assert.That(Reference<GameObject>(welcome, "m_loadingScreen").activeInHierarchy, Is.False);
        yield return Capture("welcome");
        Click(Reference<Button>(welcome, "m_continueButton"));

        yield return WaitFor(() => state.MainState == MainStateManager.MainStateType.MainMenu &&
            state.MainStatus == MainStateManager.MainStatusType.Update, "Home");
        Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(SceneController.GameplaySceneName));
        var home = UIManager.Instance.GetUIScreen(ScreenType.Home);
        Assert.That(home.Panel.activeInHierarchy, Is.True);
        InstallIsolatedLevel();
        yield return Capture("home");
        var homeSettings = Reference<Button>(home, "m_settingButton");
        var nextLevel = Reference<Button>(home, "m_nextLevelButton");
        Assert.That(RectTransformUtility.CalculateRelativeRectTransformBounds(home.transform, homeSettings.transform)
            .Intersects(RectTransformUtility.CalculateRelativeRectTransformBounds(home.transform, nextLevel.transform)),
            Is.False, "Settings must leave the level navigation visible.");
        Click(Reference<Button>(home, "m_playButton"));

        var game = GamePlayController.Instance;
        yield return WaitFor(() => game.IsGamePlaying, "Start enters Playing");
        var hud = UIManager.Instance.GetUIScreen(ScreenType.Gameplay);
        Assert.That(hud.Panel.activeInHierarchy, Is.True);
        Assert.That(Reference<TMP_Text>(hud, "m_gunText").text, Is.EqualTo("Pistol"));
        yield return Capture("hud");
        Click(Reference<Button>(hud, "m_settingButton"));

        var settings = Object.FindAnyObjectByType<UISettingPopup>(FindObjectsInactive.Include);
        yield return WaitFor(() => settings.IsShowing && Time.timeScale == 0f, "Settings pauses the run");
        float frozenTime = game.RemainingTime;
        var music = Reference<ToggleSwitch>(settings, "m_bgmButton");
        var slider = music.GetComponent<Slider>();
        Assert.That(slider.value, Is.EqualTo(1f));
        yield return WaitFor(() => slider.targetGraphic.depth >= 0, "Music toggle has rendered for hit testing");
        Click(music);
        yield return WaitFor(() => slider.value <= 0.001f, "Music toggle reaches Off under the time lock");
        Assert.That(UserProfile.Instance.OnMusic, Is.False);
        Assert.That(Time.timeScale, Is.Zero);
        Assert.That(game.RemainingTime, Is.EqualTo(frozenTime));
        yield return Capture("settings");
        Click(Reference<Button>(settings, "m_middleButton"));
        yield return WaitFor(() => !settings.IsShowing && game.IsGamePlaying && game.RemainingTime < frozenTime,
            "Continue releases the time lock");

        // A lethal hit uses the production death route while keeping this UI exercise short.
        var stats = game.Player.Stats;
        stats.TakeDamage(new DamageInfo(stats.MaxHealth, stats.transform.position, Vector3.zero, 0f, null));
        var result = Object.FindAnyObjectByType<UILevelComplete>(FindObjectsInactive.Include);
        yield return WaitFor(() => result.IsShowing, "Result is visible after death");
        Assert.That(game.LastRunResult.isWin, Is.False);
        Assert.That(Reference<TMP_Text>(result, "m_titleText").text, Is.EqualTo("GAME OVER"));
        yield return Capture("result");
        Click(Reference<Button>(result, "m_rightButton"));
        yield return WaitFor(() => game.IsGamePlaying && !result.IsShowing, "Restart enters a new run");
        Assert.That(hud.Panel.activeInHierarchy, Is.True);
        Assert.That(game.Player.Stats.CurrentHealth, Is.EqualTo(game.Player.Stats.MaxHealth));
        Assert.That(game.KillCount, Is.Zero);
        yield return Capture("restart");
    }

    private IEnumerator Capture(string screen)
    {
        yield return null;
        string path = m_captureStem + "-" + screen + ".png";
        ScreenCapture.CaptureScreenshot(path);
        yield return WaitFor(() => File.Exists(path) && new FileInfo(path).Length > 0, screen + " screenshot");
        TestContext.WriteLine(path);
    }

    private static void Click(Component control)
    {
        Assert.That(control.gameObject.activeInHierarchy, Is.True, control.name);
        if (control is Button button)
            Assert.That(button.IsInteractable(), Is.True, control.name);
        Canvas.ForceUpdateCanvases();
        var rect = (RectTransform)control.transform;
        var canvas = control.GetComponentInParent<Canvas>().rootCanvas;
        var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        var pointer = new PointerEventData(EventSystem.current)
        {
            position = RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(rect.rect.center)),
            button = PointerEventData.InputButton.Left
        };
        var hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(pointer, hits);
        Assert.That(hits, Is.Not.Empty,
            $"No UI raycast hit {control.name} at {pointer.position} in {Screen.width}x{Screen.height}, rect {rect.rect}.");
        var target = ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject);
        Assert.That(target, Is.SameAs(control.gameObject), $"Click on {control.name} hit {hits[0].gameObject.name}");
        ExecuteEvents.Execute(target, pointer, ExecuteEvents.pointerClickHandler);
    }

    private static T Reference<T>(Object owner, string name) where T : Object
    {
        var target = new SerializedObject(owner).FindProperty(name)?.objectReferenceValue as T;
        Assert.That(target, Is.Not.Null, name);
        return target;
    }

    private static IEnumerator WaitFor(Func<bool> ready, string description)
    {
        float deadline = Time.realtimeSinceStartup + 10f;
        while (!ready() && Time.realtimeSinceStartup < deadline)
            yield return null;
        Assert.That(ready(), Is.True, description);
    }

    private void PreserveInt(string key)
    {
        m_prefs.Add(key, PlayerPrefs.HasKey(key) ? PlayerPrefs.GetInt(key) : (int?)null);
    }

    private void InstallIsolatedLevel()
    {
        const BindingFlags instanceFields = BindingFlags.Instance | BindingFlags.NonPublic;
        var manager = LevelManager.Instance;
        Assert.That(manager, Is.Not.Null);
        Assert.That(manager.SelectedLevel, Is.Not.Null);
        string levelId = $"scope_b_welcome_{Guid.NewGuid():N}";
        m_isolatedLevel = Object.Instantiate(manager.SelectedLevel);
        typeof(LevelScriptableObject).GetField("m_levelId", instanceFields).SetValue(m_isolatedLevel, levelId);

        PreserveInt("score_level_" + levelId);
        m_boardKey = "ZombieWar.Top5.v1." + levelId;
        m_hadBoard = PlayerPrefs.HasKey(m_boardKey);
        m_savedBoard = m_hadBoard ? PlayerPrefs.GetString(m_boardKey) : null;

        FieldInfo levelField = typeof(LevelManager).GetField("m_levels", instanceFields);
        var levels = new List<LevelScriptableObject>((List<LevelScriptableObject>)levelField.GetValue(manager));
        levels[manager.SelectedLevelIndex] = m_isolatedLevel;
        levelField.SetValue(manager, levels);
    }

    [UnityTearDown]
    public IEnumerator RestoreSceneAndProfile()
    {
        try
        {
            if (m_system != null)
            {
                m_system.GetComponent<MainStateManager>().enabled = false;
                float deadline = Time.realtimeSinceStartup + 10f;
                while (m_system.IsLoading && Time.realtimeSinceStartup < deadline)
                    yield return null;
                GamePlayController.Instance?.OnFreeData();
                var loaded = SceneManager.GetActiveScene();
                var cleanup = SceneManager.CreateScene("WelcomeVisualCleanup");
                SceneManager.SetActiveScene(cleanup);
                yield return SceneManager.UnloadSceneAsync(loaded);
                Object.Destroy(m_system.gameObject);
                yield return null;
            }
        }
        finally
        {
            if (m_isolatedLevel != null)
                Object.Destroy(m_isolatedLevel);
            m_isolatedLevel = null;
            foreach (var entry in m_prefs)
            {
                if (entry.Value.HasValue)
                    PlayerPrefs.SetInt(entry.Key, entry.Value.Value);
                else
                    PlayerPrefs.DeleteKey(entry.Key);
            }
            if (m_boardKey != null)
            {
                if (m_hadBoard)
                    PlayerPrefs.SetString(m_boardKey, m_savedBoard);
                else
                    PlayerPrefs.DeleteKey(m_boardKey);
            }
            PlayerPrefs.Save();
            Time.timeScale = m_timeScale;
            Random.state = m_random;
            Application.targetFrameRate = m_frameRate;
            m_prefs.Clear();
            m_boardKey = null;
        }
    }
}
#endif
