#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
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
    private const string m_playerNameKey = "ZombieWar.LocalPlayerName";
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
    private bool m_hadPlayerName;
    private string m_savedPlayerName;

    [SetUp]
    public void PreserveProfile()
    {
        m_timeScale = Time.timeScale;
        m_frameRate = Application.targetFrameRate;
        m_random = Random.state;
        m_hadPlayerName = PlayerPrefs.HasKey(m_playerNameKey);
        m_savedPlayerName = PlayerPrefs.GetString(m_playerNameKey);
        foreach (string key in new[] { "UserDataSeeded", "UserCoin", "UserLevel", "UserStars",
                     "UserOnMusic", "UserOnSFX", "UserOnVibration" })
            PreserveInt(key);

        PlayerPrefs.SetInt("UserDataSeeded", 1);
        PlayerPrefs.SetInt("UserOnMusic", 1);
        string directory = Path.GetFullPath(".verification/ui-ux");
        Directory.CreateDirectory(directory);
        m_captureStem = Path.Combine(directory, "welcome-flow-" + DateTime.UtcNow.ToString("yyyyMMddHHmmssfff"));
    }

    [UnityTest, Timeout(90000)]
    public IEnumerator LoadScene_ClickThroughMenuBoardSettingsAndResult_RestartsWithFreshHud()
    {
        Assert.That(Object.FindAnyObjectByType<SceneController>(), Is.Null);
        yield return EditorSceneManager.LoadSceneAsyncInPlayMode(k_loadPath, new LoadSceneParameters(LoadSceneMode.Single));
        m_system = Object.FindAnyObjectByType<SceneController>();
        Assert.That(m_system, Is.Not.Null);
        var state = m_system.GetComponent<MainStateManager>();

        yield return WaitFor(() => state.MainState == MainStateManager.MainStateType.MainMenu &&
            state.MainStatus == MainStateManager.MainStatusType.Update, "Home");
        Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("MainMenu"));
        var home = UIManager.Instance.GetUIScreen(ScreenType.Home);
        Assert.That(home.Panel.activeInHierarchy, Is.True);
        InstallIsolatedLevel();
        yield return Capture("home");

        var homeBoard = Reference<UILeaderboard>(home, "m_leaderboard");
        var openHomeBoard = Reference<Button>(home, "m_leaderboardButton");
        yield return Click(openHomeBoard);
        Assert.That(homeBoard.gameObject.activeInHierarchy, Is.True);
        Assert.That(Reference<TMP_Text>(homeBoard, "m_mapName").text, Is.EqualTo(m_isolatedLevel.LevelName));
        Assert.That(Reference<TMP_Text>(homeBoard, "m_emptyText").gameObject.activeInHierarchy, Is.True);
        var today = Reference<Button>(homeBoard, "m_today");
        var allTime = Reference<Button>(homeBoard, "m_allTime");
        Color allTimeSelectedColor = allTime.colors.normalColor;
        yield return Click(today);
        Assert.That(today.colors.normalColor, Is.EqualTo(allTimeSelectedColor));
        Assert.That(allTime.colors.normalColor, Is.Not.EqualTo(allTimeSelectedColor));
        yield return Capture("leaderboard-empty");
        yield return Click(Reference<Button>(homeBoard, "m_back"));
        Assert.That(homeBoard.gameObject.activeInHierarchy, Is.False);
        Assert.That(EventSystem.current.currentSelectedGameObject, Is.SameAs(openHomeBoard.gameObject));

        var openMissions = Reference<Button>(home, "m_missionsButton");
        yield return Click(openMissions);
        var missions = Reference<GameObject>(home, "m_missionsPanel");
        Assert.That(missions.activeInHierarchy, Is.True);
        Assert.That(Reference<TMP_Text>(home, "m_missionNameText").text, Is.EqualTo(m_isolatedLevel.LevelName));
        yield return Capture("missions");
        yield return Click(Reference<Button>(home, "m_useMissionButton"));
        Assert.That(missions.activeInHierarchy, Is.False);
        Assert.That(EventSystem.current.currentSelectedGameObject, Is.SameAs(openMissions.gameObject));

        SceneManager.sceneLoaded += OnGameplayLoaded;
        try
        {
            yield return Click(Reference<Button>(home, "m_playButton"));
            yield return WaitFor(() => GamePlayController.Instance != null && GamePlayController.Instance.IsGamePlaying,
                "Start enters Playing");
        }
        finally
        {
            SceneManager.sceneLoaded -= OnGameplayLoaded;
        }

        var game = GamePlayController.Instance;
        var hud = UIManager.Instance.GetUIScreen(ScreenType.Gameplay);
        Assert.That(hud.Panel.activeInHierarchy, Is.True);
        Assert.That(Reference<TMP_Text>(hud, "m_gunText").text, Is.EqualTo("Pistol"));
        yield return Capture("hud");
        yield return Click(Reference<Button>(hud, "m_settingButton"));

        var settings = Object.FindAnyObjectByType<UISettingPopup>(FindObjectsInactive.Include);
        yield return WaitFor(() => settings.IsShowing && Time.timeScale == 0f, "Settings pauses the run");
        float frozenTime = game.RemainingTime;
        var musicState = Reference<TMP_Text>(settings, "m_musicState");
        Assert.That(musicState.text, Is.EqualTo("ON"));
        yield return Click(Reference<Button>(settings, "m_musicAction"));
        Assert.That(musicState.text, Is.EqualTo("OFF"));
        Assert.That(UserProfile.Instance.OnMusic, Is.False);
        Assert.That(Time.timeScale, Is.Zero);
        Assert.That(game.RemainingTime, Is.EqualTo(frozenTime));
        yield return Capture("settings");
        yield return Click(Reference<Button>(settings, "m_middleButton"));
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

        var resultBoard = Reference<UILeaderboard>(result, "m_leaderboard");
        var openResultBoard = Reference<Button>(result, "m_leaderboardButton");
        yield return Click(openResultBoard);
        Assert.That(resultBoard.gameObject.activeInHierarchy, Is.True);
        Assert.That(Reference<TMP_Text>(resultBoard, "m_playLabel").text, Is.EqualTo("Retry"));
        Assert.That(Reference<TMP_Text>(resultBoard, "m_emptyText").gameObject.activeInHierarchy, Is.False);
        var row = new SerializedObject(resultBoard).FindProperty("m_rows").GetArrayElementAtIndex(0);
        var rowBackground = (Image)row.FindPropertyRelative("m_background").objectReferenceValue;
        var rowOutcome = (TMP_Text)row.FindPropertyRelative("m_outcome").objectReferenceValue;
        Assert.That(rowBackground.gameObject.activeInHierarchy, Is.True);
        Assert.That(rowOutcome.text, Is.EqualTo("LOSS"));
        Assert.That(rowBackground.color, Is.EqualTo((Color)new Color32(78, 60, 34, 255)));
        yield return Capture("leaderboard-result");
        yield return Click(Reference<Button>(resultBoard, "m_back"));
        Assert.That(result.IsShowing, Is.True);
        Assert.That(EventSystem.current.currentSelectedGameObject, Is.SameAs(openResultBoard.gameObject));

        yield return Click(Reference<Button>(result, "m_rightButton"));
        yield return WaitFor(() => game.IsGamePlaying && !result.IsShowing, "Restart enters a new run");
        Assert.That(hud.Panel.activeInHierarchy, Is.True);
        Assert.That(game.Player.Stats.CurrentHealth, Is.EqualTo(game.Player.Stats.MaxHealth));
        Assert.That(game.KillCount, Is.Zero);
        yield return Capture("restart");

        typeof(GamePlayController).GetField("m_killCount", BindingFlags.Instance | BindingFlags.NonPublic)
            .SetValue(game, 7);
        game.ForceWin();
        var record = Reference<UINewRecord>(result, "m_newRecord");
        yield return WaitFor(() => record.gameObject.activeInHierarchy, "New Record is visible for a personal best");
        var name = Reference<TMP_InputField>(record, "m_name");
        Assert.That(EventSystem.current.currentSelectedGameObject, Is.SameAs(name.gameObject));
        yield return Capture("new-record");
        name.SetTextWithoutNotify(" ");
        yield return Click(Reference<Button>(record, "m_save"));
        Assert.That(Reference<TMP_Text>(record, "m_error").text, Is.Not.Empty);
        name.SetTextWithoutNotify("Raven");
        yield return Click(Reference<Button>(record, "m_save"));
        Assert.That(record.gameObject.activeInHierarchy, Is.False);
        Assert.That(UserProfile.Instance.GetLocalTop5(m_isolatedLevel.LevelId)[0].displayName, Is.EqualTo("Raven"));
        Assert.That(Reference<TMP_Text>(result, "m_titleText").text, Is.EqualTo("MISSION COMPLETE"));
        yield return Capture("win");
        yield return Click(Reference<Button>(result, "m_nextMissionButton"));
        yield return WaitFor(() => game.IsGamePlaying && LevelManager.Instance.CurrentLevel.LevelId == "level_02",
            "Next Mission starts Ruined City");
        yield return Capture("city-hud");
    }

    private IEnumerator Capture(string screen)
    {
        yield return null;
        // The Editor does not present a Game view frame to ScreenCapture in batch mode.
        if (Application.isBatchMode)
            yield break;

        yield return WaitFor(() => !ShaderUtil.anythingCompiling, "The Game view shaders have compiled");
        yield return null;
        string path = m_captureStem + "-" + screen + ".png";
        ScreenCapture.CaptureScreenshot(path);
        yield return WaitFor(() => File.Exists(path) && new FileInfo(path).Length > 0, screen + " screenshot");
        TestContext.WriteLine(path);
    }

    private static IEnumerator Click(Button control)
    {
        Assert.That(control.gameObject.activeInHierarchy, Is.True, control.name);
        Assert.That(control.IsInteractable(), Is.True, control.name);
        yield return WaitFor(() => control.targetGraphic.depth >= 0, $"{control.name} is ready for pointer input");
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

    private void OnGameplayLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == SceneController.GameplaySceneName)
            ReplaceSelectedLevel(LevelManager.Instance);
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
        ReplaceSelectedLevel(manager);
    }

    private void ReplaceSelectedLevel(LevelManager manager)
    {
        const BindingFlags instanceFields = BindingFlags.Instance | BindingFlags.NonPublic;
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
            if (m_hadPlayerName)
                PlayerPrefs.SetString(m_playerNameKey, m_savedPlayerName);
            else
                PlayerPrefs.DeleteKey(m_playerNameKey);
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
