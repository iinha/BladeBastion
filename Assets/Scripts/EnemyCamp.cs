using System.Collections.Generic;
using UnityEngine;

public class EnemyCamp : MonoBehaviour
{
    public static readonly List<EnemyCamp> All = new List<EnemyCamp>();

    [Range(1, 3)] public int zone = 2;
    [SerializeField] Transform lane;
    [SerializeField] CampBuilding[] growTemplates;
    [Min(0)] public int maxBuildings = 6;
    public bool rebuilds = true;
    [Min(1f)] public float growInterval = 180f;
    public float growRadius = 5f;
    // Lính gác chỉ đánh mục tiêu trong vòng này quanh tâm trại; cây/vàng mọc cách tâm >= fromCamp (9).
    public float territory = 6.5f;
    [SerializeField] LayerMask unitLayers;

    const int Tries = 30;
    readonly List<Vector2> route = new List<Vector2>();
    readonly List<CampBuilding> buildings = new List<CampBuilding>();
    float nextGrow;

    public IReadOnlyList<Vector2> Route => route;
    public Vector2 GuardPost => route.Count > 0 ? route[0] : (Vector2)transform.position;

    public bool HasStanding
    {
        get
        {
            foreach (CampBuilding b in buildings)
                if (b != null && b.IsStanding) return true;
            return false;
        }
    }

    void Reset()
    {
        unitLayers = LayerMask.GetMask("AllyHurt", "EnemyHurt");
    }

    void Awake()
    {
        if (lane != null)
            foreach (Transform point in lane) route.Add(point.position);
        buildings.AddRange(GetComponentsInChildren<CampBuilding>(true));
        foreach (CampBuilding b in buildings) b.rebuild = rebuilds;
    }

    void OnEnable() => All.Add(this);
    void OnDisable() => All.Remove(this);

    void Start()
    {
        nextGrow = Time.time + growInterval;
    }

    void Update()
    {
        if (Time.time < nextGrow) return;
        nextGrow = Time.time + growInterval;
        buildings.RemoveAll(b => b == null);
        if (buildings.Count < maxBuildings) TryGrow();
    }

    void TryGrow()
    {
        if (!rebuilds) return;
        if (growTemplates == null || growTemplates.Length == 0) return;
        CampBuilding template = growTemplates[Random.Range(0, growTemplates.Length)];
        if (template == null || !template.TryGetComponent(out BoxCollider2D box)) return;

        Vector2 scale = template.transform.lossyScale;
        Vector2 offset = Vector2.Scale(box.offset, scale);
        Vector2 size = Vector2.Scale(box.size, scale);
        var cells = new Vector2Int(Mathf.CeilToInt(size.x), Mathf.CeilToInt(size.y));

        for (int i = 0; i < Tries; i++)
        {
            Vector2Int corner = Vector2Int.FloorToInt(GuardPost + Random.insideUnitCircle * growRadius);
            if (!BuildGrid.Instance.IsFree(zone, corner, cells)) continue;

            Vector2 middle = corner + (Vector2)cells * 0.5f;
            if (Physics2D.OverlapBox(middle, cells, 0f, unitLayers) != null) continue;
            if (OnScreen(middle)) continue;

            CampBuilding clone = Instantiate(template, middle - offset, Quaternion.identity, transform);
            clone.name = template.name;
            clone.GetComponent<BoxCollider2D>().enabled = true;
            if (clone.TryGetComponent(out SpriteRenderer look))
            {
                look.enabled = true;
                BuildGrid.Instance.AddObstacle(look);
            }
            BuildGrid.Instance.ClearDecor(corner, cells);
            buildings.Add(clone);
            return;
        }
    }

    public Vector2 RandomPost()
    {
        Vector2 origin = GuardPost;
        float forward = route.Count > 1 ? Mathf.Sign(route[1].x - route[0].x) : 1f;
        BuildGrid grid = BuildGrid.Instance;
        int land = grid != null ? grid.LandOf(origin) : 0;
        for (int i = 0; i < Tries; i++)
        {
            Vector2 point = origin + new Vector2(Random.Range(-5f, 5f) * forward, Random.Range(-4.5f, 4.5f));
            if (grid != null && grid.LandOf(point) != land) continue;
            if (!InsideBuilding(point)) return point;
        }
        return origin + Random.insideUnitCircle * 1.5f;
    }

    public bool InTerritory(Vector2 point) => (point - GuardPost).sqrMagnitude <= territory * territory;

    bool InsideBuilding(Vector2 point)
    {
        foreach (CampBuilding b in buildings)
        {
            if (b == null || !b.TryGetComponent(out SpriteRenderer look)) continue;
            Bounds area = look.bounds;
            area.Expand(0.6f);
            if (area.Contains(new Vector3(point.x, point.y, area.center.z))) return true;
        }
        return false;
    }

    static bool OnScreen(Vector2 position)
    {
        Camera cam = Camera.main;
        if (cam == null) return false;
        Vector3 view = cam.WorldToViewportPoint(position);
        return view.x > -0.1f && view.x < 1.1f && view.y > -0.1f && view.y < 1.25f;
    }
}
