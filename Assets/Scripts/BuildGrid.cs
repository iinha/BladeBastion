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

    Tilemap[] lands;
    Tilemap[] decor;
    SpriteRenderer[] rocks = new SpriteRenderer[0];

    void Awake()
    {
        Instance = this;
        lands = new[] { FindTilemap("Grass_L1"), FindTilemap("Grass_L2"), FindTilemap("Grass_L3") };
        decor = new[] { FindTilemap("AutoDecor"), FindTilemap("Decor") };
        Transform rockParent = transform.Find("Rocks"); // đá cạn là sprite, không phải tile
        if (rockParent != null) rocks = rockParent.GetComponentsInChildren<SpriteRenderer>(true);
    }

    Tilemap FindTilemap(string name)
    {
        Transform child = transform.Find(name);
        return child != null ? child.GetComponent<Tilemap>() : null;
    }

    public void ClearDecor(Vector2Int corner, Vector2Int size)
    {
        foreach (Tilemap layer in decor)
        {
            if (layer == null) continue;
            for (int x = 0; x < size.x; x++)
                for (int y = 0; y < size.y; y++)
                    layer.SetTile(new Vector3Int(corner.x + x, corner.y + y, 0), null);
        }
        var area = new Rect(corner, size);
        foreach (SpriteRenderer rock in rocks)
        {
            if (rock == null || !rock.gameObject.activeSelf) continue;
            Bounds b = rock.bounds;
            if (area.Overlaps(new Rect(b.min, b.size))) rock.gameObject.SetActive(false);
        }
    }

    // corner: ô góc dưới-trái của building. size: building chiếm mấy ô ngang, mấy ô dọc.
    public bool CanBuild(Vector2Int corner, Vector2Int size)
    {
        for (int x = 0; x < size.x; x++)
            for (int y = 0; y < size.y; y++)
                if (!IsGrass(new Vector2Int(corner.x + x, corner.y + y))) return false;
        return !HitsObstacle(new Rect(corner, size));
    }

    public bool IsFree(int zone, Vector2Int corner, Vector2Int size)
    {
        if (zone < 1 || zone > zones.Length || zones[zone - 1] == null) return false;
        for (int x = 0; x < size.x; x++)
            for (int y = 0; y < size.y; y++)
                if (!zones[zone - 1].HasTile(new Vector3Int(corner.x + x, corner.y + y, 0))) return false;
        return !HitsObstacle(new Rect(corner, size));
    }

    public int ZoneOf(Vector2 position)
    {
        var cell = (Vector3Int)Vector2Int.FloorToInt(position);
        for (int i = 0; i < zones.Length; i++)
            if (zones[i] != null && zones[i].HasTile(cell)) return i + 1;
        return 0;
    }

    public int LandOf(Vector2 position)
    {
        var cell = (Vector3Int)Vector2Int.FloorToInt(position);
        for (int i = 0; i < lands.Length; i++)
            if (lands[i] != null && lands[i].HasTile(cell)) return i + 1;
        return 0;
    }

    bool HitsObstacle(Rect area)
    {
        foreach (SpriteRenderer obstacle in obstacles)
        {
            if (obstacle == null || !obstacle.gameObject.activeInHierarchy) continue;
            if (Footprint(obstacle).Overlaps(area)) return true;
        }
        return false;
    }

    // Gọi khi xây xong một building, để building sau không đè lên.
    public void AddObstacle(SpriteRenderer building)
    {
        obstacles.RemoveAll(o => o == null);
        obstacles.Add(building);
    }

    public void RemoveObstacle(SpriteRenderer sprite) => obstacles.Remove(sprite);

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
