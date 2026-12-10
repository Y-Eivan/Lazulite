using System;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Lightweight pointer hover helper used by BattleUIController for sprite-swapping buttons.
/// </summary>
public class UIHoverNotifier : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public Action onEnter;
    public Action onExit;

    public void OnPointerEnter(PointerEventData eventData)
    {
        onEnter?.Invoke();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        onExit?.Invoke();
    }
}
