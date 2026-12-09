using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class UILeaderboard : MonoBehaviour
{
    [Serializable]
    private sealed class ScoreRow
    {
        [SerializeField] private Image m_background;
        [SerializeField] private TMP_Text m_rank;
        [SerializeField] private TMP_Text m_name;
        [SerializeField] private TMP_Text m_kills;
        [SerializeField] private TMP_Text m_time;
        [SerializeField] private TMP_Text m_outcome;

        public void SetEntry(LocalScoreEntry entry, int rank, bool highlighted)
        {
            m_background.gameObject.SetActive(entry != null);
            if (entry == null)
                return;

            m_background.color = highlighted ? new Color32(78, 60, 34, 255) : new Color32(36, 45, 51, 255);
            m_rank.SetText("{0}", rank);
            m_name.richText = false;
            m_name.parseCtrlCharacters = false;
            m_name.text = string.IsNullOrWhiteSpace(entry.displayName) ? "Survivor" : entry.displayName;
            m_kills.SetText("{0}", entry.kills);
            m_time.text = FormatDuration(entry.survivedSeconds);
            m_outcome.text = entry.isWin ? "WIN" : "LOSS";
            m_outcome.color = entry.isWin ? new Color32(163, 205, 157, 255) : new Color32(240, 144, 132, 255);
        }
    }

    [SerializeField] private TMP_Text m_mapName;
    [SerializeField] private TMP_Text m_emptyText;
    [SerializeField] private Button m_previous;
    [SerializeField] private Button m_next;
    [SerializeField] private Button m_today;
    [SerializeField] private Button m_week;
    [SerializeField] private Button m_allTime;
    [SerializeField] private Button m_back;
    [SerializeField] private Button m_play;
    [SerializeField] private TMP_Text m_playLabel;
    [SerializeField] private ScoreRow[] m_rows;

    private int m_mapIndex;
    private string m_runId;
    private string m_resultLevelId;
    private LocalLeaderboardPeriod m_period;
    private Action m_closed;
    private Action<string> m_start;

    private void Awake()
    {
        m_previous.onClick.AddListener(() => SelectMap(-1));
        m_next.onClick.AddListener(() => SelectMap(1));
        m_today.onClick.AddListener(() => SetPeriod(LocalLeaderboardPeriod.Today));
        m_week.onClick.AddListener(() => SetPeriod(LocalLeaderboardPeriod.ThisWeek));
        m_allTime.onClick.AddListener(() => SetPeriod(LocalLeaderboardPeriod.AllTime));
        m_back.onClick.AddListener(Close);
        m_play.onClick.AddListener(Play);
    }

    public void Open(string levelId, string runId, Action closed, Action<string> start)
    {
        LevelManager levels = LevelManager.Instance;
        m_mapIndex = levels != null ? levels.SelectedLevelIndex : 0;
        if (levels != null)
        {
            for (int i = 0; i < levels.LevelCount; i++)
            {
                if (levels.GetLevel(i)?.LevelId != levelId)
                    continue;

                m_mapIndex = i;
                break;
            }
        }

        m_resultLevelId = runId != null ? levelId : null;
        m_runId = runId;
        m_period = LocalLeaderboardPeriod.AllTime;
        m_closed = closed;
        m_start = start;
        gameObject.SetActive(true);
        Refresh();
        UISelection.Focus(m_allTime);
    }

    private void SelectMap(int offset)
    {
        LevelManager levels = LevelManager.Instance;
        if (levels == null || levels.LevelCount < 2)
            return;

        m_mapIndex = (m_mapIndex + offset + levels.LevelCount) % levels.LevelCount;
        Refresh();
    }

    private void SetPeriod(LocalLeaderboardPeriod period)
    {
        m_period = period;
        Refresh();
        UISelection.Focus(period switch
        {
            LocalLeaderboardPeriod.Today => m_today,
            LocalLeaderboardPeriod.ThisWeek => m_week,
            _ => m_allTime
        });
    }

    private void Refresh()
    {
        LevelManager levels = LevelManager.Instance;
        LevelScriptableObject level = levels != null ? levels.GetLevel(m_mapIndex) : null;
        var entries = UserProfile.Instance != null && level != null
            ? UserProfile.Instance.GetLocalTop5(level.LevelId, m_period)
            : Array.Empty<LocalScoreEntry>();

        m_mapName.text = level != null ? level.LevelName : "No mission selected";
        m_emptyText.gameObject.SetActive(entries.Count == 0);
        m_previous.interactable = m_next.interactable = levels != null && levels.LevelCount > 1;
        m_play.interactable = level != null && m_start != null;
        m_playLabel.text = level != null && level.LevelId == m_resultLevelId ? "Retry" : "Play Mission";
        SetTabColor(m_today, m_period == LocalLeaderboardPeriod.Today);
        SetTabColor(m_week, m_period == LocalLeaderboardPeriod.ThisWeek);
        SetTabColor(m_allTime, m_period == LocalLeaderboardPeriod.AllTime);

        for (int i = 0; i < m_rows.Length; i++)
        {
            LocalScoreEntry entry = i < entries.Count ? entries[i] : null;
            m_rows[i].SetEntry(entry, i + 1, entry != null && entry.runId == m_runId);
        }
    }

    private static void SetTabColor(Button tab, bool active)
    {
        ColorBlock colors = tab.colors;
        Color idle = active ? new Color32(239, 177, 80, 255) : new Color32(51, 62, 69, 255);
        colors.normalColor = idle;
        colors.highlightedColor = Color.Lerp(idle, Color.white, 0.15f);
        colors.selectedColor = Color.Lerp(idle, Color.white, 0.25f);
        colors.pressedColor = Color.Lerp(idle, Color.black, 0.18f);
        tab.colors = colors;
        TMP_Text label = tab.GetComponentInChildren<TMP_Text>();
        if (label != null)
            label.color = active ? new Color32(23, 28, 30, 255) : new Color32(238, 235, 222, 255);
    }

    private void Play()
    {
        LevelManager levels = LevelManager.Instance;
        LevelScriptableObject level = levels != null ? levels.GetLevel(m_mapIndex) : null;
        if (level == null)
            return;

        Action<string> start = m_start;
        Close();
        start?.Invoke(level.LevelId);
    }

    public void Close()
    {
        Action closed = m_closed;
        m_closed = null;
        m_start = null;
        gameObject.SetActive(false);
        closed?.Invoke();
    }

    internal static string FormatDuration(float seconds)
    {
        if (float.IsNaN(seconds) || float.IsInfinity(seconds))
            seconds = 0f;

        int duration = (int)Math.Min(int.MaxValue, Math.Max(0d, seconds));
        return $"{duration / 60:00}:{duration % 60:00}";
    }
}
