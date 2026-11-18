using System;
using UnityEngine;

public class WeaponPickup : MonoBehaviour
{
    [SerializeField] private WeaponScriptableObject m_weaponData;
    [SerializeField] private GameObject m_pistolVisual;
    [SerializeField] private GameObject m_rifleVisual;
    [SerializeField] private GameObject m_shotgunVisual;
    private PlayerController m_collectedBy;
    private Action<WeaponPickup> m_release;
    private GameObject m_activeVisual;
    private int m_runVersion;
    private bool m_isDynamic;
    private bool m_isCollecting;

    public void ConfigureDynamic(WeaponScriptableObject data, int runVersion, Action<WeaponPickup> release)
    {
        m_isDynamic = true;
        ResetForPool();
        m_weaponData = data;
        m_runVersion = runVersion;
        m_release = release;
        m_activeVisual = data?.Kind switch
        {
            WeaponKind.Pistol => m_pistolVisual,
            WeaponKind.Rifle => m_rifleVisual,
            WeaponKind.Shotgun => m_shotgunVisual,
            _ => null
        };
        if (m_activeVisual != null)
            m_activeVisual.SetActive(true);
    }

    public bool TryCollect(PlayerController player)
    {
        if (!isActiveAndEnabled || m_isCollecting || m_collectedBy != null ||
            player == null || !player.CanAct || m_weaponData == null)
        {
            return false;
        }

        int runVersion = m_runVersion;
        m_isCollecting = true;
        if (!m_isDynamic)
        {
            // Observe run reset before equipping can invoke WeaponChanged.
            m_collectedBy = player;
            m_collectedBy.RunReset += RestoreForRun;
        }

        bool accepted = player.TryCollectWeapon(m_weaponData);
        // WeaponChanged may end the run and return this pickup to the pool.
        if (!m_isCollecting || runVersion != m_runVersion)
            return accepted;

        m_isCollecting = false;
        if (!accepted)
        {
            DetachFromPlayer();
            return false;
        }

        if (m_isDynamic)
        {
            var release = m_release;
            ResetForPool();
            if (release != null)
                release(this);
            else
                gameObject.SetActive(false);
            return true;
        }

        if (m_collectedBy != null)
            gameObject.SetActive(false);
        return true;
    }

    public void ResetForPool()
    {
        if (!m_isDynamic)
            return;

        DetachFromPlayer();
        m_isCollecting = false;
        m_weaponData = null;
        m_release = null;
        m_runVersion = 0;
        if (m_activeVisual != null)
            m_activeVisual.SetActive(false);
        m_activeVisual = null;
    }

    private void RestoreForRun()
    {
        DetachFromPlayer();
        gameObject.SetActive(true);
    }

    private void DetachFromPlayer()
    {
        if (m_collectedBy != null)
            m_collectedBy.RunReset -= RestoreForRun;
        m_collectedBy = null;
    }

    private void OnDestroy() => DetachFromPlayer();
}
