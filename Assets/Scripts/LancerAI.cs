using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(Animator))]
public class LancerAI : CharacterBase
{
    public float attackCooldown = 1.2f;
    public float attackDuration = 0.4f;      
    public float minAttackDistance = 0.8f;   
    public float aimTolerance = 0.15f;
    public float holdTolerance = 0.35f;
    private bool inPosition;
    private Transform aimedTarget;
    private float nextAttackTime = 0f;
    private float attackEndTime = 0f;
    private Collider2D bodyCollider;
    private Vector2 moveDirection;
    private int attackDir = 2;

    protected override void Awake()
    {
        base.Awake();
        bodyCollider = GetComponent<Collider2D>();
    }

    protected override void Update()
    {
        if (Time.time < attackEndTime)
        {
            rb.linearVelocity = Vector2.zero;
            animator.SetFloat("Speed", 0);
            return;
        }

        FindClosestTarget();

        Collider2D targetCollider = currentTarget != null
            ? currentTarget.GetComponent<Collider2D>() : null;

        if (targetCollider == null)
        {
            inPosition = false;
            if (Walker != null && Walker.TryGetDestination(transform.position, out Vector2 point))
            {
                animator.ResetTrigger("Attack");
                WalkTo(point);
            }
            else IdleAction();
            return;
        }

        Vector2 myCenter = bodyCollider.bounds.center;
        // Nhà trại to và chặn thân lính: nhắm vào mép gần nhất thay vì tâm, nếu không sẽ húc mãi không tới chỗ đánh.
        Vector2 targetCenter = currentTarget.TryGetComponent(out CampBuilding _)
            ? targetCollider.ClosestPoint(myCenter)
            : (Vector2)targetCollider.bounds.center;
        Vector2 toTarget = targetCenter - myCenter;

        Face(toTarget.x);
        attackDir = GetAttackDirection(toTarget);

        float angle = (90f - attackDir * 45f) * Mathf.Deg2Rad;
        float side = Mathf.Sign(transform.localScale.x);
        Vector2 aim = new Vector2(Mathf.Cos(angle) * side, Mathf.Sin(angle));
        float distance = Mathf.Clamp(toTarget.magnitude, minAttackDistance, interactRange);
        Vector2 error = (targetCenter - aim * distance) - myCenter;

        if (currentTarget != aimedTarget)
        {
            inPosition = false;
            aimedTarget = currentTarget;
        }
        float tolerance = inPosition ? holdTolerance : aimTolerance;

        if (error.magnitude > tolerance)
        {
            inPosition = false;
            moveDirection = error;
            MoveAction();
        }
        else
        {
            inPosition = true;
            InteractAction();
        }
    }

    protected override void MoveAction()
    {
        animator.ResetTrigger("Attack");
        MoveToward(moveDirection);
        animator.SetFloat("Speed", moveSpeed);
    }

    protected override void InteractAction()
    {
        rb.linearVelocity = Vector2.zero;
        animator.SetFloat("Speed", 0);

        if (Time.time < nextAttackTime) return;
        nextAttackTime = Time.time + attackCooldown;
        attackEndTime = Time.time + attackDuration;

        animator.SetInteger("AttackDir", attackDir);
        animator.SetTrigger("Attack");
        AudioManager.Instance.PlaySound("slash");
    }

    protected override void IdleAction()
    {
        animator.ResetTrigger("Attack");
        rb.linearVelocity = Vector2.zero;
        animator.SetFloat("Speed", 0);
    }

    private void Face(float dx)
    {
        if (Mathf.Abs(dx) < 0.05f) return;

        Vector3 scale = transform.localScale;
        scale.x = Mathf.Abs(scale.x) * Mathf.Sign(dx);
        transform.localScale = scale;
    }

    private int GetAttackDirection(Vector2 dir)
    {
        float angle = Mathf.Atan2(dir.y, Mathf.Abs(dir.x)) * Mathf.Rad2Deg;

        if (angle > 67.5f) return 0;
        if (angle > 22.5f) return 1;
        if (angle > -22.5f) return 2;
        if (angle > -67.5f) return 3;
        return 4;
    }
}