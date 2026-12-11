using UnityEngine;

public class GuardPost : MonoBehaviour, IWalker
{
    public float guardRadius = 6f;
    public float arriveDistance = 0.5f;
    // Đã đứng yên thì chỉ đi lại khi bị đẩy xa hơn mức này, tránh hai con đứng sát nhau đẩy qua đẩy lại.
    public float leaveDistance = 1.2f;

    Vector2 post;
    bool resting;
    public Vector2 Post => post;
    CharacterBase unit;

    public void Init(Vector2 slot, bool placeHere)
    {
        unit = GetComponent<CharacterBase>();
        if (unit != null) unit.Walker = this;
        post = transform.position;
        for (int i = 0; i < 8; i++)
        {
            Vector2 point = slot + (i == 0 ? Vector2.zero : Random.insideUnitCircle * 0.5f);
            if (IsFree(point)) { post = point; break; }
        }
        if (!placeHere) return;
        transform.position = post;
        if (TryGetComponent(out Rigidbody2D body)) body.position = post;
    }

    bool IsFree(Vector2 point)
    {
        CapsuleCollider2D body = null;
        foreach (CapsuleCollider2D c in GetComponentsInChildren<CapsuleCollider2D>())
            if (!c.isTrigger) { body = c; break; }
        if (body == null) return true;
        Vector2 scale = body.transform.lossyScale;
        scale = new Vector2(Mathf.Abs(scale.x), Mathf.Abs(scale.y));
        Vector2 center = point + Vector2.Scale(body.offset, scale);
        var filter = new ContactFilter2D { useTriggers = false, useLayerMask = true,
            layerMask = LayerMask.GetMask("Default", "AllyBuilding", "Resource") };
        return Physics2D.OverlapBox(center, Vector2.Scale(body.size, scale), 0f, filter, new Collider2D[1]) == 0;
    }

    Vector2 lastPos;
    float stillSince;

    public bool TryGetDestination(Vector2 position, out Vector2 destination)
    {
        destination = post;
        float sqr = (post - position).sqrMagnitude;
        if (resting && sqr <= leaveDistance * leaveDistance) return false;
        resting = false;
        if (sqr <= arriveDistance * arriveDistance) { resting = true; return false; }
        if ((position - lastPos).sqrMagnitude > 0.01f) { lastPos = position; stillSince = Time.time; }
        else if (sqr < 1.5f * 1.5f && Time.time - stillSince > 1.5f) { post = position; resting = true; return false; }
        return true;
    }

    public bool Allows(Vector2 position, Vector2 target)
    {
        if ((target - post).sqrMagnitude > guardRadius * guardRadius) return false;
        BuildGrid grid = BuildGrid.Instance;
        if (grid == null || grid.LandOf(post) == grid.LandOf(target)) return true;
        float range = unit.interactRange;
        return unit is ArcherAI && (target - position).sqrMagnitude <= range * range;
    }
}
