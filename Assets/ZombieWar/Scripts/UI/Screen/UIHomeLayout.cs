using UnityEngine;

[RequireComponent(typeof(RectTransform))]
public sealed class UIHomeLayout : MonoBehaviour
{
    private RectTransform m_rect;

    private void OnEnable()
    {
        m_rect = (RectTransform)transform;
        ApplyLayout();
    }

    private void OnRectTransformDimensionsChange()
    {
        if (m_rect != null)
            ApplyLayout();
    }

    private void ApplyLayout()
    {
        if (m_rect.parent is not RectTransform parent || parent.rect.height <= 0f)
            return;

        bool narrow = parent.rect.width / parent.rect.height < 1.25f;
        Vector2 min = narrow ? new Vector2(0.06f, 0.12f) : new Vector2(0.035f, 0.075f);
        Vector2 max = narrow ? new Vector2(0.94f, 0.88f) : new Vector2(0.49f, 0.925f);
        Rect safe = Screen.safeArea;
        if (Screen.width > 0 && Screen.height > 0 && safe.width > 0 && safe.height > 0)
        {
            Vector2 screenSize = new Vector2(Screen.width, Screen.height);
            Vector2 safeSize = safe.size / screenSize;
            Vector2 safeMin = safe.min / screenSize;
            min = safeMin + Vector2.Scale(min, safeSize);
            max = safeMin + Vector2.Scale(max, safeSize);
        }

        if (m_rect.anchorMin == min && m_rect.anchorMax == max)
            return;

        m_rect.anchorMin = min;
        m_rect.anchorMax = max;
        m_rect.offsetMin = m_rect.offsetMax = Vector2.zero;
    }
}
