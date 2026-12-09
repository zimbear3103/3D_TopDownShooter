#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public sealed class WelcomeFlowTests
{
    private const string k_loadPath = "Assets/ZombieWar/Scenes/LoadScene.unity";
    private const string k_menuPath = "Assets/ZombieWar/Scenes/MainMenu.unity";
    private const string k_gameplayPath = "Assets/ZombieWar/Scenes/GameplayZombie.unity";
    private const string k_seedKey = "UserDataSeeded";
    private const float k_timeout = 10f;

    private bool m_stateCaptured;
    private bool m_seedWasPresent;
    private int m_seedValue;
    private int m_targetFrameRate;
    private float m_timeScale;
    private Random.State m_randomState;
    private bool m_disableMainState;
    private bool m_loadingVisibleAtBoot;
    private SceneController m_system;
    private int m_menuLoads;
    private int m_gameplayLoads;

    [UnitySetUp]
    public IEnumerator PreserveBootState()
    {
        m_system = null;
        m_disableMainState = false;
        m_loadingVisibleAtBoot = false;
        m_menuLoads = 0;
        m_gameplayLoads = 0;
        m_seedWasPresent = PlayerPrefs.HasKey(k_seedKey);
        m_seedValue = PlayerPrefs.GetInt(k_seedKey);
        m_targetFrameRate = Application.targetFrameRate;
        m_timeScale = Time.timeScale;
        m_randomState = Random.state;
        m_stateCaptured = true;
        PlayerPrefs.SetInt(k_seedKey, 1);
        SceneManager.sceneLoaded += OnSceneLoaded;
        yield return null;
    }

    [UnityTearDown]
    public IEnumerator RestoreBootState()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        try
        {
            // A failed assertion may still leave a real load in flight.
            float deadline = Time.realtimeSinceStartup + k_timeout;
            while (m_system != null && m_system.IsLoading && Time.realtimeSinceStartup < deadline)
                yield return null;

            if (m_system != null)
                m_system.GetComponent<MainStateManager>().enabled = false;

            var loaded = SceneManager.GetActiveScene();
            if (loaded.path == k_loadPath || loaded.path == k_menuPath || loaded.path == k_gameplayPath)
            {
                var cleanup = SceneManager.CreateScene("WelcomeFlowCleanup");
                SceneManager.SetActiveScene(cleanup);
                yield return SceneManager.UnloadSceneAsync(loaded);
            }

            if (m_system != null)
                Object.Destroy(m_system.gameObject);
            yield return null;
        }
        finally
        {
            if (m_stateCaptured)
            {
                if (m_seedWasPresent)
                    PlayerPrefs.SetInt(k_seedKey, m_seedValue);
                else
                    PlayerPrefs.DeleteKey(k_seedKey);
                PlayerPrefs.Save();
                Application.targetFrameRate = m_targetFrameRate;
                Time.timeScale = m_timeScale;
                Random.state = m_randomState;
            }
        }

        Assert.That(PlayerPrefs.HasKey(k_seedKey), Is.EqualTo(m_seedWasPresent));
        if (m_seedWasPresent)
            Assert.That(PlayerPrefs.GetInt(k_seedKey), Is.EqualTo(m_seedValue));
    }

    [UnityTest]
    public IEnumerator LoadScene_WithoutUserInput_LoadsMainMenuWithoutGameplay()
    {
        yield return LoadAuthoredBootScene();
        SceneController originalSystem = m_system;

        yield return WaitForHome();

        Assert.That(m_loadingVisibleAtBoot, Is.True, "The boot scene should show loading when it opens.");
        Assert.That(UIManager.Instance.GetUIScreen(ScreenType.Home).Panel.activeInHierarchy, Is.True);
        Assert.That(GamePlayController.Instance, Is.Null);
        Assert.That(LevelManager.Instance.LevelCount, Is.EqualTo(2));
        Assert.That(LevelManager.Instance.CurrentMap, Is.Null);
        Assert.That(Object.FindObjectsByType<PlayerController>(), Is.Empty);
        Assert.That(Object.FindObjectsByType<EventSystem>(), Has.Length.EqualTo(1));
        for (int i = 0; i < 5; i++)
            yield return null;
        Assert.That(m_menuLoads, Is.EqualTo(1));
        Assert.That(m_gameplayLoads, Is.Zero);
        AssertSingleSystem(originalSystem);
    }

    [UnityTest]
    public IEnumerator GameplayZombie_OpenedDirectly_KeepsEditorHomeAvailable()
    {
        Assert.That(Object.FindAnyObjectByType<SceneController>(), Is.Null);
        yield return EditorSceneManager.LoadSceneAsyncInPlayMode(k_gameplayPath, new LoadSceneParameters(LoadSceneMode.Single));
        m_system = Object.FindAnyObjectByType<SceneController>();
        Assert.That(m_system, Is.Not.Null);

        yield return WaitForHome(k_gameplayPath);

        var home = UIManager.Instance.GetUIScreen(ScreenType.Home);
        Assert.That(home.Panel.activeInHierarchy, Is.True);
        Assert.That(GamePlayController.Instance.IsRunActive, Is.False);
        Assert.That(m_menuLoads, Is.Zero);
        AssertSingleSystem(m_system);
    }

    [UnityTest]
    public IEnumerator Start_PressedTwice_PreparesSelectedMissionOnceAndReturnsToMenu()
    {
        yield return LoadAuthoredBootScene();
        yield return WaitForHome();

        var state = m_system.GetComponent<MainStateManager>();
        Assert.That(LevelManager.Instance.TrySelectLevel(1), Is.True);
        Assert.That(LevelManager.Instance.SelectedLevel.LevelId, Is.EqualTo("level_02"));

        int completions = 0;
        bool succeeded = false;
        Assert.That(state.TryStartGameplay(result =>
        {
            completions++;
            succeeded = result;
        }), Is.True);
        Assert.That(state.TryStartGameplay(_ => completions++), Is.False);
        float deadline = Time.realtimeSinceStartup + k_timeout;
        while (completions == 0 && Time.realtimeSinceStartup < deadline)
            yield return null;

        Assert.That(completions, Is.EqualTo(1));
        Assert.That(succeeded, Is.True, state.LastStartError);
        Assert.That(SceneManager.GetActiveScene().path, Is.EqualTo(k_gameplayPath));
        Assert.That(m_gameplayLoads, Is.EqualTo(1));
        Assert.That(GamePlayController.Instance.IsRunActive, Is.True);
        Assert.That(LevelManager.Instance.CurrentLevel.LevelId, Is.EqualTo("level_02"));
        Assert.That(Object.FindObjectsByType<EventSystem>(), Has.Length.EqualTo(1));
        AssertSingleSystem(m_system);

        var game = GamePlayController.Instance;
        deadline = Time.realtimeSinceStartup + k_timeout;
        while (!game.IsGamePlaying && Time.realtimeSinceStartup < deadline)
            yield return null;
        Assert.That(game.IsGamePlaying, Is.True);
        game.OnPause();
        Assert.That(Time.timeScale, Is.Zero);
        game.QuitLevel();
        yield return WaitForHome();
        Assert.That(LevelManager.Instance.SelectedLevel.LevelId, Is.EqualTo("level_02"));
        Assert.That(GamePlayController.Instance, Is.Null);
        Assert.That(m_menuLoads, Is.EqualTo(2));
        Assert.That(m_gameplayLoads, Is.EqualTo(1));
        Assert.That(Time.timeScale, Is.EqualTo(1f));
        Assert.That(Object.FindObjectsByType<EventSystem>(), Has.Length.EqualTo(1));
        AssertSingleSystem(m_system);
    }

    [UnityTest]
    public IEnumerator Start_GameplaySceneCannotLoad_LeavesSelectedMissionReadyToRetry()
    {
        yield return LoadAuthoredBootScene();
        yield return WaitForHome();

        var state = m_system.GetComponent<MainStateManager>();
        Assert.That(LevelManager.Instance.TrySelectLevel(1), Is.True);
        var serialized = new SerializedObject(m_system);
        var destination = serialized.FindProperty("m_gameplaySceneName");
        const string unavailableScene = "MissingWelcomeGameplayDestination";
        destination.stringValue = unavailableScene;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        LogAssert.Expect(LogType.Error, "[SceneController] Cannot load '" + unavailableScene + "'. Enable it in the build scene list.");

        bool? result = null;
        Assert.That(state.TryStartGameplay(success => result = success), Is.True);
        float deadline = Time.realtimeSinceStartup + k_timeout;
        while (!result.HasValue && Time.realtimeSinceStartup < deadline)
            yield return null;

        Assert.That(result, Is.False);
        Assert.That(state.IsTransitioning, Is.False);
        Assert.That(state.LastStartError, Is.Not.Empty);
        Assert.That(LevelManager.Instance.SelectedLevel.LevelId, Is.EqualTo("level_02"));
        Assert.That(m_gameplayLoads, Is.Zero);
        yield return WaitForHome();
    }

    [UnityTest]
    public IEnumerator RetryLoading_MissingMainMenuRecovers_RetainsOriginalCallbackAndSystem()
    {
        yield return VerifyDestinationFailureAndRetry("MissingWelcomeFlowDestination");
    }

    [UnityTest]
    public IEnumerator RetryLoading_AuthoredTestSceneExcludedFromBuild_RecoversUsingSameSystem()
    {
        const string excludedPath = "Assets/ZombieWar/Scenes/Tests/ScopeBTest.unity";
        Assert.That(AssetDatabase.LoadAssetAtPath<SceneAsset>(excludedPath), Is.Not.Null);
        foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
        {
            if (scene.path == excludedPath)
                Assert.That(scene.enabled, Is.False);
        }

        yield return VerifyDestinationFailureAndRetry("ScopeBTest");
    }

    private IEnumerator VerifyDestinationFailureAndRetry(string unavailableScene)
    {
        // Isolate load/retry from Loading Enter so the callback belongs to this attempt.
        m_disableMainState = true;
        yield return LoadAuthoredBootScene();
        var loading = LoadingController.Instance;
        var splash = GetReference<GameObject>(loading, "m_splashScreen");
        var progress = GetReference<GameObject>(loading, "m_loadingScreen");
        SceneController originalSystem = m_system;
        int successCount = 0;

        var serialized = new SerializedObject(m_system);
        var destination = serialized.FindProperty("m_mainMenuSceneName");
        Assert.That(destination, Is.Not.Null);
        Assert.That(destination.stringValue, Is.EqualTo("MainMenu"));
        destination.stringValue = unavailableScene;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        Assert.That(Application.CanStreamedLevelBeLoaded(unavailableScene), Is.False);
        LogAssert.Expect(LogType.Error, "[SceneController] Cannot load '" + unavailableScene + "'. Enable it in the build scene list.");
        loading.ShowLoadingScreen(() => successCount++);

        yield return null;
        yield return null;
        Assert.That(splash.activeInHierarchy, Is.True);
        Assert.That(progress.activeInHierarchy, Is.False);
        Assert.That(successCount, Is.Zero);
        Assert.That(m_gameplayLoads, Is.Zero);
        Assert.That(SceneManager.GetActiveScene().path, Is.EqualTo(k_loadPath));
        var status = GetReference<TextMeshProUGUI>(loading, "m_statusText");
        var retry = GetReference<Button>(loading, "m_retryButton");
        Assert.That(status.isActiveAndEnabled && !string.IsNullOrWhiteSpace(status.text), Is.True);
        Assert.That(retry.isActiveAndEnabled && retry.interactable, Is.True);
        Assert.That(EventSystem.current.currentSelectedGameObject, Is.SameAs(retry.gameObject));
        AssertSingleSystem(originalSystem);

        destination.stringValue = "MainMenu";
        serialized.ApplyModifiedPropertiesWithoutUndo();
        retry.onClick.Invoke();
        float deadline = Time.realtimeSinceStartup + k_timeout;
        while (successCount == 0 && Time.realtimeSinceStartup < deadline)
            yield return null;
        Assert.That(successCount, Is.EqualTo(1));
        Assert.That(m_menuLoads, Is.EqualTo(1));
        Assert.That(m_gameplayLoads, Is.Zero);
        Assert.That(SceneManager.GetActiveScene().path, Is.EqualTo(k_menuPath));
        AssertSingleSystem(originalSystem);
    }

    private IEnumerator LoadAuthoredBootScene()
    {
        Assert.That(Object.FindAnyObjectByType<SceneController>(), Is.Null,
            "Start the Unity test runner without an existing persistent System.");
        var load = EditorSceneManager.LoadSceneAsyncInPlayMode(k_loadPath, new LoadSceneParameters(LoadSceneMode.Single));
        Assert.That(load, Is.Not.Null);
        yield return load;
        Assert.That(m_system, Is.Not.Null);
    }

    private IEnumerator WaitForHome(string expectedScene = k_menuPath)
    {
        var stateManager = m_system.GetComponent<MainStateManager>();
        float deadline = Time.realtimeSinceStartup + k_timeout;
        while ((stateManager.MainState != MainStateManager.MainStateType.MainMenu ||
                stateManager.MainStatus != MainStateManager.MainStatusType.Update) &&
               Time.realtimeSinceStartup < deadline)
            yield return null;
        Assert.That(stateManager.MainState, Is.EqualTo(MainStateManager.MainStateType.MainMenu));
        Assert.That(stateManager.MainStatus, Is.EqualTo(MainStateManager.MainStatusType.Update));
        Assert.That(SceneManager.GetActiveScene().path, Is.EqualTo(expectedScene));
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.path == k_gameplayPath)
            m_gameplayLoads++;
        if (scene.path == k_menuPath)
            m_menuLoads++;
        if (scene.path != k_loadPath)
            return;

        m_system = Object.FindAnyObjectByType<SceneController>();
        var loading = LoadingController.Instance;
        m_loadingVisibleAtBoot = GetReference<GameObject>(loading, "m_loadingScreen").activeInHierarchy &&
            !GetReference<GameObject>(loading, "m_splashScreen").activeInHierarchy;
        if (m_system != null && m_disableMainState)
            m_system.GetComponent<MainStateManager>().enabled = false;
    }

    private static void AssertSingleSystem(SceneController originalSystem)
    {
        var systems = Object.FindObjectsByType<SceneController>(FindObjectsInactive.Include);
        Assert.That(systems, Has.Length.EqualTo(1));
        Assert.That(systems[0], Is.SameAs(originalSystem));
        Assert.That(Object.FindObjectsByType<EventSystem>(FindObjectsInactive.Include), Has.Length.EqualTo(1));
    }

    private static T GetReference<T>(Object owner, string propertyName) where T : Object
    {
        Assert.That(owner, Is.Not.Null, propertyName);
        T value = new SerializedObject(owner).FindProperty(propertyName)?.objectReferenceValue as T;
        Assert.That(value, Is.Not.Null, propertyName);
        return value;
    }
}
#endif
