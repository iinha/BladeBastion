using System.Collections;
using UnityEngine;

[RequireComponent(typeof(HealthSystem))]
public class CampBuilding : MonoBehaviour
{
    [Min(0)] public int woodLoot = 30;
    [Min(0)] public int goldLoot = 20;
    [Min(1f)] public float rebuildTime = 90f;
    public bool rebuild = true;
    [SerializeField] GameObject dustPrefab;
    [SerializeField] LayerMask unitLayers;

    HealthSystem health;
    SpriteRenderer look;
    Collider2D body;
    Bounds footprint;

    public bool IsStanding => health != null && !health.IsDead;

    void Reset()
    {
        unitLayers = LayerMask.GetMask("AllyHurt", "EnemyHurt");
    }

    void Awake()
    {
        health = GetComponent<HealthSystem>();
        look = GetComponent<SpriteRenderer>();
        body = GetComponent<Collider2D>();
        // Nhà trại nằm ở layer EnemyHurt, vốn không va với thân lính. Thêm vào để lính hai phe không đi xuyên nhà.
        if (body != null) body.includeLayers |= LayerMask.GetMask("AllyBody", "EnemyBody");
        health.destroyOnDeath = false;
        health.OnDied += HandleDied;
    }

    void OnDestroy()
    {
        if (health != null) health.OnDied -= HandleDied;
    }

    void HandleDied()
    {
        if (body != null) footprint = body.bounds;
        ResourceManager.Instance.AddWood(woodLoot);
        ResourceManager.Instance.AddGold(goldLoot);
        Dust();
        if (!rebuild)
        {
            Destroy(gameObject);
            return;
        }
        SetStanding(false);
        StartCoroutine(Rebuild());
    }

    IEnumerator Rebuild()
    {
        yield return new WaitForSeconds(rebuildTime);
        while (SomeoneInside()) yield return new WaitForSeconds(1f);
        health.ResetHealth();
        SetStanding(true);
        Dust();
    }

    bool SomeoneInside()
    {
        if (body == null) return false;
        return Physics2D.OverlapBox(footprint.center, footprint.size, 0f, unitLayers) != null;
    }

    void SetStanding(bool standing)
    {
        if (look != null) look.enabled = standing;
        if (body != null) body.enabled = standing;
    }

    void Dust()
    {
        if (dustPrefab == null) return;
        Bounds b = body != null ? body.bounds : look.bounds;
        Destroy(Instantiate(dustPrefab, b.center, Quaternion.identity), 0.8f);
    }
}
