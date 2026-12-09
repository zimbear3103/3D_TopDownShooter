using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;
using Utility;

public class UIInGame : UIScreen
{
    private const float m_ammoPickupDisplayDuration = 1.5f;

    [Header("Top UI")]
    [SerializeField] private Button m_settingButton;
    [SerializeField] private TextMeshProUGUI m_timerText;

    [FormerlySerializedAs("m_statsGunText")]
    [SerializeField] private TextMeshProUGUI m_gunText;
    [SerializeField] private TextMeshProUGUI m_statsText;
    [SerializeField] private TextMeshProUGUI m_playerHealthText;
    [SerializeField] private Image m_playerHealthFill;
    [SerializeField] private GameObject m_criticalHealthLabel;
    [SerializeField] private TextMeshProUGUI m_ammoPickupText;
    [SerializeField] private CanvasGroup m_ammoPickupToast;
    [Header("Run Counters")]
    [SerializeField] private TextMeshProUGUI m_waveText;
    [SerializeField] private TextMeshProUGUI m_killText;
    [Header("Boss Health")]
    [SerializeField] private GameObject m_bossHealthRoot;
    [SerializeField] private Image m_bossHealthFill;
    [SerializeField] private TMP_Text m_bossHealthText;
    [Header("Gameplay Actions")]
    [SerializeField] private Button m_bombButton;
    [SerializeField] private Button m_swapButton;
    [SerializeField] private Button m_reloadButton;
    [SerializeField] private DamageNumberPresenter m_damageNumbers;
    [Header("Layout")]
    [SerializeField] private RectTransform m_safeArea;
    [SerializeField] private RectTransform[] m_topPanels;
    [SerializeField] private RectTransform[] m_touchControls;

    private WeaponController m_displayedWeapon;
    private WeaponKind? m_displayedWeaponKind;
    private int m_displayedAmmoInMagazine;
    private int m_displayedReserveAmmo;
    private int m_displayedBombCount;
    private int m_displayedRemainingSeconds;
    private int m_displayedKillCount = -1;
    private float m_displayedHealth;
    private float m_displayedMaxHealth;
    private float m_layoutWidth;
    private float m_ammoPickupDisplayUntil;
    private ZombieStats m_boundBoss;
    private CanvasGroup m_modalGate;

    private void OnEnable()
    {
        if (m_settingButton != null)
            m_settingButton.onClick.AddListener(OnSettingButtonPressed);
        if (m_bombButton != null)
            m_bombButton.onClick.AddListener(OnBombButtonPressed);
        if (m_swapButton != null)
            m_swapButton.onClick.AddListener(OnSwapButtonPressed);
        if(m_reloadButton != null)
            m_reloadButton.onClick.AddListener(OnReloadButtonPressed);

        RefreshHud(true);
    }

    public override void Show()
    {
        base.Show();
        SetControlsAvailable(true);
        RefreshHud(true);
    }

    public void SetControlsAvailable(bool available)
    {
        if (m_panel == null)
            return;

        if (m_modalGate == null)
            m_modalGate = m_panel.GetComponent<CanvasGroup>();
        if (m_modalGate == null)
            m_modalGate = m_panel.AddComponent<CanvasGroup>();

        m_modalGate.interactable = available;
        m_modalGate.blocksRaycasts = available;
    }

    public override void Hide()
    {
        ClearBoss();
        base.Hide();
    }

    private void LateUpdate()
    {
        RefreshLayout();
        RefreshHud();
        if (m_ammoPickupDisplayUntil > 0f && Time.time >= m_ammoPickupDisplayUntil)
            ClearAmmoPickup();
    }

    private void OnDisable()
    {
        if (m_settingButton != null)
            m_settingButton.onClick.RemoveListener(OnSettingButtonPressed);
        if (m_bombButton != null)
            m_bombButton.onClick.RemoveListener(OnBombButtonPressed);
        if (m_swapButton != null)
            m_swapButton.onClick.RemoveListener(OnSwapButtonPressed);
        if (m_reloadButton != null)
            m_reloadButton.onClick.RemoveListener(OnReloadButtonPressed);
        ClearAmmoPickup();
        ClearDamageNumbers();
        ClearBoss();
    }

