using UnityEngine;

public abstract class CharacterBase : MonoBehaviour
{
    public LayerMask targetLayer;
    public float visionRange=10f;
    public float interactRange=1f;
    public float moveSpeed=2f;
    protected Transform currentTarget;
    public LaneWalker Walker { get; set; }
    protected Rigidbody2D rb;
    protected Animator animator;

    protected virtual void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        animator=GetComponent<Animator>();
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
        Vector2 direction = (point - (Vector2)transform.position).normalized;
        rb.linearVelocity = direction * moveSpeed;
        animator.SetFloat("Speed", moveSpeed);
        if (Mathf.Abs(direction.x) > 0.01f)
        {
            Vector3 scale = transform.localScale;
            scale.x = Mathf.Abs(scale.x) * Mathf.Sign(direction.x);
            transform.localScale = scale;
        }
    }
    protected abstract void MoveAction();
    protected abstract void InteractAction();
    protected abstract void IdleAction();
}
