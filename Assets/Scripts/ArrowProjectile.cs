using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
public class ArrowProjectile : MonoBehaviour
{
    public int damage = 20;
    public float speed = 10f;
    public float arcRatio = 0.2f; 
    private Rigidbody2D rb;
    private Vector2 startPoint;
    private Vector2 endPoint;
    private float arcHeight;
    private float flightTime;
    private float timer = 0f;
    private bool launched = false;
    private bool hasHit = false;
    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }
    public void Launch(Vector2 targetPoint)
    {
        startPoint = transform.position;
        endPoint = targetPoint;

        Vector2 path = endPoint - startPoint;
        float distance = path.magnitude;
        flightTime = Mathf.Max(distance / speed, 0.05f);
        arcHeight = Mathf.Abs(path.x) * arcRatio;
        Rotate(GetPosition(0.05f) - startPoint);
        launched = true;
    }

    void FixedUpdate()
    {
        if (!launched || hasHit) return;

        if (timer >= flightTime) 
        {
            Destroy(gameObject);
            return;
        }

        timer += Time.fixedDeltaTime;
        Vector2 next = GetPosition(Mathf.Clamp01(timer / flightTime));

        Rotate(next - rb.position);
        rb.MovePosition(next);
    }

    private Vector2 GetPosition(float t)
    {
        Vector2 position = Vector2.Lerp(startPoint, endPoint, t);
        position.y += 4f * arcHeight * t * (1f - t);
        return position;
    }

    private void Rotate(Vector2 direction)
    {
        if (direction.sqrMagnitude < 0.000001f) return;

        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0, 0, angle);
    }

    void OnTriggerEnter2D(Collider2D collision)
    {
        if (hasHit) return;

        HealthSystem health = collision.GetComponentInParent<HealthSystem>();
        if (health == null) return;

        hasHit = true;
        health.TakeDamage(damage);
        Destroy(gameObject);
    }
}