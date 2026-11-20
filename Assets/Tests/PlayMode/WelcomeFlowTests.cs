#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public sealed class WelcomeFlowTests
{
    private const string k_loadPath = "Assets/ZombieWar/Scenes/LoadScene.unity";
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
    private SceneController m_system;
    private int m_gameplayLoads;

    [UnitySetUp]
    public IEnumerator PreserveBootState()
    {
        m_system = null;
        m_disableMainState = false;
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
            if (loaded.path == k_loadPath || loaded.path == k_gameplayPath)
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
    public IEnumerator LoadScene_WaitsForContinueAndIgnoresSecondClick_LoadsGameplayOnce()
    {
        yield return LoadAuthoredBootScene();
        for (int i = 0; i < 5; i++)
            yield return null;

        Assert.That(SceneManager.GetActiveScene().path, Is.EqualTo(k_loadPath));
        Assert.That(m_gameplayLoads, Is.Zero);
        Assert.That(m_system.IsLoading, Is.False);
        var loading = LoadingController.Instance;
        var splash = GetReference<GameObject>(loading, "m_splashScreen");
        var progress = GetReference<GameObject>(loading, "m_loadingScreen");
        var continueButton = GetReference<Button>(loading, "m_continueButton");
        Assert.That(splash.activeInHierarchy, Is.True);
        Assert.That(progress.activeInHierarchy, Is.False);
        Assert.That(continueButton.isActiveAndEnabled && continueButton.interactable, Is.True);
        SceneController originalSystem = m_system;

        continueButton.onClick.Invoke();
        continueButton.onClick.Invoke();
        yield return WaitForHome();

        for (int i = 0; i < 5; i++)
            yield return null;
        Assert.That(m_gameplayLoads, Is.EqualTo(1));
        AssertSingleSystem(originalSystem);
    }

    [UnityTest]
    public IEnumerator Welcome_ContinueReceivesMouseClickThroughEventSystem_OpensHome()
    {
        yield return LoadAuthoredBootScene();
        var module = EventSystem.current.GetComponent<InputSystemUIInputModule>();
        Assert.That(module, Is.Not.Null,
            "LoadScene needs an input module to deliver pointer clicks.");
        yield return null;
        yield return null;

        var button = GetReference<Button>(LoadingController.Instance, "m_continueButton");
        var canvas = button.GetComponentInParent<Canvas>();
        var rect = (RectTransform)button.transform;
        Canvas.ForceUpdateCanvases();
        Vector2 point = RectTransformUtility.WorldToScreenPoint(canvas.worldCamera, rect.TransformPoint(rect.rect.center));
        var originalSettings = InputSystem.settings.hideFlags == HideFlags.HideAndDontSave
            ? Object.Instantiate(InputSystem.settings)
            : InputSystem.settings;
        var settings = Object.Instantiate(originalSettings);
        Mouse mouse = null;
        try
        {
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings = settings;
            mouse = InputSystem.AddDevice<Mouse>();
            Assert.That(mouse.enabled, Is.True, "The simulated pointer must receive player input.");
            var results = new List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = point }, results);
            Assert.That(results.Count, Is.GreaterThan(0), "Expected a graphic at " + point);
            Assert.That(results[0].gameObject.GetComponentInParent<Button>(), Is.SameAs(button), results[0].gameObject.name);
            Assert.That(button.IsInteractable(), Is.True);
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point });
            InputSystem.Update();
            Assert.That(mouse.position.ReadValue(), Is.EqualTo(point), "Queued pointer position");
            yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point, buttons = 1 });
            InputSystem.Update();
            Assert.That(mouse.leftButton.isPressed, Is.True, "Queued pointer press");
            yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point });
            InputSystem.Update();
            yield return null;
            yield return WaitForHome();
            Assert.That(m_gameplayLoads, Is.EqualTo(1));
        }
        finally
        {
            if (mouse != null)
                InputSystem.RemoveDevice(mouse);
            InputSystem.settings = originalSettings;
            Object.Destroy(settings);
        }
    }

    [UnityTest]
    public IEnumerator RetryLoading_MissingGameplaySceneRecovers_RetainsOriginalCallbackAndSystem()
    {
        yield return VerifyDestinationFailureAndRetry("MissingWelcomeFlowDestination");
    }

    [UnityTest]
    public IEnumerator RetryLoading_AuthoredSceneExcludedFromBuild_RecoversUsingSameSystem()
    {
        const string excludedPath = "Assets/ZombieWar/Scenes/MainMenu.unity";
        Assert.That(AssetDatabase.LoadAssetAtPath<SceneAsset>(excludedPath), Is.Not.Null);
        foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
        {
            if (scene.path == excludedPath)
                Assert.That(scene.enabled, Is.False);
        }

        yield return VerifyDestinationFailureAndRetry("MainMenu");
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
        var destination = serialized.FindProperty("m_gameplaySceneName");
        Assert.That(destination.stringValue, Is.EqualTo(SceneController.GameplaySceneName));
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
        var continueButton = GetReference<Button>(loading, "m_continueButton");
        Assert.That(status.isActiveAndEnabled && !string.IsNullOrWhiteSpace(status.text), Is.True);
        Assert.That(retry.isActiveAndEnabled && retry.interactable, Is.True);
        Assert.That(continueButton.isActiveAndEnabled && continueButton.interactable, Is.True);
        AssertSingleSystem(originalSystem);

        destination.stringValue = SceneController.GameplaySceneName;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        retry.onClick.Invoke();
        float deadline = Time.realtimeSinceStartup + k_timeout;
        while (successCount == 0 && Time.realtimeSinceStartup < deadline)
            yield return null;
        Assert.That(successCount, Is.EqualTo(1));
        Assert.That(m_gameplayLoads, Is.EqualTo(1));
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
        float deadline = Time.realtimeSinceStartup + k_timeout;
        while (Time.realtimeSinceStartup < deadline)
        {
            var loading = LoadingController.Instance;
            if (loading != null && loading.IsInitialized)
                yield break;
            yield return null;
        }
        Assert.Fail("LoadingController did not initialize.");
    }

    private IEnumerator WaitForHome()
    {
        var stateManager = m_system.GetComponent<MainStateManager>();
        float deadline = Time.realtimeSinceStartup + k_timeout;
        while ((stateManager.MainState != MainStateManager.MainStateType.MainMenu ||
                stateManager.MainStatus != MainStateManager.MainStatusType.Update) &&
               Time.realtimeSinceStartup < deadline)
            yield return null;
        Assert.That(stateManager.MainState, Is.EqualTo(MainStateManager.MainStateType.MainMenu));
        Assert.That(stateManager.MainStatus, Is.EqualTo(MainStateManager.MainStatusType.Update));
        Assert.That(SceneManager.GetActiveScene().path, Is.EqualTo(k_gameplayPath));
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.path == k_gameplayPath)
            m_gameplayLoads++;
        if (scene.path != k_loadPath)
            return;

        m_system = Object.FindAnyObjectByType<SceneController>();
        if (m_system != null && m_disableMainState)
            m_system.GetComponent<MainStateManager>().enabled = false;
    }

    private static void AssertSingleSystem(SceneController originalSystem)
    {
        var systems = Object.FindObjectsByType<SceneController>(FindObjectsInactive.Include);
        Assert.That(systems, Has.Length.EqualTo(1));
        Assert.That(systems[0], Is.SameAs(originalSystem));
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
