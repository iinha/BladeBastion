using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public static class TapInput
{
    static readonly List<RaycastResult> hits = new List<RaycastResult>();
    static PointerEventData pointer;

    public static bool TryGetTap(out Vector2 screen)
    {
        for (int i = 0; i < Input.touchCount; i++)
        {
            Touch touch = Input.GetTouch(i);
            if (touch.phase != TouchPhase.Began) continue;
            screen = touch.position;
            return true;
        }
        if (Input.touchCount == 0 && Input.GetMouseButtonDown(0))
        {
            screen = Input.mousePosition;
            return true;
        }
        screen = default;
        return false;
    }

    public static GameObject UiAt(Vector2 screen)
    {
        EventSystem events = EventSystem.current;
        if (events == null) return null;
        if (pointer == null) pointer = new PointerEventData(events);
        pointer.position = screen;
        hits.Clear();
        events.RaycastAll(pointer, hits);
        foreach (RaycastResult hit in hits)
            if (hit.module is GraphicRaycaster) return hit.gameObject;
        return null;
    }
}
