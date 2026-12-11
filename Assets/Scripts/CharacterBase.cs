using UnityEngine;

public interface IWalker
{
    bool TryGetDestination(Vector2 position, out Vector2 destination);
    bool Allows(Vector2 position, Vector2 target);
}

public abstract class CharacterBase : MonoBehaviour
{
    public LayerMask targetLayer;
    public float visionRange=10f;
    public float interactRange=1f;
    public float moveSpeed=2f;
    protected Transform currentTarget;
    public bool InCombat => currentTarget != null;
    public IWalker Walker { get; set; }
    protected Rigidbody2D rb;
    protected Animator animator;

    [Header("Né vật cản")]
    [SerializeField] protected LayerMask obstacleLayers;
    [SerializeField] float stuckTime = 2f;
    [SerializeField] float stuckDistance = 0.3f;
    [SerializeField] float giveUpTime = 5f;

    const float BodyWidth = 0.5f, BodyHeight = 0.9f;
    Collider2D solid;
    int detourSide;
    readonly RaycastHit2D[] castHits = new RaycastHit2D[4];
    Vector2 checkPoint;
    float checkTime, lastMoveTime;
    Transform ignored;
    float ignoreUntil;

    protected virtual void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.freezeRotation = true;
        animator=GetComponent<Animator>();
        if (obstacleLayers == 0) obstacleLayers = LayerMask.GetMask("Default", "AllyBuilding");
        EnsureBody();
    }

    protected virtual bool Crowds => true;

    void EnsureBody()
    {
        if (Solid() != null) return;
        float feet = SortByBase.BaseOffset(GetComponent<Collider2D>());
        float scale = Mathf.Abs(transform.lossyScale.y);
        GameObject owner = gameObject;
        if (Crowds)
        {
            owner = new GameObject("Body");
            bool ally = gameObject.layer == LayerMask.NameToLayer("AllyHurt");
            owner.layer = LayerMask.NameToLayer(ally ? "AllyBody" : "EnemyBody");
            owner.transform.SetParent(transform, false);
        }
        var body = owner.AddComponent<CapsuleCollider2D>();
        body.size = new Vector2(BodyWidth, BodyHeight) / scale;
        body.offset = new Vector2(0f, (feet + BodyHeight * 0.5f) / scale);
        solid = body;
    }
    protected virtual void Update()
    {
        FindClosestTarget();

        if (currentTarget != null)
        {
            float distance = Vector2.Distance(transform.position,currentTarget.position);
            if (distance <= interactRange)
            {
                rb.linearVelocity = Vector2.zero;
                InteractAction();
            }
            else
            {
                MoveAction();
            }
        }
        else if (Walker != null && Walker.TryGetDestination(transform.position, out Vector2 point))
        {
            WalkTo(point);
        }
        else
        {
            rb.linearVelocity = Vector2.zero;
            IdleAction();
        }
    }
    protected virtual void FindClosestTarget()
    {
        Collider2D[] targetsInRange = Physics2D.OverlapCircleAll(transform.position, visionRange, targetLayer);

        float minSqrDist = Mathf.Infinity;
        Transform closestTarget = null;

        foreach (Collider2D target in targetsInRange)
        {
            if (target.transform == ignored && Time.time < ignoreUntil) continue;
            if (Walker != null && !Walker.Allows(transform.position, target.transform.position)) continue;
            float sqrDist = ((Vector2)target.transform.position - (Vector2)transform.position).sqrMagnitude;
            if (sqrDist < minSqrDist)
            {
                minSqrDist = sqrDist;
                closestTarget = target.transform;
            }
        }

        currentTarget = closestTarget;
    }
    protected void WalkTo(Vector2 point)
    {
        Vector2 direction = MoveToward(point - (Vector2)transform.position);
        animator.SetFloat("Speed", moveSpeed);
        if (Mathf.Abs(direction.x) > 0.01f)
        {
            Vector3 scale = transform.localScale;
            scale.x = Mathf.Abs(scale.x) * Mathf.Sign(direction.x);
            transform.localScale = scale;
        }
    }

    protected Vector2 MoveToward(Vector2 toGoal)
    {
        Vector2 direction = Steer(toGoal);
        rb.linearVelocity = direction * moveSpeed;
        CheckStuck();
        return direction;
    }

    Vector2 Steer(Vector2 toGoal)
    {
        Vector2 desired = toGoal.normalized;
        Collider2D body = Solid();
        if (body == null) return desired;

        int bodyLayer = body.gameObject.layer;
        bool crowd = bodyLayer == LayerMask.NameToLayer("AllyBody") || bodyLayer == LayerMask.NameToLayer("EnemyBody");
        int campLayer = LayerMask.NameToLayer("EnemyHurt");
        int mask = crowd ? obstacleLayers | (1 << bodyLayer) | (1 << campLayer) : obstacleLayers;
        var filter = new ContactFilter2D { useTriggers = false, useLayerMask = true, layerMask = mask };
        int count = body.Cast(desired, filter, castHits, 0.5f);
        RaycastHit2D hit = default;
        for (int i = 0; i < count; i++)
        {
            if (IsTarget(castHits[i].collider)) continue;
            // Layer EnemyHurt còn có thân lính địch; chỉ coi nhà trại là vật cản.
            if (castHits[i].collider.gameObject.layer == campLayer && !castHits[i].collider.TryGetComponent(out CampBuilding _)) continue;
            if (hit.collider == null || castHits[i].distance < hit.distance) hit = castHits[i];
        }

        if (hit.collider == null || hit.distance >= toGoal.magnitude)
        {
            detourSide = 0;
            return desired;
        }
        // Gặp lính cùng phe phía trước: cả hai cùng lách sang phải của mình nên đi ngược chiều sẽ tránh được nhau,
        // không đâm đầu đẩy qua đẩy lại.
        if (crowd && hit.collider.gameObject.layer == bodyLayer)
            return (new Vector2(desired.y, -desired.x) + desired * 0.4f).normalized;
        Vector2 tangent = new Vector2(-hit.normal.y, hit.normal.x);
        if (detourSide == 0) detourSide = Vector2.Dot(tangent, desired) >= 0f ? 1 : -1;
        return tangent * detourSide;
    }

    bool IsTarget(Collider2D other) =>
        currentTarget != null && (other.transform.IsChildOf(currentTarget) || currentTarget.IsChildOf(other.transform));

    Collider2D Solid()
    {
        if (solid != null && solid.enabled) return solid;
        solid = null;
        foreach (Collider2D c in GetComponentsInChildren<Collider2D>())
            if (!c.isTrigger && c.enabled) { solid = c; break; }
        return solid;
    }

    void CheckStuck()
    {
        if (Time.time - lastMoveTime > 0.2f) ResetStuck();
        lastMoveTime = Time.time;
        if (Time.time < checkTime) return;

        bool stuck = ((Vector2)transform.position - checkPoint).sqrMagnitude < stuckDistance * stuckDistance;
        ResetStuck();
        if (!stuck) return;

        if (currentTarget != null)
        {
            ignored = currentTarget;
            ignoreUntil = Time.time + giveUpTime;
            currentTarget = null;
        }
        detourSide = -detourSide;
    }

    void ResetStuck()
    {
        checkPoint = transform.position;
        checkTime = Time.time + stuckTime;
    }

    protected abstract void MoveAction();
    protected abstract void InteractAction();
    protected abstract void IdleAction();
}
