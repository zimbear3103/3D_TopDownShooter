using System;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(RectTransform))]
public class DamageNumberPresenter : MonoBehaviour
{
    private const int m_capacity = 64;
    private const float m_horizontalSpacing = 40f;
    private const float m_verticalSpacing = 22f;
    private const int m_columns = 5;

    [SerializeField] private DamageNumberView m_numberPrefab;

    private readonly Stack<DamageNumberView> m_available = new(m_capacity);
    private readonly List<DamageNumberView> m_active = new(m_capacity);
    private Action<DamageNumberView> m_release;
    private RectTransform m_layer;

    private void Awake()
    {
        m_layer = (RectTransform)transform;
        m_release = Release;

        if (m_numberPrefab == null || !m_numberPrefab.IsConfigured)
            return;

        for (int index = 0; index < m_capacity; index++)
        {
            DamageNumberView view = Instantiate(m_numberPrefab, m_layer, false);
            view.gameObject.SetActive(false);
            m_available.Push(view);
        }
    }

    private void OnDisable()
    {
        Clear();
    }

    public void ShowDamage(float amount, Vector3 worldPosition)
    {
        if (!isActiveAndEnabled || !float.IsFinite(amount) || amount <= 0f ||
            !float.IsFinite(worldPosition.x) || !float.IsFinite(worldPosition.y) || !float.IsFinite(worldPosition.z))
            return;

        Camera worldCamera = Camera.main;
        if (worldCamera == null)
            return;

        Vector3 screenPosition = worldCamera.WorldToScreenPoint(worldPosition);
        if (!float.IsFinite(screenPosition.x) || !float.IsFinite(screenPosition.y) ||
            !float.IsFinite(screenPosition.z) || screenPosition.z <= 0f ||
            !RectTransformUtility.ScreenPointToLocalPointInRectangle(m_layer, screenPosition, null, out Vector2 position) ||
            !float.IsFinite(position.x) || !float.IsFinite(position.y))
            return;

        if (m_active.Count == m_capacity)
            Release(m_active[0]);

        if (m_available.Count == 0)
            return;

        DamageNumberView view = m_available.Pop();
        position = FindOpenPosition(position);
        m_active.Add(view);
        view.Show(amount, position, m_release);
    }

    public void Clear()
    {
        while (m_active.Count > 0)
            Release(m_active[m_active.Count - 1]);
    }

    // Give simultaneous pellets a readable position next to the first hit.
    private Vector2 FindOpenPosition(Vector2 origin)
    {
        for (int index = 0; index < m_capacity; index++)
        {
            int column = index % m_columns;
            int offset = (column + 1) / 2;
            if (column % 2 != 0)
                offset = -offset;

            Vector2 candidate = origin + new Vector2(offset * m_horizontalSpacing, index / m_columns * m_verticalSpacing);
            if (!OverlapsActiveNumber(candidate))
                return candidate;
        }

        return origin;
    }

    private bool OverlapsActiveNumber(Vector2 position)
    {
        foreach (DamageNumberView view in m_active)
        {
            Vector2 difference = view.Position - position;
            if (Mathf.Abs(difference.x) < m_horizontalSpacing && Mathf.Abs(difference.y) < m_verticalSpacing)
                return true;
        }

        return false;
    }

    private void Release(DamageNumberView view)
    {
        if (!m_active.Remove(view))
            return;

        view.Hide();
        m_available.Push(view);
    }
}
