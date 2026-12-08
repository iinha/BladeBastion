using UnityEngine;
using UnityEngine.EventSystems;

public class Joystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    [SerializeField] RectTransform knob;
    [SerializeField] float radius = 80f;
    [SerializeField, Range(0f, 0.9f)] float deadZone = 0.2f;

    public Vector2 Value { get; private set; }

    public void OnPointerDown(PointerEventData data) => OnDrag(data);

    public void OnDrag(PointerEventData data)
    {
        var area = (RectTransform)transform;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            area, data.position, data.pressEventCamera, out Vector2 point);

        Vector2 pull = Vector2.ClampMagnitude(point - area.rect.center, radius);
        knob.anchoredPosition = pull;
        Value = pull / radius;
        if (Value.magnitude < deadZone) Value = Vector2.zero;
    }

    public void OnPointerUp(PointerEventData data) => Release();
    void OnDisable() => Release();

    void Release()
    {
        Value = Vector2.zero;
        knob.anchoredPosition = Vector2.zero;
    }
}
