using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UIHome : UIScreen
{
    [Header("Top UI")]
    [SerializeField] private Button m_settingButton;
    [SerializeField] private Button m_playButton;
    [SerializeField] private TextMeshProUGUI m_statusText;

    [Header("Level Selection")]
    [SerializeField] private Button m_previousLevelButton;
    [SerializeField] private Button m_nextLevelButton;
    [SerializeField] private TextMeshProUGUI m_levelNameText;
    [SerializeField] private Button m_missionsButton;
    [SerializeField] private Button m_leaderboardButton;
    [SerializeField] private Button m_quitButton;
    [SerializeField] private CanvasGroup m_menuActions;
    [SerializeField] private GameObject m_missionsPanel;
    [SerializeField] private Button m_useMissionButton;
    [SerializeField] private TextMeshProUGUI m_missionNameText;
    [SerializeField] private TextMeshProUGUI m_missionDetails;
    [SerializeField] private UILeaderboard m_leaderboard;
    private bool m_isPreparing;
    private void OnEnable()
    {
        if (m_playButton != null)
            m_playButton.onClick.AddListener(OnStartGame);
        if (m_settingButton != null)
            m_settingButton.onClick.AddListener(OnSettingButtonPressed);
        if (m_previousLevelButton != null)
            m_previousLevelButton.onClick.AddListener(OnPreviousLevel);
        if (m_nextLevelButton != null)
            m_nextLevelButton.onClick.AddListener(OnNextLevel);
        if (m_missionsButton != null)
            m_missionsButton.onClick.AddListener(OpenMissions);
        if (m_useMissionButton != null)
            m_useMissionButton.onClick.AddListener(CloseMissions);
        if (m_leaderboardButton != null)
            m_leaderboardButton.onClick.AddListener(OpenLeaderboard);
        if (m_quitButton != null)
        {
            m_quitButton.gameObject.SetActive(Application.platform != RuntimePlatform.WebGLPlayer);
            m_quitButton.onClick.AddListener(OnQuitPressed);
        }
    }

    private void OnDisable()
    {
        if (m_playButton != null)
            m_playButton.onClick.RemoveListener(OnStartGame);
        if (m_settingButton != null)
            m_settingButton.onClick.RemoveListener(OnSettingButtonPressed);
        if (m_previousLevelButton != null)
            m_previousLevelButton.onClick.RemoveListener(OnPreviousLevel);
        if (m_nextLevelButton != null)
            m_nextLevelButton.onClick.RemoveListener(OnNextLevel);
        if (m_missionsButton != null)
            m_missionsButton.onClick.RemoveListener(OpenMissions);
        if (m_useMissionButton != null)
            m_useMissionButton.onClick.RemoveListener(CloseMissions);
        if (m_leaderboardButton != null)
            m_leaderboardButton.onClick.RemoveListener(OpenLeaderboard);
        if (m_quitButton != null)
            m_quitButton.onClick.RemoveListener(OnQuitPressed);
    }

    private void Start()
    {
        SelectLevel(0);
    }
    public override void Show()
    {
        base.Show();
        SetMenuNavigation(true);
        SetLoading(false);
        MainStateManager stateManager = MainStateManager.Instance;
        if (stateManager != null && !string.IsNullOrEmpty(stateManager.LastStartError))
            ShowStatus(stateManager.LastStartError);
        if (SoundManager.Instance != null)
            SoundManager.Instance.OnPlayMusic(ESoundId.Bg_MainMenu, isLoop: true, 1f);
        UISelection.Focus(m_playButton);
    }

    public override void Hide()
    {
        base.Hide();
        if (m_missionsPanel != null)
            m_missionsPanel.SetActive(false);
        if (m_leaderboard != null && m_leaderboard.gameObject.activeSelf)
            m_leaderboard.Close();
    }

    private void OnStartGame()
    {
        StartMission(null);
    }

    private void StartMission(string levelId)
    {
        MainStateManager stateManager = MainStateManager.Instance;
        if (stateManager == null || stateManager.IsTransitioning || m_isPreparing)
            return;

        SetLoading(true);
        bool started = string.IsNullOrEmpty(levelId)
            ? stateManager.TryStartGameplay(OnGameplayPrepared)
            : stateManager.TryStartMission(levelId, OnGameplayPrepared);
        if (!started)
        {
            SetLoading(false);
            return;
        }

        if (SoundManager.Instance != null)
            SoundManager.Instance.OnPlaySfxAudio(ESoundId.UI_Click_ButtonMain);
    }

    private void OnGameplayPrepared(bool succeeded)
    {
        if (this == null || succeeded)
            return;

        SetLoading(false);
        MainStateManager manager = MainStateManager.Instance;
        ShowStatus(manager != null ? manager.LastStartError : "Could not prepare the level. Please try again.");
    }

    private void SetLoading(bool isLoading)
    {
        m_isPreparing = isLoading;
        if (m_settingButton != null)
            m_settingButton.interactable = !isLoading;
        if (m_missionsButton != null)
            m_missionsButton.interactable = !isLoading;
        if (m_leaderboardButton != null)
            m_leaderboardButton.interactable = !isLoading;
        if (m_quitButton != null)
            m_quitButton.interactable = !isLoading;
        RefreshLevelSelection();
        if (isLoading)
            ShowStatus("Preparing level...");
    }

    private void OnPreviousLevel()
    {
        SelectLevel(-1);
    }

    private void OnNextLevel()
    {
        SelectLevel(1);
    }

    private void SelectLevel(int offset)
    {
        if (m_isPreparing || LevelManager.Instance == null || LevelManager.Instance.LevelCount == 0)
            return;

        int count = LevelManager.Instance.LevelCount;
        int index = (LevelManager.Instance.SelectedLevelIndex + offset + count) % count;
        if (LevelManager.Instance.TrySelectLevel(index))
            RefreshLevelSelection();
    }

    private void RefreshLevelSelection()
    {
        LevelScriptableObject level = LevelManager.Instance != null ? LevelManager.Instance.SelectedLevel : null;
        bool canSelect = !m_isPreparing && LevelManager.Instance != null &&
                         LevelManager.Instance.isActiveAndEnabled && LevelManager.Instance.CurrentMap == null;
        bool hasLevel = level != null;
        if (m_levelNameText != null)
            m_levelNameText.text = hasLevel
                ? $"{level.LevelName}"
                : "No level selected";
        if (m_missionNameText != null)
            m_missionNameText.text = hasLevel ? level.LevelName : "No mission selected";
        if (m_missionDetails != null)
            m_missionDetails.text = hasLevel
                ? $"{LevelManager.Instance.SelectedLevelIndex + 1} / {LevelManager.Instance.LevelCount}   •   {UILeaderboard.FormatDuration(level.SurvivalDuration)} survival"
                : string.Empty;
        if (m_useMissionButton != null)
            m_useMissionButton.interactable = hasLevel;
        if (m_playButton != null)
            m_playButton.interactable = canSelect && hasLevel;
        if (m_previousLevelButton != null)
            m_previousLevelButton.interactable = canSelect && LevelManager.Instance.LevelCount > 1;
        if (m_nextLevelButton != null)
            m_nextLevelButton.interactable = canSelect && LevelManager.Instance.LevelCount > 1;
        ShowStatus(hasLevel ? string.Empty : "Assign a LevelManager with level assets on UIHome.");
    }

    private void ShowStatus(string message)
    {
        if (m_statusText != null)
            m_statusText.text = message ?? string.Empty;
        else if (!string.IsNullOrEmpty(message) && message != "Preparing level...")
            Debug.LogWarning($"[UIHome] {message}", this);
    }

    private void OnSettingButtonPressed()
    {
        UIManager ui = UIManager.Instance;
        UISettingPopup settings = ui != null ? ui.GetUIPopup<UISettingPopup>() : null;
        if (settings != null)
        {
            SetMenuNavigation(false);
            settings.SetReturnFocus(m_settingButton, () => SetMenuNavigation(true));
            ui.ShowPopup(PopupType.Setting);
        }
        if (SoundManager.Instance != null)
            SoundManager.Instance.OnPlaySfxAudio(ESoundId.UI_Click_ButtonMain);
    }

    private void OpenMissions()
    {
        if (m_isPreparing || m_missionsPanel == null)
            return;

        SetMenuNavigation(false);
        m_missionsPanel.SetActive(true);
        RefreshLevelSelection();
        UISelection.Focus(m_useMissionButton);
    }

    private void CloseMissions()
    {
        m_missionsPanel.SetActive(false);
        SetMenuNavigation(true);
        UISelection.Focus(m_missionsButton);
    }

    private void OpenLeaderboard()
    {
        if (m_isPreparing || m_leaderboard == null)
            return;

        SetMenuNavigation(false);
        m_leaderboard.Open(LevelManager.Instance?.SelectedLevel?.LevelId, null, () =>
        {
            SetMenuNavigation(true);
            UISelection.Focus(m_leaderboardButton);
        }, StartMission);
    }

    private void OnQuitPressed()
    {
        UIManager ui = UIManager.Instance;
        if (m_isPreparing || ui == null || ui.GetUIPopup<UIMessage>() == null)
            return;

        SetMenuNavigation(false);
        void RestoreQuitFocus()
        {
            SetMenuNavigation(true);
            UISelection.Focus(m_quitButton);
        }

        ui.ShowMessageBox("Quit Zombie War?", "Your completed runs are saved on this device.", "Quit", () =>
        {
            RestoreQuitFocus();
            Application.Quit();
        }, RestoreQuitFocus);
    }

    private void SetMenuNavigation(bool enabled)
    {
        if (m_menuActions != null)
            m_menuActions.interactable = enabled;
    }
}
