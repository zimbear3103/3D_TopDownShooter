using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LoadingController : Singleton<LoadingController>
{
    [SerializeField] private Slider m_progressSlider;
    [SerializeField] private GameObject m_loadingScreen;
    [SerializeField] private GameObject m_splashScreen;
    [SerializeField] private Button m_continueButton;
    [SerializeField] private Button m_retryButton;
    [SerializeField] private TextMeshProUGUI m_statusText;
    private bool m_isLoading;
    private Action m_callback;

    public bool IsInitialized { set; get; }

    private void OnEnable()
    {
        if (m_continueButton != null)
            m_continueButton.onClick.AddListener(OnContinue);
        if (m_retryButton != null)
            m_retryButton.onClick.AddListener(RetryLoading);
    }

    private void OnDisable()
    {
        if (m_continueButton != null)
            m_continueButton.onClick.RemoveListener(OnContinue);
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

    public void ShowWelcomeScreen(Action callback)
    {
        if (m_isLoading)
            return;

        m_callback = callback;
        ShowWelcome(null);
    }

    private void OnContinue()
    {
        ShowLoadingScreen(m_callback);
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
            ShowWelcome("Game loading is unavailable. Please retry.");
            return;
        }

        m_isLoading = true;
        // The boot scene unloads before the destination reports success.
        system.StartCoroutine(LoadGameplayScene(system, callback));
    }

    private IEnumerator LoadGameplayScene(SceneController system, Action callback)
    {
        bool succeeded = false;
        yield return system.LoadGamePlay(OnProgress, () =>
        {
            succeeded = true;
            callback?.Invoke();
        });

        if (!succeeded && this != null)
        {
            m_isLoading = false;
            ShowWelcome("Could not load the game. Please retry.");
        }
    }

    private void OnProgress(float progress)
    {
        if (this == null)
            return;

        if (m_splashScreen != null && m_splashScreen.activeSelf)
            m_splashScreen.SetActive(false);
        if (m_loadingScreen != null && !m_loadingScreen.activeSelf)
            m_loadingScreen.SetActive(true);
        if (m_progressSlider != null)
            m_progressSlider.value = progress;
    }

    private void ShowWelcome(string error)
    {
        if (m_loadingScreen != null)
            m_loadingScreen.SetActive(false);
        if (m_splashScreen != null)
            m_splashScreen.SetActive(true);
        if (m_statusText != null)
            m_statusText.text = error ?? string.Empty;
        if (m_retryButton != null)
            m_retryButton.gameObject.SetActive(!string.IsNullOrEmpty(error));
        if (m_continueButton != null)
            m_continueButton.interactable = true;
    }
}
