using UnityEngine;

public class SortByBase : MonoBehaviour
{
    float baseOffset;

    void Awake()
    {
        if (TryGetComponent(out SpriteRenderer look)) look.spriteSortPoint = SpriteSortPoint.Pivot;
        baseOffset = BaseOffset(GetComponent<Collider2D>());
        Apply();
    }

    void LateUpdate() => Apply();

    void Apply()
    {
        Vector3 p = transform.position;
        if (p.z != baseOffset) transform.position = new Vector3(p.x, p.y, baseOffset);
    }

    public static float BaseOffset(Collider2D body)
    {
        if (body == null) return 0f;
        float scale = Mathf.Abs(body.transform.lossyScale.y);
        switch (body)
        {
            case BoxCollider2D box: return (box.offset.y - box.size.y * 0.5f) * scale;
            case CapsuleCollider2D capsule: return (capsule.offset.y - capsule.size.y * 0.5f) * scale;
            case CircleCollider2D circle: return (circle.offset.y - circle.radius) * scale;
            default: return body.bounds.min.y - body.transform.position.y;
        }
    }
}
