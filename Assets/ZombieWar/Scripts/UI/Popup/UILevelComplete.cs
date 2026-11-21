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
    [SerializeField] private TextMeshProUGUI m_localTopTitleText;
    [SerializeField] private TextMeshProUGUI m_localTopEmptyText;
    [SerializeField] private TextMeshProUGUI[] m_localTopRows;

    private void OnEnable()
    {
        m_leftButton.onClick.AddListener(OnLeftButtonPressed);
        m_rightButton.onClick.AddListener(OnRightButtonPressed);
    }

    public void OnDisable()
    {
        m_leftButton.onClick.RemoveListener(OnLeftButtonPressed);
        m_rightButton.onClick.RemoveListener(OnRightButtonPressed);
    }

    public override void Show()
    {
        base.Show();

        GamePlayController.RunResult result = GamePlayController.Instance.LastRunResult;

        SoundManager.Instance.OnPlayMusic(
            result.isWin ? ESoundId.Bg_Victory : ESoundId.Bg_Deafeat, isLoop: false, volume: 1f);

        if (m_titleText != null)
            m_titleText.text = result.isWin ? "WIN" : "GAME OVER";

        if (m_descriptionText != null)
            m_descriptionText.text = result.isWin ? "Awesome run!" : "Better luck next time!";

        if (m_scoreText != null)
            m_scoreText.text = $"{result.score}";

        if (m_scoreBestText != null)
            m_scoreBestText.text = result.isNewBest ? $"NEW BEST: {result.bestScore}" : $"BEST: {result.bestScore}";

        RefreshLocalTop(result);
    }

    private void RefreshLocalTop(GamePlayController.RunResult result)
    {
        m_localTopTitleText.text = string.IsNullOrWhiteSpace(result.songName)
            ? "TOP 5 LOCAL"
            : $"TOP 5 LOCAL \u2014 {result.songName}";

        var entries = UserProfile.Instance.GetLocalTop5(result.levelId);
        m_localTopEmptyText.gameObject.SetActive(entries.Count == 0);

        for (int i = 0; i < m_localTopRows.Length; i++)
        {
            TextMeshProUGUI row = m_localTopRows[i];
            bool hasEntry = i < entries.Count;
            row.gameObject.SetActive(hasEntry);
            if (!hasEntry)
                continue;

            LocalScoreEntry entry = entries[i];
            string killsLabel = entry.kills == 1 ? "KILL" : "KILLS";
            string outcome = entry.isWin ? "<color=#8FF5D8>WIN</color>" : "<color=#FFB7BE>LOSE</color>";
            row.text = $"{i + 1}. <pos=18%>{entry.kills} {killsLabel} <pos=78%>{outcome}";
        }
    }

    private void OnLeftButtonPressed()
    {
        UserProfile.Instance.SaveGameData();
        GamePlayController.Instance.QuitLevel();
        Hide();
    }

    private void OnRightButtonPressed()
    {
        UserProfile.Instance.SaveGameData();
        GamePlayController.Instance.RestartLevel();
        Hide();
    }
}
