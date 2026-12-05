using UnityEngine.EventSystems;
using UnityEngine.UI;

internal static class UISelection
{
    public static void Focus(Selectable target)
    {
        if (target != null && target.isActiveAndEnabled && target.IsInteractable() && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(target.gameObject);
    }
}
