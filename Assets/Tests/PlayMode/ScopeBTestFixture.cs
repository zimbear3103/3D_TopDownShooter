#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public abstract class ScopeBTestFixture
{
    private const string k_scopeBBoardKey = "ZombieWar.Top5.v1.scope_b_test";
    private Random.State m_randomState;
    private float m_timeScale;
    private bool m_stateCaptured;
    private bool m_testSceneLoaded;
    private GameObject m_system;
    private readonly Dictionary<string, int?> m_playerPrefs = new Dictionary<string, int?>();
    private bool m_hadScopeBBoard;
    private string m_scopeBBoard;
    private InputSettings m_originalInputSettings;
    private InputSettings m_testInputSettings;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        m_randomState = Random.state;
        m_timeScale = Time.timeScale;
        m_hadScopeBBoard = PlayerPrefs.HasKey(k_scopeBBoardKey);
        m_scopeBBoard = m_hadScopeBBoard ? PlayerPrefs.GetString(k_scopeBBoardKey) : null;
        m_stateCaptured = true;
        foreach (string key in new[] { "UserDataSeeded", "UserCoin", "UserLevel", "UserStars", "UserOnMusic", "UserOnSFX", "UserOnVibration", "stars_Cartoon, Daniel Levi & Jeja - On & On (NCS Release)", "fav_Cartoon, Daniel Levi & Jeja - On & On (NCS Release)", "score_level_scope_b_test" })
            m_playerPrefs[key] = PlayerPrefs.HasKey(key) ? PlayerPrefs.GetInt(key) : (int?)null;
        m_originalInputSettings = InputSystem.settings.hideFlags == HideFlags.HideAndDontSave
            ? Object.Instantiate(InputSystem.settings)
            : InputSystem.settings;
        m_testInputSettings = Object.Instantiate(m_originalInputSettings);
        m_testInputSettings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        m_testInputSettings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings = m_testInputSettings;
        Time.timeScale = 1f;
        var parameters = new LoadSceneParameters(LoadSceneMode.Single);
        yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/ZombieWar/Scenes/Tests/ScopeBTest.unity", parameters);
        m_testSceneLoaded = true;
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ZombieWar/Prefabs/System.prefab");
        Assert.That(prefab, Is.Not.Null);
        m_system = Object.Instantiate(prefab);
        var profile = m_system.GetComponentInChildren<UserProfile>(true);
        Assert.That(profile, Is.Not.Null);
        var profileSO = new SerializedObject(profile);
        profileSO.FindProperty("m_seedFakeData").boolValue = false;
        profileSO.ApplyModifiedPropertiesWithoutUndo();
        var state = m_system.GetComponentInChildren<MainStateManager>(true);
        if (state != null) state.enabled = false;
        yield return null;
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        try
        {
            if (GamePlayController.Instance != null) GamePlayController.Instance.OnFreeData();
            if (m_system != null) Object.Destroy(m_system);
            if (m_testSceneLoaded)
            {
                var loaded = SceneManager.GetActiveScene();
                var cleanup = SceneManager.CreateScene("ScopeBCleanup");
                SceneManager.SetActiveScene(cleanup);
                if (loaded.IsValid() && loaded.isLoaded) yield return SceneManager.UnloadSceneAsync(loaded);
            }
            yield return null;
        }
        finally
        {
            try
            {
                foreach (var entry in m_playerPrefs)
                {
                    if (entry.Value.HasValue) PlayerPrefs.SetInt(entry.Key, entry.Value.Value);
                    else PlayerPrefs.DeleteKey(entry.Key);
                }
                if (m_stateCaptured)
                {
                    if (m_hadScopeBBoard) PlayerPrefs.SetString(k_scopeBBoardKey, m_scopeBBoard);
                    else PlayerPrefs.DeleteKey(k_scopeBBoardKey);
                }
                PlayerPrefs.Save();
            }
            finally
            {
                try
                {
                    if (m_originalInputSettings != null) InputSystem.settings = m_originalInputSettings;
                    if (m_testInputSettings != null) Object.Destroy(m_testInputSettings);
                }
                finally
                {
                    if (m_stateCaptured)
                    {
                        Time.timeScale = m_timeScale;
                        Random.state = m_randomState;
                    }
                }
            }
        }

        foreach (var entry in m_playerPrefs)
        {
            Assert.That(PlayerPrefs.HasKey(entry.Key), Is.EqualTo(entry.Value.HasValue), entry.Key);
            if (entry.Value.HasValue) Assert.That(PlayerPrefs.GetInt(entry.Key), Is.EqualTo(entry.Value.Value), entry.Key);
        }
        if (m_stateCaptured)
        {
            Assert.That(PlayerPrefs.HasKey(k_scopeBBoardKey), Is.EqualTo(m_hadScopeBBoard), k_scopeBBoardKey);
            if (m_hadScopeBBoard)
                Assert.That(PlayerPrefs.GetString(k_scopeBBoardKey), Is.EqualTo(m_scopeBBoard), k_scopeBBoardKey);
        }
        m_playerPrefs.Clear();
    }
}
#endif
