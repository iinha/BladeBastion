using UnityEngine;

public class LaneWalker : MonoBehaviour
{
    public float guardRadius = 6f;
    public float arriveDistance = 0.6f;
    const float BodyWidth = 0.5f, BodyHeight = 0.9f;

    static Tide tide;
    EnemyCamp camp;
    Vector2 post;
    int nextPoint;

    public bool Marching { get; private set; }

    public void Init(EnemyCamp home)
    {
        camp = home;
        post = home.GuardPost + Random.insideUnitCircle * 1.5f;
        if (tide == null) tide = FindAnyObjectByType<Tide>();
        if (TryGetComponent(out CharacterBase unit)) unit.Walker = this;
        EnsureBody();
        transform.rotation = Quaternion.identity;
        if (TryGetComponent(out Rigidbody2D body)) body.freezeRotation = true;
    }

    public void March()
    {
        Marching = true;
        nextPoint = 1;
    }

    public bool TryGetDestination(Vector2 position, out Vector2 destination)
    {
        destination = post;
        if (camp == null) return false;
        float near = arriveDistance * arriveDistance;
        if (!Marching) return (post - position).sqrMagnitude > near;

        var route = camp.Route;
        while (nextPoint < route.Count && (route[nextPoint] - position).sqrMagnitude <= near) nextPoint++;
        if (nextPoint >= route.Count) return false;
        destination = route[nextPoint];
        return true;
    }

    public bool Allows(Vector2 position, Vector2 target)
    {
        if (camp == null) return true;
        if (!Marching && (target - camp.GuardPost).sqrMagnitude > guardRadius * guardRadius) return false;
        if (tide != null && tide.IsOpen) return true;
        BuildGrid grid = BuildGrid.Instance;
        return grid == null || grid.LandOf(position) == grid.LandOf(target);
    }

    void EnsureBody()
    {
        foreach (Collider2D c in GetComponents<Collider2D>())
            if (!c.isTrigger) return;
        float feet = SortByBase.BaseOffset(GetComponent<Collider2D>());
        float scale = Mathf.Abs(transform.lossyScale.y);
        var body = gameObject.AddComponent<CapsuleCollider2D>();
        body.size = new Vector2(BodyWidth, BodyHeight) / scale;
        body.offset = new Vector2(0f, (feet + BodyHeight * 0.5f) / scale);
    }
}
