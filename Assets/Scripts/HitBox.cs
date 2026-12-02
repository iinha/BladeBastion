using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class HitBox : MonoBehaviour
{
    [Min(0)] public int damage = 40;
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
        Debug.Log($"[CHẠM] {collision.name}, layer {LayerMask.LayerToName(collision.gameObject.layer)}", this);
        HealthSystem health = collision.GetComponentInParent<HealthSystem>();
        if (health != null && hitTargets.Add(health))
        {
            health.TakeDamage(damage);
        }
    }
}