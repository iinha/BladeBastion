using System.Collections.Generic;
using UnityEngine;

public class ResourceSpawner : MonoBehaviour
{
    [Range(1, 3)] public int zone = 1;
    [SerializeField] GameObject treePrefab;
    [SerializeField] GameObject goldPrefab;
    [SerializeField] Transform home;
    [Min(0)] public int targetTrees = 14;
    [Min(0)] public int targetGold = 10;
    [Min(1f)] public float interval = 30f;

    [Header("Khoảng cách (ô)")]
    public float fromBase = 8f;
    public float fromCamp = 6f;
    public float betweenResources = 2f;
    public float clusterRadius = 4f;
    public float fromUnits = 1.5f;
    [SerializeField] LayerMask unitLayers;

    const int Tries = 40;
    readonly List<Vector2Int> zoneCells = new List<Vector2Int>();
    readonly List<Vector2> camps = new List<Vector2>();
    Transform parent;
    float nextTime;

    void Reset()
    {
        unitLayers = LayerMask.GetMask("AllyHurt", "EnemyHurt");
    }

    void Start()
    {
        BuildGrid grid = BuildGrid.Instance;
        foreach (Vector3Int cell in grid.zones[zone - 1].cellBounds.allPositionsWithin)
            if (grid.zones[zone - 1].HasTile(cell)) zoneCells.Add((Vector2Int)cell);

        parent = transform.Find("Resources_L" + zone);
        Transform lanes = transform.Find("Lanes");
        if (lanes != null)
            foreach (Transform lane in lanes)
                if (lane.childCount > 0) camps.Add(lane.GetChild(0).position);

        nextTime = Time.time + interval;
    }

    void Update()
    {
        if (Time.time < nextTime) return;
        nextTime = Time.time + interval;
        if (parent != null && !parent.gameObject.activeInHierarchy) return;

        Count(out int trees, out int gold);
        float treeNeed = targetTrees > 0 ? (targetTrees - trees) / (float)targetTrees : 0f;
        float goldNeed = targetGold > 0 ? (targetGold - gold) / (float)targetGold : 0f;
        if (treeNeed <= 0f && goldNeed <= 0f) return;

        bool tree = treeNeed >= goldNeed;
        TrySpawn(tree ? treePrefab : goldPrefab, tree ? TaskType.ChopWood : TaskType.MineGold);
    }

    void Count(out int trees, out int gold)
    {
        trees = gold = 0;
        foreach (WorkPoint point in WorkPoint.AllWorkPoints)
        {
            if (BuildGrid.Instance.LandOf(point.transform.position) != zone) continue;
            if (point.taskType == TaskType.ChopWood) trees++;
            else if (point.taskType == TaskType.MineGold) gold++;
        }
    }

    void TrySpawn(GameObject prefab, TaskType type)
    {
        if (prefab == null || zoneCells.Count == 0) return;
        List<Vector2Int> anchors = Anchors(type);

        for (int i = 0; i < Tries; i++)
        {
            Vector2Int cell;
            if (anchors.Count > 0)
            {
                Vector2Int anchor = anchors[Random.Range(0, anchors.Count)];
                int r = Mathf.CeilToInt(clusterRadius);
                cell = anchor + new Vector2Int(Random.Range(-r, r + 1), Random.Range(-r, r + 1));
            }
            else cell = zoneCells[Random.Range(0, zoneCells.Count)];

            if (!IsGoodCell(cell)) continue;

            GameObject instance = Instantiate(prefab, Center(cell), Quaternion.identity, parent);
            SpriteRenderer look = instance.GetComponentInChildren<SpriteRenderer>();
            if (look != null) BuildGrid.Instance.AddObstacle(look);
            BuildGrid.Instance.ClearDecor(cell, Vector2Int.one);
            return;
        }
    }

    List<Vector2Int> Anchors(TaskType type)
    {
        var anchors = new List<Vector2Int>();
        foreach (WorkPoint point in WorkPoint.AllWorkPoints)
            if (point.taskType == type && BuildGrid.Instance.LandOf(point.transform.position) == zone)
                anchors.Add(Vector2Int.FloorToInt(point.transform.position));
        return anchors;
    }

    bool IsGoodCell(Vector2Int cell)
    {
        BuildGrid grid = BuildGrid.Instance;
        Vector2 center = Center(cell);
        if (!grid.IsFree(zone, cell, Vector2Int.one)) return false;

        for (int x = -1; x <= 1; x++)
            for (int y = -1; y <= 1; y++)
                if (grid.ZoneOf(center + new Vector2(x, y)) != zone) return false;

        if (home != null && Vector2.Distance(center, home.position) < fromBase) return false;
        foreach (Vector2 camp in camps)
            if (Vector2.Distance(center, camp) < fromCamp) return false;
        foreach (WorkPoint point in WorkPoint.AllWorkPoints)
            if (Vector2.Distance(center, point.transform.position) < betweenResources) return false;
        if (Physics2D.OverlapCircle(center, fromUnits, unitLayers) != null) return false;
        return !OnScreen(center);
    }

    static bool OnScreen(Vector2 position)
    {
        Camera cam = Camera.main;
        if (cam == null) return false;
        Vector3 view = cam.WorldToViewportPoint(position);
        return view.x > -0.1f && view.x < 1.1f && view.y > -0.1f && view.y < 1.25f;
    }

    static Vector2 Center(Vector2Int cell) => new Vector2(cell.x + 0.5f, cell.y + 0.5f);
}
