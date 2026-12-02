using UnityEngine;

public abstract class CharacterBase : MonoBehaviour
{
    public LayerMask targetLayer;
    public float visionRange=10f;
    public float interactRange=1f;
    public float moveSpeed=2f;
    protected Transform currentTarget;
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
            float sqrDist = ((Vector2)target.transform.position - (Vector2)transform.position).sqrMagnitude;
            if (sqrDist < minSqrDist)
            {
                minSqrDist = sqrDist;
                closestTarget = target.transform;
            }
        }

        currentTarget = closestTarget;
    }
    protected abstract void MoveAction();
    protected abstract void InteractAction();
    protected abstract void IdleAction();
}
