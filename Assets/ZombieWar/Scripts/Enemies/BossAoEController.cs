using UnityEngine;

[DisallowMultipleComponent]
public sealed class BossAoEController : MonoBehaviour
{
    [SerializeField, Min(0.01f)] private float m_radius = 3f;
    [SerializeField, Min(0.01f)] private float m_windUpDuration = 1.2f;
    [SerializeField, Min(0.01f)] private float m_cooldown = 6f;
    [SerializeField, Min(0.01f)] private float m_damage = 25f;
    [SerializeField] private GameObject m_telegraphPrefab;

    private PlayerStats m_target;
    private GameObject m_telegraph;
    private Vector3 m_center;
    private float m_windUpRemaining;
    private float m_cooldownRemaining;

    public bool IsWindingUp { get; private set; }

    internal bool IsConfigured => enabled && m_telegraphPrefab != null &&
        IsPositive(m_radius) && IsPositive(m_windUpDuration) && IsPositive(m_cooldown) && IsPositive(m_damage);

    public void ResetForSpawn(PlayerStats target)
    {
        CancelAttack();
        m_target = target;
    }

    public bool TickAttack(float gameplayDeltaTime)
    {
        return TickAttack(gameplayDeltaTime, true);
    }

    internal bool TickAttack(float gameplayDeltaTime, bool canStart)
    {
        if (!isActiveAndEnabled || m_target == null || !m_target.isActiveAndEnabled || !m_target.IsAlive)
            return false;
        if (!IsPositive(gameplayDeltaTime))
            return IsWindingUp;

        if (IsWindingUp)
        {
            m_windUpRemaining -= gameplayDeltaTime;
            if (m_windUpRemaining > 0f)
                return true;

            ResolveStomp();
            return false;
        }

        m_cooldownRemaining = Mathf.Max(0f, m_cooldownRemaining - gameplayDeltaTime);
        if (!canStart || m_cooldownRemaining > 0f || !IsInsideDisk(m_target.transform.position, transform.position))
            return false;

        m_center = transform.position;
        m_windUpRemaining = m_windUpDuration;
        IsWindingUp = true;
        ShowTelegraph();
        return true;
    }

    private void ResolveStomp()
    {
        Vector3 hitPosition = m_target.transform.position;
        bool canHit = IsInsideDisk(hitPosition, m_center);
        Vector3 direction = hitPosition - m_center;
        direction.y = 0f;

        // TakeDamage can recycle the boss synchronously through health and death callbacks.
        IsWindingUp = false;
        m_windUpRemaining = 0f;
        m_cooldownRemaining = m_cooldown;
        HideTelegraph();

        if (canHit)
        {
            m_target.TakeDamage(new DamageInfo(m_damage, hitPosition,
                direction.sqrMagnitude > 0.0001f ? direction.normalized : transform.forward, 0f, gameObject));
        }
    }

    public void CancelAttack()
    {
        IsWindingUp = false;
        m_target = null;
        m_center = Vector3.zero;
        m_windUpRemaining = 0f;
        m_cooldownRemaining = 0f;
        HideTelegraph();
    }

    private bool IsInsideDisk(Vector3 position, Vector3 center)
    {
        float x = position.x - center.x;
        float z = position.z - center.z;
        return x * x + z * z <= m_radius * m_radius;
    }

    private void ShowTelegraph()
    {
        Vector3 position = m_center + Vector3.up * 0.04f;
        if (m_telegraph == null)
            m_telegraph = Instantiate(m_telegraphPrefab, position, Quaternion.identity);
        else
            m_telegraph.transform.position = position;

        m_telegraph.transform.localScale = new Vector3(m_radius, 1f, m_radius);
        m_telegraph.SetActive(true);
    }

    private void HideTelegraph()
    {
        if (m_telegraph != null)
            m_telegraph.SetActive(false);
    }

    private void OnDisable()
    {
        CancelAttack();
    }

    private void OnDestroy()
    {
        if (m_telegraph != null)
            Destroy(m_telegraph);
    }

    private static bool IsPositive(float value)
    {
        return value > 0f && !float.IsInfinity(value);
    }
}
