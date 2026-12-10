using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class HitBox : MonoBehaviour
{
    [Min(0)] public int damage = 40;

    [Header("Lóe đỏ khi trúng (chỉ bật cho đòn của Player)")]
    [SerializeField] bool flash;

    private Collider2D hitCollider;
    private readonly HashSet<HealthSystem> hitTargets = new HashSet<HealthSystem>();
    void Awake()
    {
        hitCollider = GetComponent<Collider2D>();
    }
    void FixedUpdate()
    {
        if (!hitCollider.enabled) hitTargets.Clear();
    }
    void OnTriggerEnter2D(Collider2D collision)
    {
        HealthSystem health = collision.GetComponentInParent<HealthSystem>();
        if (health != null && !health.IsDead && hitTargets.Add(health))
        {
            health.TakeDamage(damage);
            if (flash) HitFlash.Play(health.gameObject);
        }
    }
}
