using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class LoadingController : Singleton<LoadingController>
{
    [SerializeField] private Slider m_progressSlider;
    [SerializeField] private GameObject m_loadingScreen;
    [SerializeField] private GameObject m_splashScreen;
    [SerializeField] private Button m_retryButton;
    [SerializeField] private TextMeshProUGUI m_statusText;
    [SerializeField] private TextMeshProUGUI m_progressLabel;
    private bool m_isLoading;
    private Action m_callback;

    public bool IsInitialized { set; get; }

    private void OnEnable()
    {
        if (m_retryButton != null)
            m_retryButton.onClick.AddListener(RetryLoading);
    }

    private void OnDisable()
    {
        if (m_retryButton != null)
            m_retryButton.onClick.RemoveListener(RetryLoading);
    }

    private void Start()
    {
        if (m_progressSlider != null)
        {
            m_progressSlider.minValue = 0f;
            m_progressSlider.maxValue = 1f;
            m_progressSlider.interactable = false;
            m_progressSlider.value = 0f;
        }
        IsInitialized = true;
    }

    public void RetryLoading()
    {
        ShowLoadingScreen(m_callback);
    }

    public void ShowLoadingScreen(Action callback = null)
    {
        if (m_isLoading)
            return;

        m_callback = callback;
        SceneController system = FindAnyObjectByType<SceneController>();
        if (system == null || system.IsLoading)
        {
            ShowLoadError("Game loading is unavailable. Please retry.");
            return;
        }

        m_isLoading = true;
        if (m_splashScreen != null)
            m_splashScreen.SetActive(false);
        if (m_loadingScreen != null)
            m_loadingScreen.SetActive(true);
        OnProgress(0f);

        // The boot scene unloads before the destination reports success.
        system.StartCoroutine(LoadMainMenu(system, callback));
    }

    private IEnumerator LoadMainMenu(SceneController system, Action callback)
    {
        bool succeeded = false;
        yield return system.LoadMainMenu(OnProgress, () =>
        {
            succeeded = true;
            callback?.Invoke();
        });

        if (!succeeded && this != null)
        {
            m_isLoading = false;
            ShowLoadError("Could not load the game. Please retry.");
        }
    }

    private void OnProgress(float progress)
    {
        if (this == null)
            return;

        if (m_progressSlider != null)
            m_progressSlider.value = progress;
        if (m_progressLabel != null)
            m_progressLabel.SetText("LOADING MAIN MENU   {0:0}%", Mathf.Round(progress * 100f));
    }

    private void ShowLoadError(string error)
    {
        if (m_loadingScreen != null)
            m_loadingScreen.SetActive(false);
        if (m_splashScreen != null)
            m_splashScreen.SetActive(true);
        if (m_statusText != null)
            m_statusText.text = error;
        if (m_retryButton == null)
            return;

        m_retryButton.gameObject.SetActive(true);
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(m_retryButton.gameObject);
    }
}
