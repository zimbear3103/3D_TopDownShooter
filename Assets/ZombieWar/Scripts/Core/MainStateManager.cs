using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MainStateManager : PersistenceSingleton<MainStateManager>
{
    public enum MainStateType
    {
        None = 0,
        Loading,
        MainMenu,
        Gameplay
    }

    public enum MainStatusType
    {
        None = 0,
        Enter,
        Update,
        Exit
    }

    [Header("State Properties")]
    [SerializeField, ReadOnly] private MainStateType m_previousMainState;
    [SerializeField, ReadOnly] private MainStateType m_mainState;
    [SerializeField, ReadOnly] private MainStateType m_nextMainState;
    [SerializeField, ReadOnly] private MainStatusType m_mainStatus;
    private bool m_isTransitioning;
    private bool m_useSceneLocalHome;
    private string m_selectedLevelId;

    public MainStateType MainState => m_mainState;
    public MainStateType NextMainState => m_nextMainState;
    public MainStatusType MainStatus => m_mainStatus;
    public bool IsTransitioning => m_isTransitioning;
    public string LastStartError { get; private set; }

    private IEnumerator Start()
    {
        // Let scene-owned references initialize before showing either screen.
        yield return null;
        Time.timeScale = 1f;

        if (SceneManager.GetActiveScene().name == SceneController.LoadingSceneName)
        {
            SetMainState(MainStateType.Loading);
        }
        else
        {
            // Direct gameplay and prototype Editor sessions use their authored Home screen.
            m_useSceneLocalHome = !SceneController.IsMainMenuSceneActive && GamePlayController.Instance != null;
            SetMainState(MainStateType.MainMenu);
        }
    }

    private void Update()
    {
        if (m_isTransitioning)
            return;

        if (m_mainStatus == MainStatusType.Exit)
        {
            OnExitMainState();
            return;
        }

        switch (m_mainState)
        {
            case MainStateType.Loading:
                if (m_mainStatus != MainStatusType.Enter)
                    break;
                LoadingController loading = LoadingController.Instance;
                if (loading == null || !loading.IsInitialized)
                    break;
                SetStatus(MainStatusType.Update);
                loading.ShowLoadingScreen(CallbackLoadingScreen);
                break;

            case MainStateType.MainMenu:
                if (m_mainStatus != MainStatusType.Enter)
                    break;
                if (!SceneController.IsMainMenuSceneActive && !m_useSceneLocalHome)
                {
                    StartCoroutine(LoadHomeScene());
                    break;
                }
                if (UIManager.Instance == null)
                    break;
                GamePlayController.Instance?.OnFreeData();
                RestoreSelectedLevel();
                UIManager.Instance.HideAllUIPopup();
                UIManager.Instance.ShowScreen(ScreenType.Home);
                SetStatus(MainStatusType.Update);
                break;

            case MainStateType.Gameplay:
                GamePlayController gameController = GamePlayController.Instance;
                if (m_mainStatus == MainStatusType.Enter)
                {
                    if (gameController == null || !gameController.IsRunActive)
                    {
                        ReturnHome("Select a level and press Start to begin.");
                        break;
                    }
                    UIManager.Instance?.HideAllUIPopup();
                    UIManager.Instance?.ShowScreen(ScreenType.Gameplay);
                    SetStatus(MainStatusType.Update);
                }
                else if (m_mainStatus == MainStatusType.Update && gameController != null)
                {
                    // The session is ticked here only, once per frame.
                    gameController.OnUpdate();
                }
                break;
        }
    }

    public void CallbackLoadingScreen()
    {
        LastStartError = null;
        SetMainState(MainStateType.MainMenu);
    }

    public bool TryStartGameplay(Action<bool> completed = null)
    {
        return TryStartMission(LevelManager.Instance?.SelectedLevel?.LevelId, completed);
    }

    public bool TryStartMission(string levelId, Action<bool> completed = null)
    {
        GamePlayController game = GamePlayController.Instance;
        bool fromHome = m_mainState == MainStateType.MainMenu;
        bool fromResult = m_mainState == MainStateType.Gameplay && game != null &&
                          !game.IsRunActive && !string.IsNullOrEmpty(game.LastRunResult.runId);
        if (m_mainStatus != MainStatusType.Update || m_isTransitioning || (!fromHome && !fromResult))
            return false;

        LevelManager levels = LevelManager.Instance;
        int index = levels != null ? levels.FindLevelIndex(levelId) : -1;
        if (index < 0)
        {
            LastStartError = "Select a valid mission and try again.";
            completed?.Invoke(false);
            return true;
        }

        m_selectedLevelId = levelId;
        LastStartError = null;
        if (SceneController.IsMainMenuSceneActive)
        {
            StartCoroutine(LoadMissionScene(completed));
            return true;
        }

        m_isTransitioning = true;
        bool succeeded = false;
        try
        {
            succeeded = PrepareMission();
            if (!succeeded && fromResult)
                ReturnHome(LastStartError);
        }
        finally
        {
            m_isTransitioning = false;
        }

        completed?.Invoke(succeeded);
        return true;
    }

    private IEnumerator LoadMissionScene(Action<bool> completed)
    {
        m_isTransitioning = true;
        bool loaded = false;
        bool prepared = false;
        try
        {
            SceneController scenes = SceneController.Instance;
            if (scenes != null)
                yield return scenes.LoadGamePlay(callback: () => loaded = true);

            if (loaded)
                prepared = PrepareMission();
            else
                LastStartError = "Could not open gameplay. Please try again.";
        }
        finally
        {
            m_isTransitioning = false;
        }

        if (loaded && !prepared)
            ReturnHome(LastStartError);

        completed?.Invoke(prepared);
    }

    private bool PrepareMission()
    {
        GamePlayController game = GamePlayController.Instance;
        UIScreen hud = UIManager.Instance?.GetUIScreen(ScreenType.Gameplay);
        LevelManager levels = LevelManager.Instance;
        if (game == null || hud == null || hud.Panel == null || levels == null)
        {
            LastStartError = "Gameplay needs a GamePlayController, LevelManager and HUD.";
            return false;
        }

        int index = levels.FindLevelIndex(m_selectedLevelId);
        if (index < 0)
        {
            LastStartError = "This mission is unavailable. Select a different mission.";
            return false;
        }

        // A completed run still owns its map until it is cleared for the next mission.
        if (levels.CurrentMap != null && index != levels.SelectedLevelIndex)
            game.OnFreeData();

        if (levels.CurrentMap == null && !levels.TrySelectLevel(index))
        {
            LastStartError = "Could not select this mission. Please try again.";
            return false;
        }

        bool succeeded = game.TryStartLevel(out string error);
        LastStartError = error;
        if (succeeded)
            SetMainState(MainStateType.Gameplay);
        return succeeded;
    }

    private void RestoreSelectedLevel()
    {
        LevelManager levels = LevelManager.Instance;
        if (levels == null || string.IsNullOrEmpty(m_selectedLevelId))
            return;

        levels.TrySelectLevel(levels.FindLevelIndex(m_selectedLevelId));
    }

    public void ReturnHome(string error = null)
    {
        GamePlayController.Instance?.OnFreeData();
        LastStartError = error;
        SetMainState(MainStateType.MainMenu);
    }

    private IEnumerator LoadHomeScene()
    {
        SceneController sceneController = SceneController.Instance;
        if (sceneController == null || sceneController.IsLoading)
            yield break;

        m_isTransitioning = true;
        try
        {
            bool loaded = false;
            yield return sceneController.LoadMainMenu(callback: () => loaded = true);
            if (!loaded)
            {
                LastStartError ??= "Could not open the main menu. Please try again.";
                m_useSceneLocalHome = GamePlayController.Instance != null;
                if (!m_useSceneLocalHome)
                    SetStatus(MainStatusType.None);
            }
        }
        finally
        {
            m_isTransitioning = false;
        }
    }

    private void OnExitMainState()
    {
        if (m_nextMainState != MainStateType.None)
            SetMainState(m_nextMainState);
        else
            SetStatus(MainStatusType.None);
    }

    public void SetStatus(MainStatusType status, MainStateType nextMainState = MainStateType.None)
    {
        m_mainStatus = status;
        m_nextMainState = nextMainState;
    }

    public void SetMainState(MainStateType mainState)
    {
        m_previousMainState = m_mainState;
        m_mainState = mainState;
        SetStatus(MainStatusType.Enter);
    }
}
