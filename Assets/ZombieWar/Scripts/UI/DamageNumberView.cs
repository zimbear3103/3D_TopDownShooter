using System;
using System.Globalization;
using TMPro;
using UnityEngine;

[RequireComponent(typeof(RectTransform))]
public class DamageNumberView : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI m_label;
    [SerializeField, Min(0.01f)] private float m_lifetime = 0.65f;
    [SerializeField, Min(0f)] private float m_rise = 26f;

    private Action<DamageNumberView> m_release;
    private Vector2 m_startPosition;
    private float m_elapsed;

    private RectTransform Rect => (RectTransform)transform;
    internal bool IsConfigured => m_label != null;
    internal Vector2 Position => Rect.anchoredPosition;

    internal void Show(float amount, Vector2 position, Action<DamageNumberView> release)
    {
        m_release = release;
        m_elapsed = 0f;
        m_startPosition = position;
        Rect.anchoredPosition = position;
        Rect.SetAsLastSibling();
        m_label.text = amount.ToString(CultureInfo.InvariantCulture);
        m_label.alpha = 1f;
        gameObject.SetActive(true);
    }

    internal void Hide()
    {
        m_release = null;
        gameObject.SetActive(false);
    }

    private void Update()
    {
        if (m_release == null || Time.deltaTime <= 0f)
            return;

        m_elapsed += Time.deltaTime;
        if (m_elapsed >= m_lifetime)
        {
            m_release(this);
            return;
        }

        float progress = m_elapsed / m_lifetime;
        Rect.anchoredPosition = m_startPosition + Vector2.up * (progress * m_rise);
        m_label.alpha = 1f - Mathf.InverseLerp(0.5f, 1f, progress);
    }
}
