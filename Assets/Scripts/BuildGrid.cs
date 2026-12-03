using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

// Trả lời câu hỏi: "Building này đặt ở đây được không?"
// Menu "Tools/Dựng Map_Main" tự gắn script này vào MapGrid và điền dữ liệu.
public class BuildGrid : MonoBehaviour
{
    public static BuildGrid Instance { get; private set; }

    [Tooltip("BuildZone của vùng 1, 2, 3. Có tile = ô cỏ. Đường đất, nước và đồi đá không có tile.")]
    public Tilemap[] zones;

    [Tooltip("Số vùng đã mở. 1 = chỉ xây được ở vùng 1.")]
    [Range(1, 3)] public int unlockedZones = 1;

    [Tooltip("Cây, vàng, nhà. Vật đã bị phá hoặc đang tắt thì tự được bỏ qua.")]
    public List<SpriteRenderer> obstacles = new List<SpriteRenderer>();

    void Awake()
    {
        Instance = this;
    }

    // corner: ô góc dưới-trái của building. size: building chiếm mấy ô ngang, mấy ô dọc.
    public bool CanBuild(Vector2Int corner, Vector2Int size)
    {
        for (int x = 0; x < size.x; x++)
            for (int y = 0; y < size.y; y++)
                if (!IsGrass(new Vector2Int(corner.x + x, corner.y + y))) return false;

        var area = new Rect(corner, size);
        foreach (SpriteRenderer obstacle in obstacles)
        {
            if (obstacle == null || !obstacle.gameObject.activeInHierarchy) continue;
            if (Footprint(obstacle).Overlaps(area)) return false;
        }
        return true;
    }

    // Gọi khi xây xong một building, để building sau không đè lên.
    public void AddObstacle(SpriteRenderer building)
    {
        obstacles.Add(building);
    }

    bool IsGrass(Vector2Int cell)
    {
        for (int i = 0; i < zones.Length && i < unlockedZones; i++)
            if (zones[i] != null && zones[i].HasTile((Vector3Int)cell)) return true;
        return false;
    }

    // Phần chạm đất của vật: có collider thì lấy collider, không có thì lấy nửa dưới của hình.
    static Rect Footprint(SpriteRenderer obstacle)
    {
        Collider2D body = obstacle.GetComponent<Collider2D>();
        if (body != null && body.enabled) return ToRect(body.bounds, 1f);
        return ToRect(obstacle.bounds, 0.5f);
    }

    static Rect ToRect(Bounds bounds, float heightRatio)
    {
        return new Rect(bounds.min.x, bounds.min.y, bounds.size.x, bounds.size.y * heightRatio);
    }

    // Chọn MapGrid trong Hierarchy và bật Gizmos: xanh = xây được (building 1x1), đỏ = cỏ nhưng đang vướng vật.
    void OnDrawGizmosSelected()
    {
        if (zones == null) return;
        for (int i = 0; i < zones.Length && i < unlockedZones; i++)
        {
            if (zones[i] == null) continue;
            foreach (Vector3Int cell in zones[i].cellBounds.allPositionsWithin)
            {
                if (!zones[i].HasTile(cell)) continue;
                bool free = CanBuild((Vector2Int)cell, Vector2Int.one);
                Gizmos.color = free ? new Color(0f, 1f, 0f, 0.3f) : new Color(1f, 0f, 0f, 0.5f);
                Gizmos.DrawCube(cell + new Vector3(0.5f, 0.5f, 0f), new Vector3(0.9f, 0.9f, 0f));
            }
        }
    }
}
