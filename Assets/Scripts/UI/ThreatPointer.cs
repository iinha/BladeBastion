using UnityEngine;
using UnityEngine.UI;

// Icon kiếm ở mép màn hình, chỉ về lính địch gần nhất đang giao tranh ngoài màn hình.
public class ThreatPointer : MonoBehaviour
{
    const float ScanInterval = 0.25f;
    const float Margin = 70f;      // đơn vị canvas, khoảng cách từ mép màn hình
    const float Size = 80f;

    Transform player;
    RectTransform root;
    RectTransform arrowPivot;
    Canvas canvas;
    Transform threat;
    float nextScan;

    public static ThreatPointer Create(Transform canvasRoot, Transform player, Sprite back, Sprite icon, Sprite arrow)
    {
        var go = new GameObject("ThreatPointer", typeof(RectTransform));
        var rect = (RectTransform)go.transform;
        rect.SetParent(canvasRoot, false);
        rect.sizeDelta = new Vector2(Size, Size);

        if (arrow != null)
        {
            var pivot = new GameObject("ArrowPivot", typeof(RectTransform)).GetComponent<RectTransform>();
            pivot.SetParent(rect, false);
            Image arrowImage = AddImage("Arrow", pivot, arrow, Size * 0.55f);
            arrowImage.rectTransform.anchoredPosition = new Vector2(Size * 0.62f, 0f);
            arrowImage.rectTransform.localScale = new Vector3(-1f, 1f, 1f); // ảnh gốc chỉ sang trái
            go.AddComponent<ThreatPointer>().arrowPivot = pivot;
        }
        else go.AddComponent<ThreatPointer>();

        AddImage("Back", rect, back, Size);
        AddImage("Icon", rect, icon, Size * 0.62f);

        ThreatPointer pointer = go.GetComponent<ThreatPointer>();
        pointer.player = player;
        pointer.root = rect;
        pointer.canvas = canvasRoot.GetComponentInParent<Canvas>();
        pointer.Show(false);
        return pointer;
    }

    static Image AddImage(string name, RectTransform parent, Sprite sprite, float size)
    {
        var image = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
        image.rectTransform.SetParent(parent, false);
        image.rectTransform.sizeDelta = new Vector2(size, size);
        image.sprite = sprite;
        image.preserveAspect = true;
        image.raycastTarget = false;
        return image;
    }

    void LateUpdate()
    {
        Camera cam = Camera.main;
        if (cam == null) return;

        if (Time.time >= nextScan)
        {
            nextScan = Time.time + ScanInterval;
            threat = FindThreat(cam);
        }
        if (threat == null || OnScreen(cam, threat.position))
        {
            threat = null;
            Show(false);
            return;
        }
        Show(true);
        Place(cam, threat.position);
    }

    Transform FindThreat(Camera cam)
    {
        Vector2 from = player != null ? (Vector2)player.position : (Vector2)cam.transform.position;
        Transform best = null;
        float bestDistance = float.MaxValue;
        foreach (LaneWalker walker in LaneWalker.All)
        {
            if (walker == null || walker.Unit == null || !walker.Unit.InCombat) continue;
            Vector2 position = walker.transform.position;
            if (OnScreen(cam, position)) continue;
            float distance = (position - from).sqrMagnitude;
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = walker.transform;
            }
        }
        return best;
    }

    void Place(Camera cam, Vector3 worldPosition)
    {
        Vector2 center = new Vector2(Screen.width, Screen.height) * 0.5f;
        Vector3 screen = cam.WorldToScreenPoint(worldPosition);
        Vector2 direction = (Vector2)screen - center;
        if (screen.z < 0f) direction = -direction;
        if (direction.sqrMagnitude < 0.01f) direction = Vector2.up;

        float scale = canvas != null ? canvas.scaleFactor : 1f;
        float margin = Margin * scale;
        Vector2 half = center - new Vector2(margin, margin);
        float t = Mathf.Min(half.x / Mathf.Max(Mathf.Abs(direction.x), 0.001f),
                            half.y / Mathf.Max(Mathf.Abs(direction.y), 0.001f));
        root.position = center + direction * t;

        if (arrowPivot != null)
            arrowPivot.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
    }

    void Show(bool visible)
    {
        foreach (Transform child in root) child.gameObject.SetActive(visible);
    }

    static bool OnScreen(Camera cam, Vector3 position)
    {
        Vector3 view = cam.WorldToViewportPoint(position);
        return view.z > 0f && view.x > 0f && view.x < 1f && view.y > 0f && view.y < 1f;
    }
}
