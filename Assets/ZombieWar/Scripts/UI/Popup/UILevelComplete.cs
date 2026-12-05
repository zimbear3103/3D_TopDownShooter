using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UILevelComplete : UIPopup
{
    [SerializeField] private Button m_leftButton;
    [SerializeField] private Button m_rightButton;
    [SerializeField] private TextMeshProUGUI m_titleText;
    [SerializeField] private TextMeshProUGUI m_descriptionText;
    [SerializeField] private TextMeshProUGUI m_scoreText;
    [SerializeField] private TextMeshProUGUI m_scoreBestText;
    [SerializeField] private Button m_leaderboardButton;
    [SerializeField] private Button m_nextMissionButton;
    [SerializeField] private CanvasGroup m_resultCard;
    [SerializeField] private TMP_Text m_timeText;
    [SerializeField] private TMP_Text m_waveText;
    [SerializeField] private Graphic m_outcomeAccent;
    [SerializeField] private UILeaderboard m_leaderboard;
    [SerializeField] private UINewRecord m_newRecord;

    private GamePlayController.RunResult m_result;
    private string m_lastShownRunId;
    private string m_lastPromptedRunId;
    private string m_nextLevelId;

    private void OnEnable()
    {
        m_leftButton.onClick.AddListener(OnLeftButtonPressed);
        m_rightButton.onClick.AddListener(OnRightButtonPressed);
        if (m_leaderboardButton != null)
            m_leaderboardButton.onClick.AddListener(OpenLeaderboard);
        if (m_nextMissionButton != null)
            m_nextMissionButton.onClick.AddListener(PlayNextMission);
    }

    public void OnDisable()
    {
        m_leftButton.onClick.RemoveListener(OnLeftButtonPressed);
        m_rightButton.onClick.RemoveListener(OnRightButtonPressed);
        if (m_leaderboardButton != null)
            m_leaderboardButton.onClick.RemoveListener(OpenLeaderboard);
        if (m_nextMissionButton != null)
            m_nextMissionButton.onClick.RemoveListener(PlayNextMission);
    }

    public override void Show()
    {
        base.Show();
        if (UIManager.Instance?.GetUIScreen(ScreenType.Gameplay) is UIInGame hud)
            hud.SetControlsAvailable(false);

        m_result = GamePlayController.Instance != null ? GamePlayController.Instance.LastRunResult : default;
        GamePlayController.RunResult result = m_result;

        if (string.IsNullOrEmpty(result.runId) || result.runId != m_lastShownRunId)
        {
            SoundManager.Instance?.OnPlayMusic(
                result.isWin ? ESoundId.Bg_Victory : ESoundId.Bg_Deafeat, isLoop: false, volume: 1f);
            m_lastShownRunId = result.runId;
        }

        if (m_titleText != null)
        {
            m_titleText.text = result.isWin ? (m_resultCard != null ? "MISSION COMPLETE" : "WIN") : "GAME OVER";
            m_titleText.color = result.isWin ? new Color32(179, 222, 169, 255) : new Color32(250, 155, 145, 255);
        }
        if (m_outcomeAccent != null && m_titleText != null)
            m_outcomeAccent.color = m_titleText.color;

        if (m_descriptionText != null)
            m_descriptionText.text = m_resultCard != null ? result.songName ?? string.Empty :
                (result.isWin ? "Awesome run!" : "Better luck next time!");

        if (m_scoreText != null)
            m_scoreText.text = $"{result.score}";

        if (m_scoreBestText != null)
            m_scoreBestText.text = result.isNewBest ? $"NEW BEST: {result.bestScore}" : $"BEST: {result.bestScore}";
        if (m_timeText != null)
            m_timeText.text = UILeaderboard.FormatDuration(result.survivedSeconds);
        if (m_waveText != null)
            m_waveText.SetText("{0}", result.waveReached);

        m_nextLevelId = result.isWin ? FindNextMission(result.levelId) : null;
        if (m_nextMissionButton != null)
            m_nextMissionButton.gameObject.SetActive(!string.IsNullOrEmpty(m_nextLevelId));
        SetResultNavigation(true);
        UISelection.Focus(m_nextMissionButton != null && m_nextMissionButton.isActiveAndEnabled
            ? m_nextMissionButton : m_rightButton);

        if (m_newRecord != null && result.isNewBest && !string.IsNullOrEmpty(result.runId) && result.runId != m_lastPromptedRunId)
        {
            m_lastPromptedRunId = result.runId;
            SetResultNavigation(false);
            m_newRecord.Open(result, () =>
            {
                SetResultNavigation(true);
                UISelection.Focus(m_rightButton);
            });
        }
    }

    public override void Hide()
    {
        if (IsShowing && UIManager.Instance?.GetUIScreen(ScreenType.Gameplay) is UIInGame hud)
            hud.SetControlsAvailable(true);
        base.Hide();
        if (m_leaderboard != null && m_leaderboard.gameObject.activeSelf)
            m_leaderboard.Close();
        if (m_newRecord != null && m_newRecord.gameObject.activeSelf)
            m_newRecord.Close();
    }

    private void OnLeftButtonPressed()
    {
        UserProfile.Instance?.SaveGameData();
        GamePlayController.Instance?.QuitLevel();
        Hide();
    }

    private void OnRightButtonPressed()
    {
        UserProfile.Instance?.SaveGameData();
        GamePlayController.Instance?.RestartLevel();
        Hide();
    }

    private void OpenLeaderboard()
    {
        SetResultNavigation(false);
        m_leaderboard.Open(m_result.levelId, m_result.runId, () =>
        {
            SetResultNavigation(true);
            UISelection.Focus(m_leaderboardButton);
        }, StartMission);
    }

    private void PlayNextMission()
    {
        StartMission(m_nextLevelId);
    }

    private void StartMission(string levelId)
    {
        if (levelId == m_result.levelId)
        {
            OnRightButtonPressed();
            return;
        }

        if (MainStateManager.Instance != null && MainStateManager.Instance.TryStartMission(levelId))
            Hide();
    }

    private static string FindNextMission(string levelId)
    {
        LevelManager levels = LevelManager.Instance;
        if (levels == null)
            return null;

        for (int i = 0; i < levels.LevelCount - 1; i++)
        {
            if (levels.GetLevel(i)?.LevelId == levelId)
                return levels.GetLevel(i + 1)?.LevelId;
        }

        return null;
    }

    private void SetResultNavigation(bool enabled)
    {
        if (m_resultCard != null)
            m_resultCard.interactable = enabled;
    }
}
