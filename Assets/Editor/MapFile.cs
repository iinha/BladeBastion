using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

public class Lane
{
    public int level;
    public List<Vector2Int> points = new List<Vector2Int>(); // điểm đầu = trại địch, điểm cuối = sân nhà chính
}

public class Hill
{
    public RectInt area;
    public bool grassTop; // true = cao nguyên cỏ (cliff), false = đồi đá (rock)
}

// Đọc Assets/Map/map.txt. Chỉ đọc và kiểm tra dữ liệu, không đụng tới scene.
public class MapFile
{
    public const string FilePath = "Assets/Map/map.txt";
    public const int MinX = -37, MinY = -22, Width = 88, Height = 42;

    // Sân đất trước nhà chính, nơi mọi đường gặp nhau: hình chữ nhật, rộng hơn đường từng này ô ở mỗi bên.
    const int YardMarginX = 3, YardMarginY = 1;

    public Vector2 basePosition;
    public readonly List<Lane> lanes = new List<Lane>();
    public readonly Dictionary<Vector2Int, int> grass = new Dictionary<Vector2Int, int>(); // ô cỏ -> vùng
    public readonly HashSet<Vector2Int> road = new HashSet<Vector2Int>();
    public readonly List<Hill> hills = new List<Hill>();
    public readonly HashSet<Vector2Int> hillCells = new HashSet<Vector2Int>(); // mọi ô bị đồi chiếm

    readonly int roadWidth;
    bool hasBase;

    MapFile(int roadWidth)
    {
        this.roadWidth = roadWidth;
    }

    public bool IsZone(Vector2Int cell, int zone) { return grass.TryGetValue(cell, out int z) && z == zone; }

    // Đường đi qua chỗ không có cỏ thì là lối thủy triều: ngày là nước, đêm là bãi cát.
    public bool IsCrossing(Vector2Int cell) { return road.Contains(cell) && !grass.ContainsKey(cell); }

    // Nước cả ngày lẫn đêm.
    public bool IsWater(Vector2Int cell) { return !grass.ContainsKey(cell) && !road.Contains(cell); }

    // Đường rộng chẵn thì tim đường nằm trên cạnh giữa hai ô, rộng lẻ thì nằm giữa ô.
    public Vector2 RoadCenter(Vector2Int point)
    {
        float shift = BrushStart + roadWidth / 2f;
        return new Vector2(point.x + shift, point.y + shift);
    }

    int BrushStart { get { return -((roadWidth - 1) / 2); } }

    // ---------------------------------------------------------------- Đọc file

    // Có lỗi thì báo đúng dòng và trả về null.
    public static MapFile Read(int roadWidth)
    {
        if (!File.Exists(FilePath))
        {
            Debug.LogError("[MapBuilder] Không thấy " + FilePath);
            return null;
        }

        var map = new MapFile(roadWidth);
        int row = 0;
        string[] lines = File.ReadAllLines(FilePath);
        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i].TrimEnd();
            if (line.Length == 0 || line[0] == '#') continue;

            string error;
            if (line.StartsWith("base:")) error = map.ReadBase(line.Substring(5));
            else if (line.StartsWith("lane ")) error = map.ReadLane(line.Substring(5));
            else if (line.StartsWith("rock:")) error = map.ReadHill(line.Substring(5), false);
            else if (line.StartsWith("cliff:")) error = map.ReadHill(line.Substring(6), true);
            else
            {
                error = map.ReadRow(line, MinY + Height - 1 - row); // dòng đầu của file là hàng trên cùng của map
                row++;
            }

