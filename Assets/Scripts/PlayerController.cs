using System.Collections;
using UnityEngine;
using UnityEngine.TextCore;
using UnityEngine.UIElements;

[RequireComponent(typeof(HealthSystem))]
public class PlayerController : MonoBehaviour
{
    [Header("Di chuyển")]
    public float moveSpeed = 5f;
    [SerializeField] Joystick joystick;

    [Header("Tấn công")]
    public Collider2D attackCollider;
    public float attackCooldown = 0.4f;
    public float hitStart = 0.2f;
    public float hitEnd = 0.35f;

    [Header("Hồi sinh")]
    public float respawnDelay = 5f;

    private Animator animator;
    private SpriteRenderer spriteRenderer;
    private Rigidbody2D rb;
    private Collider2D bodyCollider;
    private HealthSystem health;
    private Vector2 direction;
    private float nextAttackTime = 0f;
    private float respawnTime = 0f;
    void Awake()
    {
        animator=GetComponent<Animator>();
        spriteRenderer=GetComponent<SpriteRenderer>();
        rb=GetComponent<Rigidbody2D>();
        bodyCollider = GetComponent<Collider2D>();
        health = GetComponent<HealthSystem>();
        attackCollider.enabled=false;
    }
    void OnEnable() => health.OnDied += HandleDeath;
    void OnDisable() => health.OnDied -= HandleDeath;
    void Update()
    {
        if (health.IsDead) return;
        Move();
        Attack();
    }
    void FixedUpdate()
    {
        rb.linearVelocity = direction * moveSpeed;
    }
    void Move()
    {
        Vector2 input = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
        if (input == Vector2.zero && joystick != null) input = joystick.Value;

        direction = input.normalized;
        if (direction.x != 0) Face(direction.x);
        animator.SetFloat("Speed", direction.magnitude);

    }
    void Face (float dx)
    {
        Vector3 scale = transform.localScale;
        scale.x = Mathf.Abs(scale.x)*Mathf.Sign(dx);
        transform.localScale = scale;
    }
    public float CooldownLeft => Mathf.Clamp01((nextAttackTime-Time.time)/attackCooldown);
    void Attack()
    {
        if (Input.GetKeyDown(KeyCode.E)) TryAttack();
    }
    public void TryAttack()
    {
        if (health.IsDead||Time.time <nextAttackTime) return;
        nextAttackTime = Time.time + attackCooldown;
        animator.SetTrigger("Attack");
        AudioManager.Instance.PlaySound("slash");
        StartCoroutine(SwingRoutine());
    }
    IEnumerator SwingRoutine()
    {
        yield return new WaitForSeconds(hitStart);
        attackCollider.enabled=true;
        yield return new WaitForSeconds (hitEnd - hitStart);
        attackCollider.enabled = false;
    }
    void HandleDeath()
    {
        StopAllCoroutines();
        Color color = spriteRenderer.color;
        color.a = 1f;
        spriteRenderer.color = color;
        attackCollider.enabled = false;
        direction = Vector2.zero;
        animator.ResetTrigger("Attack");
        animator.SetFloat("Speed", 0);
        SetVisible(false);
        respawnTime = Time.time + respawnDelay;
        StartCoroutine(RespawnRoutine());
    }
    // Cho UI đọc, giống CooldownLeft: 1 lúc vừa chết, về 0 lúc hồi sinh. Còn sống thì 0.
    public float RespawnLeft => health.IsDead
        ? Mathf.Clamp01((respawnTime - Time.time) / Mathf.Max(respawnDelay, 0.01f))
        : 0f;
    public int RespawnSeconds => health.IsDead
        ? Mathf.CeilToInt(Mathf.Max(0f, respawnTime - Time.time))
        : 0;
    IEnumerator RespawnRoutine()
    {
        yield return new WaitForSeconds(respawnDelay);

        TownHall home = FindNearestTownHall();
        if (home==null) yield break;
        transform.position = home.spawnPoint.position;
        SetVisible(true);
        health.ResetHealth();
        StartCoroutine(BlinkRoutine());
    }
    IEnumerator BlinkRoutine()
    {
        const float length = 1.5f, step = 0.1f;
        Color color = spriteRenderer.color;
        for (float time = 0f; time < length && !health.IsDead; time += step)
        {
            color.a = color.a < 1f ? 1f : 0.35f;
            spriteRenderer.color = color;
            yield return new WaitForSeconds(step);
        }
        color.a = 1f;
        spriteRenderer.color = color;
    }
    void SetVisible(bool visible)
    {
        spriteRenderer.enabled = visible;
        bodyCollider.enabled = visible;
    }
    TownHall FindNearestTownHall()
    {
        TownHall nearest = null;
        float minSqrDist = Mathf.Infinity;
        foreach (TownHall hall in TownHall.ActiveTownHalls)
        {
            float sqrDist = (hall.transform.position - transform.position).sqrMagnitude;
            if (sqrDist < minSqrDist)
            {
                minSqrDist = sqrDist;
                nearest = hall;
            }
        }
        return nearest;
    }
}