    public void BindBoss(ZombieStats stats)
    {
        if (stats == null || !stats.IsAlive || !isActiveAndEnabled || m_panel == null || !m_panel.activeInHierarchy ||
            m_bossHealthRoot == null || m_bossHealthFill == null || m_bossHealthText == null)
        {
            ClearBoss();
            return;
        }

        if (m_boundBoss != stats)
        {
            ClearBoss();
            m_boundBoss = stats;
            m_boundBoss.HealthChanged += OnBossHealthChanged;
        }

        OnBossHealthChanged(stats.CurrentHealth, stats.MaxHealth);
    }

    public void ClearBoss()
    {
        if (m_boundBoss != null)
            m_boundBoss.HealthChanged -= OnBossHealthChanged;

        m_boundBoss = null;
        if (m_bossHealthRoot != null)
            m_bossHealthRoot.SetActive(false);
    }

    private void OnBossHealthChanged(float current, float maximum)
    {
        // Earlier health listeners can rebind the HUD during the same event.
        if (m_boundBoss == null || current != m_boundBoss.CurrentHealth || maximum != m_boundBoss.MaxHealth)
            return;

        if (current <= 0f)
        {
            ClearBoss();
            return;
        }

        m_bossHealthFill.fillAmount = current / maximum;
        m_bossHealthText.SetText("BOSS  {0}/{1}", Mathf.Ceil(current), Mathf.Ceil(maximum));
        m_bossHealthRoot.SetActive(true);
    }

    public void ShowDamageNumber(float amount, Vector3 worldPosition)
    {
        if (isActiveAndEnabled && m_damageNumbers != null)
            m_damageNumbers.ShowDamage(amount, worldPosition);
    }

    internal void ClearDamageNumbers()
    {
        if (m_damageNumbers != null)
            m_damageNumbers.Clear();
    }

    public void ShowAmmoPickup(WeaponKind kind, int acceptedRounds)
    {
        if (m_ammoPickupText == null || acceptedRounds <= 0 || !isActiveAndEnabled)
            return;

        m_ammoPickupText.text = $"Picked up {acceptedRounds} {kind} ammo";
        if (m_ammoPickupToast != null)
            m_ammoPickupToast.alpha = 1f;
        m_ammoPickupDisplayUntil = Time.time + m_ammoPickupDisplayDuration;
    }

    internal void ClearAmmoPickup()
    {
        m_ammoPickupDisplayUntil = 0f;
        if (m_ammoPickupText != null)
            m_ammoPickupText.text = string.Empty;
        if (m_ammoPickupToast != null)
            m_ammoPickupToast.alpha = 0f;
    }

    public void SetWaveNumber(int waveNumber)
    {
        if (m_waveText == null)
            return;

        if (waveNumber <= 0)
        {
            m_waveText.text = string.Empty;
            return;
        }

        LevelManager levelManager = LevelManager.Instance;
        LevelScriptableObject level = levelManager != null ? levelManager.CurrentLevel : null;
        int waveCount = level != null ? level.Waves.Count : 0;
        m_waveText.text = waveCount > 0 ? $"Wave {waveNumber}/{waveCount}" : $"Wave {waveNumber}";
    }

