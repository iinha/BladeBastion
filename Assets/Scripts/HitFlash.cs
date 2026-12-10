using UnityEngine;

// Lóe đỏ ngắn khi bị Player đánh trúng. Tự gắn vào mục tiêu lần đầu bị đánh.
public class HitFlash : MonoBehaviour
{
    const float Length = 0.1f;
    static readonly Color Tint = new Color(1f, 0.35f, 0.35f, 1f);

    SpriteRenderer look;
    Color normal;
    float endTime;

    public static void Play(GameObject target)
    {
        if (!target.TryGetComponent(out HitFlash flash)) flash = target.AddComponent<HitFlash>();
        flash.Begin();
    }

    void Begin()
    {
        if (look == null)
        {
            look = GetComponentInChildren<SpriteRenderer>();
            if (look == null) return;
        }
        if (!enabled || endTime <= 0f) normal = look.color;
        look.color = normal * Tint;
        endTime = Time.time + Length;
        enabled = true;
    }

    void Update()
    {
        if (look == null || Time.time < endTime) return;
        look.color = normal;
        endTime = 0f;
        enabled = false;
    }
}
