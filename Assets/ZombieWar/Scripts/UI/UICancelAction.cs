using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class UICancelAction : MonoBehaviour, ICancelHandler
{
    [SerializeField] private Button m_closeButton;

    public void OnCancel(BaseEventData eventData)
    {
        if (m_closeButton == null || !m_closeButton.isActiveAndEnabled || !m_closeButton.IsInteractable())
            return;

        m_closeButton.onClick.Invoke();
        eventData.Use();
    }
}