            if (error == null) continue;
            Debug.LogError("[MapBuilder] map.txt dòng " + (i + 1) + ": " + error);
            return null;
        }

        string problem = null;
        if (row != Height) problem = "có " + row + " hàng map, cần " + Height;
        else if (!map.hasBase) problem = "thiếu dòng base:";
        else if (map.lanes.Count == 0) problem = "thiếu dòng lane";
        else problem = map.PaintRoads() ?? map.CheckHills();

        if (problem == null) return map;
        Debug.LogError("[MapBuilder] map.txt " + problem);
        return null;
    }

    string ReadRow(string line, int y)
    {
        if (line.Length != Width) return "có " + line.Length + " ký tự, cần " + Width;
        for (int col = 0; col < Width; col++)
        {
            char symbol = line[col];
            if (symbol == '~') continue;
            if (symbol < '1' || symbol > '3') return "cột " + (col + 1) + " có ký tự lạ '" + symbol + "'";
            grass[new Vector2Int(MinX + col, y)] = symbol - '0';
        }
        return null;
    }

    string ReadBase(string text)
    {
        string[] xy = text.Split(',');
        // InvariantCulture: luôn hiểu "7.2" là bảy phẩy hai, kể cả khi Windows dùng dấu phẩy thập phân.
        if (xy.Length == 2
            && float.TryParse(xy[0], NumberStyles.Float, CultureInfo.InvariantCulture, out float x)
            && float.TryParse(xy[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float y))
        {
            basePosition = new Vector2(x, y);
            hasBase = true;
            return null;
        }
        return "base phải có dạng  base: 7.2,5.3";
    }

    string ReadLane(string text)
    {
        const string format = "lane phải có dạng  lane 1: 22,-10 > 7,-10 > 7,-2";
        string[] parts = text.Split(':');
        var lane = new Lane();
        if (parts.Length != 2 || !int.TryParse(parts[0], out lane.level) || lane.level < 1 || lane.level > 3) return format;

        foreach (string point in parts[1].Split('>'))
        {
            string[] xy = point.Split(',');
            if (xy.Length != 2 || !int.TryParse(xy[0], out int x) || !int.TryParse(xy[1], out int y)) return format;

            var next = new Vector2Int(x, y);
            if (lane.points.Count > 0)
            {
                Vector2Int last = lane.points[lane.points.Count - 1];
                if (last.x != next.x && last.y != next.y) return "đoạn " + last + " tới " + next + " bị chéo, chỉ được rẽ vuông góc";
            }
            lane.points.Add(next);
        }
        if (lane.points.Count < 2) return format;
        lanes.Add(lane);
        return null;
    }

    string ReadHill(string text, bool grassTop)
    {
        const string format = "đồi phải có dạng  rock: x,y,rộng,cao  hoặc  cliff: x,y,rộng,cao  (rộng từ 1, cao từ 3)";
        string[] parts = text.Split(',');
        if (parts.Length != 4
            || !int.TryParse(parts[0], out int x) || !int.TryParse(parts[1], out int y)
            || !int.TryParse(parts[2], out int width) || !int.TryParse(parts[3], out int height)
            || width < 1 || height < 3) return format;
        hills.Add(new Hill { area = new RectInt(x, y, width, height), grassTop = grassTop });
        return null;
    }

    // Chạy sau khi đã có cỏ và đường, nên thứ tự các dòng trong file không quan trọng.
    string CheckHills()
    {
        foreach (Hill hill in hills)
            foreach (Vector2Int cell in hill.area.allPositionsWithin)
            {
                if (!grass.ContainsKey(cell)) return "đồi " + hill.area + " nằm ngoài cỏ tại ô " + cell;
                if (road.Contains(cell)) return "đồi " + hill.area + " đè lên đường tại ô " + cell;
                if (!hillCells.Add(cell)) return "đồi " + hill.area + " đè lên đồi khác tại ô " + cell;
            }
        return null;
    }

    // ---------------------------------------------------------------- Vẽ đường

    // Đường được vẽ từ chính các điểm rẽ của lane, nên không thể bị đứt.
    string PaintRoads()
    {
        Vector2Int yard = End(lanes[0]);
        foreach (Lane lane in lanes)
        {
            if (End(lane) != yard) return "các lane phải kết thúc ở cùng một điểm (sân nhà chính)";
            foreach (Vector2Int cell in CellsAlong(lane)) PaintSquare(cell);
        }

        // Nới đều hai bên mặt đường nên sân luôn cân với tim đường.
        for (int x = -YardMarginX; x <= YardMarginX; x++)
            for (int y = -YardMarginY; y <= YardMarginY; y++)
                PaintSquare(new Vector2Int(yard.x + x, yard.y + y));

        foreach (Vector2Int cell in road)
            if (cell.x <= MinX || cell.x >= MinX + Width - 1 || cell.y <= MinY || cell.y >= MinY + Height - 1)
                return "có đường chạm rìa map tại ô " + cell;
        return null;
    }

    static Vector2Int End(Lane lane)
    {
        return lane.points[lane.points.Count - 1];
    }

    // Từng ô theo thứ tự hành quân, từ trại địch tới sân nhà chính.
    public static List<Vector2Int> CellsAlong(Lane lane)
    {
        var cells = new List<Vector2Int> { lane.points[0] };
        for (int i = 1; i < lane.points.Count; i++)
        {
            Vector2Int a = lane.points[i - 1], b = lane.points[i];
            var step = new Vector2Int(Math.Sign(b.x - a.x), Math.Sign(b.y - a.y));
            for (Vector2Int cell = a; cell != b;)
            {
                cell += step;
                cells.Add(cell);
            }
        }
        return cells;
    }

    // Tô một hình vuông roadWidth x roadWidth.
    void PaintSquare(Vector2Int cell)
    {
        for (int dx = 0; dx < roadWidth; dx++)
            for (int dy = 0; dy < roadWidth; dy++)
                road.Add(new Vector2Int(cell.x + BrushStart + dx, cell.y + BrushStart + dy));
    }
}
