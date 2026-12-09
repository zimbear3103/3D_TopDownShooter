using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class UINewRecord : MonoBehaviour
{
    [SerializeField] private TMP_Text m_score;
    [SerializeField] private TMP_Text m_rank;
    [SerializeField] private TMP_Text m_error;
    [SerializeField] private TMP_InputField m_name;
    [SerializeField] private Button m_save;
    [SerializeField] private Button m_skip;

    private string m_levelId;
    private string m_runId;
    private Action m_closed;

    private void Awake()
    {
        m_save.onClick.AddListener(Save);
        m_skip.onClick.AddListener(Close);
        m_name.onSubmit.AddListener(_ => Save());
    }

    public void Open(GamePlayController.RunResult result, Action closed)
    {
        m_levelId = result.levelId;
        m_runId = result.runId;
        m_closed = closed;
        UserProfile profile = UserProfile.Instance;
        m_score.text = $"{result.score:N0} KILLS";
        m_error.text = string.Empty;
        m_rank.text = string.Empty;
        m_name.SetTextWithoutNotify(profile != null ? profile.LocalPlayerName : string.Empty);
        if (profile != null)
        {
            var entries = profile.GetLocalTop5(result.levelId);
            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i].runId != result.runId)
                    continue;

                m_rank.text = $"#{i + 1} ALL TIME";
                break;
            }
        }

        gameObject.SetActive(true);
        UISelection.Focus(m_name);
    }

    private void Save()
    {
        if (!isActiveAndEnabled)
            return;

        UserProfile profile = UserProfile.Instance;
        if (profile != null && profile.TrySetLocalRunName(m_levelId, m_runId, m_name.text))
        {
            Close();
            return;
        }

        m_error.text = "Enter a valid name with 1–20 characters.";
        UISelection.Focus(m_name);
    }

    public void Close()
    {
        Action closed = m_closed;
        m_closed = null;
        gameObject.SetActive(false);
        closed?.Invoke();
    }
}
