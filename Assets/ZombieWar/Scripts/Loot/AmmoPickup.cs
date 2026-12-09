using System;
using UnityEngine;

public class AmmoPickup : MonoBehaviour
{
    private WeaponKind m_kind;
    private int m_runVersion;
    private Action<AmmoPickup> m_release;
    private Action<WeaponKind, int, Vector3> m_collected;

    public int RemainingRounds { get; private set; }
    internal int RunVersion => m_runVersion;

    public void Configure(WeaponKind kind, int rounds, int runVersion,
        Action<AmmoPickup> release, Action<WeaponKind, int, Vector3> collected)
    {
        m_kind = kind;
        RemainingRounds = Mathf.Max(0, rounds);
        m_runVersion = runVersion;
        m_release = release;
        m_collected = collected;
    }

    public int TryCollect(PlayerController player)
    {
        if (!isActiveAndEnabled || RemainingRounds <= 0 || player == null)
            return 0;

        int accepted = player.TryCollectAmmo(m_kind, RemainingRounds);
        if (accepted <= 0)
            return 0;

        RemainingRounds -= accepted;
        WeaponKind kind = m_kind;
        Vector3 position = transform.position;
        var collected = m_collected;
        if (RemainingRounds == 0)
        {
            var release = m_release;
            m_release = null;
            m_collected = null;
            if (release != null)
                release(this);
            else
            {
                ResetForPool();
                gameObject.SetActive(false);
            }
        }

        collected?.Invoke(kind, accepted, position);
        return accepted;
    }

    public void ResetForPool()
    {
        RemainingRounds = 0;
        m_kind = default;
        m_runVersion = 0;
        m_release = null;
        m_collected = null;
    }

    private void OnTriggerEnter(Collider other) => CollectFromCollider(other);

    private void OnTriggerStay(Collider other) => CollectFromCollider(other);

    private void CollectFromCollider(Collider other)
    {
        PlayerController player = other.GetComponentInParent<PlayerController>();
        if (player != null)
            TryCollect(player);
    }
}
