using Christina.UI;
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UISettingPopup : UIPopup
{
    [Header("Setting Buttons")]
    [SerializeField] private ToggleSwitch m_bgmButton;
    [SerializeField] private ToggleSwitch m_sfxButton;
    [SerializeField] private ToggleSwitch m_vibrationButton;

    [Header("Bottom Buttons")]
    [SerializeField] private GameObject m_bottomButtonGroup;
    [SerializeField] private Button m_leftButton;
    [SerializeField] private Button m_rightButton;
    [SerializeField] private Button m_middleButton;
    [SerializeField] private Button m_closeButton;
    [SerializeField] private Button m_musicAction;
    [SerializeField] private Button m_sfxAction;
    [SerializeField] private Button m_vibrationAction;
    [SerializeField] private TMP_Text m_musicState;
    [SerializeField] private TMP_Text m_sfxState;
    [SerializeField] private TMP_Text m_vibrationState;
    [SerializeField] private TMP_Text m_viewTitle;
    [SerializeField] private TMP_Text m_backLabel;
    private Selectable m_returnFocus;
    private Action m_beforeReturnFocus;

    private void OnEnable()
    {
        m_closeButton.onClick.AddListener(OnCloseButtonPressed);

        m_bgmButton.onToggleOn.AddListener(OnBGMButtonToggledOn);
        m_bgmButton.onToggleOff.AddListener(OnBGMButtonToggledOff);
        
        m_sfxButton.onToggleOn.AddListener(OnSFXButtonToggledOn);
        m_sfxButton.onToggleOff.AddListener(OnSFXButtonToggledOff);
        
        m_vibrationButton.onToggleOn.AddListener(OnVibrationButtonToggledOn);
        m_vibrationButton.onToggleOff.AddListener(OnVibrationButtonToggledOff);

        m_leftButton.onClick.AddListener(OnLeftButtonPressed);
        m_rightButton.onClick.AddListener(OnRightButtonPressed);
        m_middleButton.onClick.AddListener(OnMiddleButtonPressed);
        m_musicAction?.onClick.AddListener(ToggleMusic);
        m_sfxAction?.onClick.AddListener(ToggleSfx);
        m_vibrationAction?.onClick.AddListener(ToggleVibration);
    }

    private void OnDisable()
    {
        m_closeButton.onClick.RemoveListener(OnCloseButtonPressed);

        m_bgmButton.onToggleOn.RemoveListener(OnBGMButtonToggledOn);
        m_bgmButton.onToggleOff.RemoveListener(OnBGMButtonToggledOff);
        
        m_sfxButton.onToggleOn.RemoveListener(OnSFXButtonToggledOn);
        m_sfxButton.onToggleOff.RemoveListener(OnSFXButtonToggledOff);
        
        m_vibrationButton.onToggleOn.RemoveListener(OnVibrationButtonToggledOn);
        m_vibrationButton.onToggleOff.RemoveListener(OnVibrationButtonToggledOff);
        
        m_leftButton.onClick.RemoveListener(OnLeftButtonPressed);
        m_rightButton.onClick.RemoveListener(OnRightButtonPressed);
        m_middleButton.onClick.RemoveListener(OnMiddleButtonPressed);
        m_musicAction?.onClick.RemoveListener(ToggleMusic);
        m_sfxAction?.onClick.RemoveListener(ToggleSfx);
        m_vibrationAction?.onClick.RemoveListener(ToggleVibration);
    }

    override public void Show()
    {
        base.Show();

        if (UIManager.Instance.GetCurrentScreen() == ScreenType.Home)
        {
            OnBottomButtonGroupActive(false);
        }
        else if (UIManager.Instance.GetCurrentScreen() == ScreenType.Gameplay)
        {
            OnBottomButtonGroupActive(true);
        }

        if (m_musicAction == null)
        {
            m_bgmButton.SetState(UserProfile.Instance.OnMusic);
            m_sfxButton.SetState(UserProfile.Instance.OnSFX);
            m_vibrationButton.SetState(UserProfile.Instance.OnVibration);
        }
        bool playing = UIManager.Instance.GetCurrentScreen() == ScreenType.Gameplay;
        if (playing && UIManager.Instance.GetUIScreen(ScreenType.Gameplay) is UIInGame hud)
            hud.SetControlsAvailable(false);
        if (m_viewTitle != null)
            m_viewTitle.text = playing ? "PAUSED" : "SETTINGS";
        if (m_backLabel != null)
            m_backLabel.text = playing ? "Close" : "Back";
        RefreshActions();
        UISelection.Focus(playing ? m_middleButton : (m_musicAction != null ? m_musicAction : m_closeButton));
    }

    public void SetReturnFocus(Selectable target, Action beforeReturnFocus = null)
    {
        m_returnFocus = target;
        m_beforeReturnFocus = beforeReturnFocus;
    }

    public override void Hide()
    {
        if (IsShowing && UIManager.Instance?.GetUIScreen(ScreenType.Gameplay) is UIInGame hud)
            hud.SetControlsAvailable(true);
        base.Hide();
    }

    private void RestoreFocus()
    {
        Action beforeReturnFocus = m_beforeReturnFocus;
        m_beforeReturnFocus = null;
        beforeReturnFocus?.Invoke();
        UISelection.Focus(m_returnFocus);
        m_returnFocus = null;
    }

    private void ToggleMusic()
    {
        if (UserProfile.Instance.OnMusic)
            OnBGMButtonToggledOff();
        else
            OnBGMButtonToggledOn();
        RefreshActions();
    }

    private void ToggleSfx()
    {
        if (UserProfile.Instance.OnSFX)
            OnSFXButtonToggledOff();
        else
            OnSFXButtonToggledOn();
        RefreshActions();
    }

    private void ToggleVibration()
    {
        if (UserProfile.Instance.OnVibration)
            OnVibrationButtonToggledOff();
        else
            OnVibrationButtonToggledOn();
        RefreshActions();
    }

    private void RefreshActions()
    {
        if (m_musicState != null)
            m_musicState.text = UserProfile.Instance.OnMusic ? "ON" : "OFF";
        if (m_sfxState != null)
            m_sfxState.text = UserProfile.Instance.OnSFX ? "ON" : "OFF";
        if (m_vibrationState != null)
            m_vibrationState.text = UserProfile.Instance.OnVibration ? "ON" : "OFF";
    }

    private void OnBGMButtonToggledOn()
    {
        SoundManager.Instance.OnPlaySfxAudio(ESoundId.UI_Click_Other);
        if (SoundManager.Instance != null)
            SoundManager.Instance.SetMuteMusic(false);
        UserProfile.Instance.SaveOnMusicGame(true);       
    }

    private void OnBGMButtonToggledOff()
    {
        SoundManager.Instance.OnPlaySfxAudio(ESoundId.UI_Click_Other);
        if (SoundManager.Instance != null)
            SoundManager.Instance.SetMuteMusic(true);
        UserProfile.Instance.SaveOnMusicGame(false);     
    }

    private void OnSFXButtonToggledOn()
    {
        SoundManager.Instance.OnPlaySfxAudio(ESoundId.UI_Click_Other);
        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.SetMuteSFX(false);
            SoundManager.Instance.SetMuteVoice(false);
        }
        UserProfile.Instance.SaveOnSFXGame(true);
    }   
    private void OnSFXButtonToggledOff()
    {
        SoundManager.Instance.OnPlaySfxAudio(ESoundId.UI_Click_Other);
        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.SetMuteSFX(true);
            SoundManager.Instance.SetMuteVoice(true);
        }
        UserProfile.Instance.SaveOnSFXGame(false);
    }
    private void OnVibrationButtonToggledOn()
    {
        SoundManager.Instance.OnPlaySfxAudio(ESoundId.UI_Click_Other);
        UserProfile.Instance.SaveOnVibrationGame(true);
    }
    private void OnVibrationButtonToggledOff()
    {
        SoundManager.Instance.OnPlaySfxAudio(ESoundId.UI_Click_Other);
        UserProfile.Instance.SaveOnVibrationGame(false);       
    }

    //Button restart level
    private void OnLeftButtonPressed()
    {
        SoundManager.Instance.OnPlaySfxAudio(ESoundId.UI_Click_Other);
        Hide();

        UserProfile.Instance.SaveGameData();

        GamePlayController.Instance.RestartLevel();       
    }

    //Button Home
    private void OnRightButtonPressed()
    {
        SoundManager.Instance.OnPlaySfxAudio(ESoundId.UI_Click_Other);
        Hide();

        UserProfile.Instance.SaveGameData();

        GamePlayController.Instance.QuitLevel();       
    }

    //Button Continue
    private void OnMiddleButtonPressed()
    {
        SoundManager.Instance.OnPlaySfxAudio(ESoundId.UI_Click_Other);
        Hide();
        GamePlayController.Instance.LeaveSettingPopupStatus();        
        RestoreFocus();
    }

    private void OnCloseButtonPressed()
    {
        SoundManager.Instance.OnPlaySfxAudio(ESoundId.UI_Click_ButtonNegative);
        Hide();
        if (GamePlayController.Instance != null)
            GamePlayController.Instance.LeaveSettingPopupStatus();
        RestoreFocus();
    }

    public void OnBottomButtonGroupActive(bool isActive)
    {
        m_bottomButtonGroup.SetActive(isActive);
    }
}