    private void RefreshHud(bool force = false)
    {
        GamePlayController gameController = GamePlayController.Instance;
        if (force)
            BindBoss(gameController != null && gameController.IsRunActive ? gameController.ActiveBossStats : null);

        PlayerController player = gameController != null ? gameController.Player : null;
        WeaponController weapon = player != null ? player.ActiveWeapon : null;
        WeaponScriptableObject weaponData = weapon != null ? weapon.Data : null;
        WeaponKind? weaponKind = weaponData != null ? weaponData.Kind : (WeaponKind?)null;
        int ammoInMagazine = weapon != null ? weapon.AmmoInMagazine : 0;
        int reserveAmmo = weapon != null ? weapon.ReserveAmmo : 0;
        int bombCount = player != null ? player.BombCount : 0;
        PlayerStats playerStats = player != null ? player.Stats : null;
        float health = playerStats != null ? playerStats.CurrentHealth : 0f;
        float maxHealth = playerStats != null ? playerStats.MaxHealth : 0f;
        int remainingSeconds = GetTimerDisplaySeconds(gameController != null ? gameController.RemainingTime : 0f);
        int killCount = gameController != null && gameController.IsRunActive ? gameController.KillCount : -1;

        if (m_killText != null && (force || killCount != m_displayedKillCount))
        {
            m_killText.text = killCount >= 0 ? $"Kills {killCount}" : string.Empty;
            m_displayedKillCount = killCount;
        }

        if (force || remainingSeconds != m_displayedRemainingSeconds)
        {
            if (m_timerText != null)
                m_timerText.text = $"{remainingSeconds / 60:00}:{remainingSeconds % 60:00}";
        }

        if (force || weapon != m_displayedWeapon || weaponKind != m_displayedWeaponKind)
        {
            if (m_gunText != null)
                m_gunText.text = weaponKind.HasValue ? weaponKind.Value.ToString() : "-";
        }

        if (force || ammoInMagazine != m_displayedAmmoInMagazine ||
            reserveAmmo != m_displayedReserveAmmo || bombCount != m_displayedBombCount)
        {
            if (m_statsText != null)
                m_statsText.text = $"{ammoInMagazine}/{reserveAmmo} Bomb: {bombCount}";
        }

        if (force || health != m_displayedHealth || maxHealth != m_displayedMaxHealth)
        {
            float healthFraction = maxHealth > 0f ? Mathf.Clamp01(health / maxHealth) : 0f;
            bool critical = maxHealth > 0f && healthFraction <= 0.25f;
            if (m_playerHealthText != null)
            {
                m_playerHealthText.text = $"Health: {health}";
                m_playerHealthText.color = critical ? new Color32(255, 151, 140, 255) : new Color32(244, 239, 225, 255);
            }
            if (m_playerHealthFill != null)
            {
                m_playerHealthFill.fillAmount = healthFraction;
                m_playerHealthFill.color = critical ? new Color32(230, 106, 89, 255) : new Color32(161, 190, 153, 255);
            }
            if (m_criticalHealthLabel != null)
                m_criticalHealthLabel.SetActive(critical);
        }

        bool canAct = gameController != null && gameController.IsGamePlaying && player != null;
        if (m_bombButton != null)
            m_bombButton.interactable = canAct && bombCount > 0;
        if (m_reloadButton != null)
            m_reloadButton.interactable = canAct && weapon != null && !weapon.IsReloading &&
                ammoInMagazine < weapon.MagazineCapacity && reserveAmmo > 0;
        if (m_swapButton != null)
            m_swapButton.interactable = canAct && weapon != null;

        m_displayedWeapon = weapon;
        m_displayedWeaponKind = weaponKind;
        m_displayedAmmoInMagazine = ammoInMagazine;
        m_displayedReserveAmmo = reserveAmmo;
        m_displayedBombCount = bombCount;
        m_displayedRemainingSeconds = remainingSeconds;
        m_displayedHealth = health;
        m_displayedMaxHealth = maxHealth;
    }

    private void RefreshLayout()
    {
        if (m_safeArea == null || m_safeArea.rect.width <= 0f || Mathf.Approximately(m_safeArea.rect.width, m_layoutWidth))
            return;

        m_layoutWidth = m_safeArea.rect.width;
        ResizePanels(m_topPanels, Mathf.Min(1f, m_layoutWidth / 580f));
        ResizePanels(m_touchControls, Mathf.Min(1f, m_layoutWidth / 420f));
    }

    private static void ResizePanels(RectTransform[] panels, float factor)
    {
        if (panels == null)
            return;
        foreach (RectTransform panel in panels)
        {
            if (panel != null)
                panel.localScale = new Vector3(factor, factor, 1f);
        }
    }

    private static int GetTimerDisplaySeconds(float remainingTime)
    {
        if (float.IsNaN(remainingTime) || float.IsInfinity(remainingTime) || remainingTime <= 0f)
            return 0;

        return remainingTime >= int.MaxValue ? int.MaxValue : Mathf.CeilToInt(remainingTime);
    }

    private void OnSettingButtonPressed()
    {
        UIManager.Instance?.GetUIPopup<UISettingPopup>()?.SetReturnFocus(m_settingButton);
        GamePlayController.Instance.EnterSettingPopupStatus();
        SoundManager.Instance.OnPlaySfxAudio(ESoundId.UI_Click_Other);
    }

    private void OnBombButtonPressed()
    {
        PlayerController player = GetActivePlayer();
        if (player != null) player.OnThrowBomb();
    }
    private void OnReloadButtonPressed()
    {
        PlayerController player = GetActivePlayer();
        if (player != null) player.onReloadGun();
    }
    private void OnSwapButtonPressed()
    {
        PlayerController player = GetActivePlayer();
        if (player != null) player.SwitchWeapon();
    }

    private PlayerController GetActivePlayer()
    {
        GamePlayController gameController = GamePlayController.Instance;
        return gameController != null && gameController.IsGamePlaying ? gameController.Player : null;
    }
}
