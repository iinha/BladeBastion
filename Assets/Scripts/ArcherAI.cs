using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
public class ArcherAI : CharacterBase
{
    public ArrowProjectile arrowPrefab;
    public Transform firePoint;
    public float attackCooldown = 1f;
    public float attackDuration = 0.8f;
    public float damageScale = 1f;
    private float nextAttackTime = 0f;
    private float attackEndTime = 0f;
    private Transform shotTarget;
    private bool isAttacking => Time.time <attackEndTime;
    protected override void FindClosestTarget()
    {
        if (isAttacking && currentTarget!=null) return;
        base.FindClosestTarget();
    }
    public void OnShoot()
    {
        if (shotTarget == null) return;
        if (arrowPrefab == null || firePoint == null)
        {
            return;
        }
        Collider2D targetCollider = shotTarget.GetComponent<Collider2D>();
        if (targetCollider == null || !targetCollider.enabled) return;
        Vector2 aimPoint = targetCollider.bounds.center;
        ArrowProjectile arrow = Instantiate (arrowPrefab, firePoint.position, Quaternion.identity);
        arrow.damage = Mathf.RoundToInt(arrow.damage * damageScale);
        arrow.Launch(aimPoint);
        AudioManager.Instance.PlaySound("archer_shoot");
    }
    protected override void IdleAction()
    {
        animator.ResetTrigger("Attack");
        rb.linearVelocity = Vector2.zero;
        animator.SetFloat("Speed",0);
    }

    protected override void InteractAction()
    {
        animator.SetFloat("Speed", 0);
        if(Time.time<nextAttackTime) return;
        nextAttackTime = Time.time + attackCooldown;
        attackEndTime = Time.time + attackDuration;

        shotTarget = currentTarget;
        FaceTarget(shotTarget);
        animator.SetTrigger("Attack");
    }
    protected override void MoveAction()
    {
        if (isAttacking)
        {
            rb.linearVelocity = Vector2.zero;
            animator.SetFloat("Speed", 0);
            return;
        }
        animator.ResetTrigger("Attack");
        MoveToward((Vector2)currentTarget.position - (Vector2)transform.position);
        animator.SetFloat("Speed", moveSpeed);
        FaceTarget(currentTarget);
    }
    private void FaceTarget(Transform target)
    {
        float dx = target.position.x - transform.position.x;
        if (Mathf.Abs(dx) < 0.01f) return;

        Vector3 scale = transform.localScale;
        scale.x = Mathf.Abs(scale.x) * Mathf.Sign(dx);
        transform.localScale = scale;
    }
}
