using System;
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;
using Random = System.Random;

// Tools > Dựng Map_Main: dựng map 3 vùng từ Assets/Map/map.txt và Assets/Map/MapSettings.asset.
// Mọi thứ nằm trong object "MapGrid". Ngoài ra chỉ dời cụm căn cứ khi dòng base trong map.txt đổi,
// và chỉnh đường biên MapBounds cho khớp khung map.
public static class MapBuilder
{
    const string SceneName = "Map_Main";
    const string RootName = "MapGrid";
    const string DecorName = "Decor";

    const string MapFolder = "Assets/Map/";
    const string RuleTiles = MapFolder + "RuleTiles/";
    const string TileSettings = "Assets/Tiny Swords/Terrain/Tileset/Tilemap Settings/";
    const string Decorations = "Assets/Tiny Swords/Terrain/Decorations/";
    const string DecorTiles = MapFolder + "Decor/";
    const string EnemyBuildings = "Assets/Tiny Swords/Buildings/Yellow Buildings/";

    // Thân mây tính từ tâm ảnh (đơn vị: ô), đã nhân với cỡ phóng to.
    const float CloudSize = 2f, CloudSpacing = 4f;
    const float CloudHalfWidth = 2.9f * CloudSize, CloudBottom = 0.8f * CloudSize, CloudTop = 1.3f * CloudSize;

    // Đồi xếp lớp như Grid cũ: chân đồi nằm dưới Player, thân và đỉnh che Player.
    const int HillLowOrder = -1, HillHighOrder = 10;

    // Đồ vật được phép dời cùng nhà chính.
    static readonly string[] BaseGroup =
    {
        "Monastery", "House1", "Tower", "Barracks", "Player", "Pawn", "Blue_Lancer", "Blue_Archer",
        "Yellow_Lancer", "Yellow_Archer", "Yellow_Warrior", "Tree1", "Gold Stone 3"
    };

    static readonly Vector2Int[] FourSides = { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };

    class Assets
    {
        public MapSettings settings;
        public TileBase water, foam, marker, road, grass1, grass2, grass3;
        public TileBase[] waterRocks, bushes;
        public TileBase[] rockHill;    // 4 hàng (đỉnh, giữa, mép, chân) x 4 cột (trái, giữa, phải, đơn)
        public TileBase[][] grassHill; // [vùng - 1], mỗi vùng một bảng giống rockHill, cùng màu cỏ của vùng
        public TileBase[][] hillDecor; // [vùng - 1]: chủ đề trang trí quanh chân đồi
        public GameObject tree, gold, dust;
        public Sprite[] rocks, clouds;
        public Sprite castle, tower, house, house2, house3, barracks;
    }

    // ---------------------------------------------------------------- Menu

    [MenuItem("Tools/Dựng Map_Main")]
    static void Build()
    {
        // 1) Kiểm tra hết trước, thiếu gì thì dừng khi scene chưa đổi.
        Scene scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlaying)
        {
            Debug.LogError("[MapBuilder] Hãy thoát Play Mode trước.");
            return;
        }
        if (scene.name != SceneName)
        {
            Debug.LogError("[MapBuilder] Chỉ chạy trong scene " + SceneName + ", scene đang mở là " + scene.name);
            return;
        }
        Assets assets = LoadAssets();
        MapFile map = assets != null ? MapFile.Read(assets.settings.roadWidth) : null;
        if (map == null) return;

        GameObject monastery = FindRoot(scene, "Monastery");
        GameObject oldGrid = FindRoot(scene, "Grid");
        Transform oldGround = oldGrid != null ? oldGrid.transform.Find("Ground") : null;
        if (monastery == null || oldGround == null)
        {
            Debug.LogError("[MapBuilder] Cần có Monastery và Grid/Ground trong scene.");
            return;
        }

        // 2) Dựng. Có lỗi giữa chừng thì hoàn tác toàn bộ.
        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Dựng Map_Main");
        try
        {
            string report = MoveBase(scene, monastery, oldGrid, map.basePosition) + FitMapBounds(scene)
                + BuildMap(scene, assets, map, oldGround.GetComponent<TilemapRenderer>(), monastery.GetComponent<SpriteRenderer>());
            Undo.CollapseUndoOperations(undoGroup);
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("[MapBuilder] Đã dựng xong. " + report + "\nScene CHƯA lưu: ưng thì Ctrl+S, không ưng thì Ctrl+Z.");
        }
        catch (Exception e)
        {
            Undo.RevertAllDownToGroup(undoGroup);
            Debug.LogException(e);
            Debug.LogError("[MapBuilder] Có lỗi nên đã hoàn tác, scene như trước khi chạy.");
        }
    }

    // Dời cả cụm cùng một khoảng để giữ bố cục. Nhà chính đã đúng chỗ thì không dời gì.
    static string MoveBase(Scene scene, GameObject monastery, GameObject oldGrid, Vector2 target)
    {
        if (oldGrid.activeSelf)
        {
            Undo.RecordObject(oldGrid, "Tắt Grid cũ");
            oldGrid.SetActive(false);
        }

        Vector3 offset = target - (Vector2)monastery.transform.position;
        if (offset.magnitude < 0.01f) return "Căn cứ giữ nguyên chỗ.";

        int moved = 0;
        foreach (GameObject go in scene.GetRootGameObjects())
        {
            if (Array.IndexOf(BaseGroup, go.name) < 0) continue;
            Undo.RecordObject(go.transform, "Dời cụm căn cứ");
            go.transform.position += offset;
            PrefabUtility.RecordPrefabInstancePropertyModifications(go.transform);
            moved++;
        }
        return "Đã dời " + moved + " vật một khoảng " + (Vector2)offset + ".";
    }

    // MapBounds là đường biên chặn Player ở mép map. Nó phải luôn trùng khung map trong MapFile.
    static string FitMapBounds(Scene scene)
    {
        GameObject bounds = FindRoot(scene, "MapBounds");
        if (bounds == null || !bounds.TryGetComponent(out EdgeCollider2D edge)) return " Không thấy MapBounds nên mép map không chặn Player.";

        float left = MapFile.MinX, bottom = MapFile.MinY, right = left + MapFile.Width, top = bottom + MapFile.Height;
        Undo.RecordObject(edge, "Chỉnh MapBounds");
        edge.points = new[]
        {
            new Vector2(left, bottom), new Vector2(left, top), new Vector2(right, top), new Vector2(right, bottom), new Vector2(left, bottom)
        };
        return "";
    }

    static string BuildMap(Scene scene, Assets assets, MapFile map, TilemapRenderer look, SpriteRenderer spriteLook)
    {
        Transform root = PrepareRoot(scene);
        MapSettings settings = assets.settings;
        List<Vector2Int> allCells = AllCells();
        var grass = new List<Vector2Int>(map.grass.Keys);
        List<Vector2Int> water = allCells.FindAll(map.IsWater);

        // Các lớp này là cảnh ban ngày: lối thủy triều vẫn là nước nên Road chỉ vẽ phần trên cỏ.
        CreateLayer(root, look, "Water", 10, assets.water, allCells);
        CreateLayer(root, look, "Foam", 11, assets.foam,
            grass.FindAll(c => Array.Exists(FourSides, side => !map.grass.ContainsKey(c + side))));
        CreateLayer(root, look, "Grass_L2", 12, assets.grass2, grass.FindAll(c => map.IsZone(c, 2)));
        CreateLayer(root, look, "Grass_L3", 12, assets.grass3, grass.FindAll(c => map.IsZone(c, 3)));
        CreateLayer(root, look, "Grass_L1", 12, assets.grass1, grass.FindAll(c => map.IsZone(c, 1)));
        CreateLayer(root, look, "Road", 13, assets.road, grass.FindAll(map.road.Contains));
        int shores = CreateTide(root, look, assets, map);
        if (root.Find(DecorName) == null)
            CreateLayer(root, look, DecorName, 15, null, new List<Vector2Int>());

        Tilemap waterCollision = CreateLayer(root, look, "Collision", 20, assets.marker, water.FindAll(c => !IsSouthShore(map, c)));
        waterCollision.GetComponent<TilemapRenderer>().enabled = false;
        AddCollider(waterCollision);
        CreateHills(root, spriteLook, assets, map);
        CreateLanes(root, map);

        var report = new StringBuilder();
        List<SpriteRenderer> obstacles = FindObstacles(scene);
        obstacles.AddRange(CreateCamps(root, spriteLook, assets, map, report));
        var blocked = new HashSet<Vector2Int>();
        foreach (SpriteRenderer obstacle in obstacles) AddCells(blocked, obstacle.bounds);
        // Chừa 2 ô quanh đồi, vì cây cao sẽ bị thân đồi che mất ngọn.
        foreach (Hill hill in map.hills) AddCells(blocked, new Bounds(hill.area.center, hill.area.size + new Vector2(4f, 4f)));

        var random = new Random(settings.seed);
        var decorRandom = new Random(settings.seed + 1); // riêng cho đá, mây, để chỉnh chúng không làm xê dịch cây và vàng
        var zones = new Tilemap[3];
        for (int zone = 1; zone <= 3; zone++)
        {
            List<Vector2Int> candidates = grass.FindAll(c => map.IsZone(c, zone)
                && !blocked.Contains(c) && !NearWater(map, c) && !NearRoad(map, c)
                && Vector2.Distance(Center(c), map.basePosition) >= settings.fromBase
                && !NearCamp(map, c, settings.fromCamp));
            GameObject resources = CreateResources(root, assets, zone, candidates, random, report);
            obstacles.AddRange(resources.GetComponentsInChildren<SpriteRenderer>());

            // Build zone = mọi ô cỏ không có đường và đồi. Cây, vàng, nhà do BuildGrid kiểm tra lúc đặt.
            List<Vector2Int> buildable = grass.FindAll(c => map.IsZone(c, zone)
                && !map.road.Contains(c) && !map.hillCells.Contains(c));
            zones[zone - 1] = CreateLayer(root, look, "BuildZone_L" + zone, 20, assets.marker, buildable);
            zones[zone - 1].GetComponent<TilemapRenderer>().enabled = false;
            report.Append(buildable.Count).Append(" ô cỏ trong build zone.");

            // Vùng địch: phủ mây. Tài nguyên vẫn bật, Pawn tự bỏ qua vùng chưa mở.
            if (zone == 1) continue;
            report.Append(" ").Append(CreateClouds(root, spriteLook, assets.clouds, map, zone, settings.cloudsPerZone, decorRandom)).Append(" mây.");
        }

        // Đá nhỏ không nằm trong obstacles nên không chặn xây.
        int landRocks = CreateLandRocks(root, spriteLook, assets.rocks, settings.landRocks, decorRandom,
            grass.FindAll(c => TouchesWater(map, c) && !NearRoad(map, c) && !blocked.Contains(c)));
        int waterRocks = CreateWaterRocks(root, look, assets.waterRocks, settings.waterRocks, decorRandom,
            water.FindAll(c => !NearRoad(map, c)));
        int decor = CreateAutoDecor(root, spriteLook, assets, map, obstacles, grass, decorRandom);
        report.Append("\nLối thủy triều: ").Append(shores).Append(", trang trí: ").Append(decor)
            .Append(", đồi: ").Append(map.hills.Count).Append(", đá cạn: ").Append(landRocks).Append(", đá nước: ").Append(waterRocks).Append(".");

        if (!root.TryGetComponent(out BuildGrid buildGrid)) buildGrid = Undo.AddComponent<BuildGrid>(root.gameObject);
        Undo.RecordObject(buildGrid, "Điền BuildGrid");
        buildGrid.zones = zones;
        buildGrid.obstacles = obstacles;
        EditorUtility.SetDirty(buildGrid);
        return report.ToString();
    }

    // ---------------------------------------------------------------- Đọc dữ liệu

    static Assets LoadAssets()
    {
        bool ok = true;
        T Load<T>(string path) where T : Object
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            Debug.LogError("[MapBuilder] Không thấy " + path + ". Lấy lại file này từ git.");
            ok = false;
            return null;
        }
        T[] LoadMany<T>(string pathFormat, params int[] numbers) where T : Object
        {
            return Array.ConvertAll(numbers, n => Load<T>(string.Format(pathFormat, n)));
        }

        var assets = new Assets
        {
            settings = Load<MapSettings>(MapFolder + "MapSettings.asset"),
            marker = Load<TileBase>(MapFolder + "ZoneMarker.asset"),
            waterRocks = LoadMany<TileBase>(MapFolder + "WaterRock_{0}.asset", 1, 2, 3, 4),
            bushes = LoadMany<TileBase>(DecorTiles + "Bush_{0}.asset", 1, 2, 3, 4),
            rockHill = LoadMany<TileBase>("Assets/Sprites/Grass Tiles/Tilemap_Elevation_{0}.asset",
                0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15),
            castle = Load<Sprite>(EnemyBuildings + "Castle.png"),
            tower = Load<Sprite>(EnemyBuildings + "Tower.png"),
            house = Load<Sprite>(EnemyBuildings + "House1.png"),
            house2 = Load<Sprite>(EnemyBuildings + "House2.png"),
            house3 = Load<Sprite>(EnemyBuildings + "House3.png"),
            barracks = Load<Sprite>(EnemyBuildings + "Barracks.png"),
            road = Load<TileBase>(RuleTiles + "OldSand.asset"),
            grass1 = Load<TileBase>(RuleTiles + "OldGrass.asset"),
            grass2 = Load<TileBase>(RuleTiles + "Grass_L2.asset"),
            grass3 = Load<TileBase>(RuleTiles + "Grass_L3.asset"),
            water = Load<TileBase>(TileSettings + "Water Background color.asset"),
            foam = Load<TileBase>(TileSettings + "Water Tile animated.asset"),
            rocks = LoadMany<Sprite>(Decorations + "Rocks/Rock{0}.png", 1, 2, 3, 4),
            clouds = LoadMany<Sprite>(Decorations + "Clouds/Clouds_0{0}.png", 1, 5), // hai đám to nhất, các đám khác quá mỏng để che
            tree = Load<GameObject>("Assets/Prefabs/Tree1.prefab"),
            gold = Load<GameObject>("Assets/Prefabs/Gold Stone 3.prefab"),
            dust = Load<GameObject>("Assets/Prefabs/Dust.prefab")
        };
        // Vùng 1, 2, 3 dùng Tilemap_color 1, 3, 5.
        assets.grassHill = Array.ConvertAll(new[] { 1, 3, 5 }, color => LoadMany<TileBase>(
            TileSettings + "Sliced Tiles/Tilemap_color" + color + "_{0}.asset",
            4, 5, 6, 7, 12, 13, 14, 15, 20, 21, 22, 23, 34, 35, 36, 37));

        // Vùng 1 đồng cỏ, vùng 2 mỏ đá, vùng 3 rừng bị chặt. Ghi một tile hai lần thì nó xuất hiện nhiều gấp đôi.
        TileBase[] stumps = LoadMany<TileBase>(DecorTiles + "Stump_{0}.asset", 1, 2); // 3, 4 là gốc bạch dương, map không có cây này
        TileBase[] stones = LoadMany<TileBase>(DecorTiles + "Stone_{0}.asset", 1, 2, 3, 4);
        assets.hillDecor = new[]
        {
            assets.bushes,
            Join(stones, stumps),
            stumps
        };
        return ok ? assets : null;
    }

    static TileBase[] Join(TileBase[] first, params TileBase[] second)
    {
        var all = new List<TileBase>(first);
        all.AddRange(second);
        return all.ToArray();
    }

    // Tìm được cả object đang tắt, khác với GameObject.Find.
    static GameObject FindRoot(Scene scene, string name)
    {
        return Array.Find(scene.GetRootGameObjects(), go => go.name == name);
    }

    // Nhà, cây, vàng có sẵn trong scene. Bỏ qua nhân vật vì chúng di chuyển.
    static List<SpriteRenderer> FindObstacles(Scene scene)
    {
        var obstacles = new List<SpriteRenderer>();
        foreach (GameObject go in scene.GetRootGameObjects())
        {
            if (go.name == RootName) continue;
            foreach (SpriteRenderer sprite in go.GetComponentsInChildren<SpriteRenderer>()) // chỉ lấy object đang bật
                if (!sprite.GetComponentInParent<CharacterBase>() && !sprite.GetComponentInParent<PlayerController>())
                    obstacles.Add(sprite);
        }
        return obstacles;
    }

    // ---------------------------------------------------------------- Điều kiện của một ô

    static List<Vector2Int> AllCells()
    {
        var cells = new List<Vector2Int>(MapFile.Width * MapFile.Height);
        for (int y = 0; y < MapFile.Height; y++)
            for (int x = 0; x < MapFile.Width; x++)
                cells.Add(new Vector2Int(MapFile.MinX + x, MapFile.MinY + y));
        return cells;
    }

    static void AddCells(HashSet<Vector2Int> cells, Bounds bounds)
    {
        for (int x = Mathf.FloorToInt(bounds.min.x); x < Mathf.CeilToInt(bounds.max.x); x++)
            for (int y = Mathf.FloorToInt(bounds.min.y); y < Mathf.CeilToInt(bounds.max.y); y++)
                cells.Add(new Vector2Int(x, y));
    }

    static Vector2 Center(Vector2Int cell)
    {
        return new Vector2(cell.x + 0.5f, cell.y + 0.5f);
    }

    static bool TouchesWater(MapFile map, Vector2Int cell)
    {
        return Array.Exists(FourSides, side => map.IsWater(cell + side));
    }

    // Hàng nước dưới cùng, ngay trên bờ đất. Giống chân đồi: không chặn, để đầu Player lấn lên nước khi đứng ở bờ.
    // Chân vẫn ở trên đất, vì collider của Player cao hơn 1 ô nên vướng hàng nước phía trên.
    static bool IsSouthShore(MapFile map, Vector2Int cell)
    {
        return !map.IsWater(cell + Vector2Int.down) && map.IsWater(cell + Vector2Int.up);
    }

    // Đúng nếu một trong 9 ô (chính nó và 8 ô quanh) thỏa điều kiện.
    static bool AnyAround(Vector2Int cell, Predicate<Vector2Int> condition)
    {
        for (int dx = -1; dx <= 1; dx++)
            for (int dy = -1; dy <= 1; dy++)
                if (condition(new Vector2Int(cell.x + dx, cell.y + dy))) return true;
        return false;
    }

    static bool NearWater(MapFile map, Vector2Int cell) { return AnyAround(cell, map.IsWater); }

    static bool NearRoad(MapFile map, Vector2Int cell) { return AnyAround(cell, map.road.Contains); }

    static bool NearCamp(MapFile map, Vector2Int cell, float distance)
    {
        return map.lanes.Exists(lane => Vector2.Distance(cell, lane.points[0]) < distance);
    }

    // ---------------------------------------------------------------- Tạo tilemap

    // Xóa phần tool đã dựng lần trước, giữ lại Decor bạn vẽ tay.
    static Transform PrepareRoot(Scene scene)
    {
        GameObject root = FindRoot(scene, RootName);
        if (root == null)
        {
            root = new GameObject(RootName, typeof(Grid));
            Undo.RegisterCreatedObjectUndo(root, "Tạo MapGrid");
            return root.transform;
        }
        for (int i = root.transform.childCount - 1; i >= 0; i--)
        {
            GameObject child = root.transform.GetChild(i).gameObject;
            if (child.name != DecorName) Undo.DestroyObjectImmediate(child);
        }
        return root.transform;
    }

    static GameObject CreateChild(Transform root, string name, params Type[] components)
    {
        var go = new GameObject(name, components);
        go.transform.SetParent(root, false);
        Undo.RegisterCreatedObjectUndo(go, "Tạo " + name);
        return go;
    }

    static Tilemap CreateLayer(Transform root, Renderer look, string name, int order, TileBase tile, List<Vector2Int> cells)
    {
        GameObject go = CreateChild(root, name, typeof(Tilemap), typeof(TilemapRenderer));
        var renderer = go.GetComponent<TilemapRenderer>();
        renderer.sharedMaterial = look.sharedMaterial;
        renderer.sortingLayerID = look.sortingLayerID;
        renderer.sortingOrder = order;

        var positions = new Vector3Int[cells.Count];
        var tiles = new TileBase[cells.Count];
        for (int i = 0; i < cells.Count; i++)
        {
            positions[i] = (Vector3Int)cells[i];
            tiles[i] = tile;
        }
        var tilemap = go.GetComponent<Tilemap>();
        tilemap.SetTiles(positions, tiles);
        return tilemap;
    }

    static void AddCollider(Tilemap tilemap)
    {
        GameObject go = tilemap.gameObject;
        go.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Static;
        var composite = go.AddComponent<CompositeCollider2D>();
        composite.geometryType = CompositeCollider2D.GeometryType.Polygons;
        var tileCollider = go.AddComponent<TilemapCollider2D>();
        tileCollider.compositeOperation = Collider2D.CompositeOperation.Merge;
        tileCollider.ProcessTilemapChanges();
        composite.GenerateGeometry();
    }

    // Tên 3 lớp giữ như Grid cũ:
    // Collision-Low = chân đồi, Player đứng lên được. Collision-High = thân đồi, chặn Player.
    // Non-Collision-High = hàng đỉnh, Player đi khuất phía sau.
    static void CreateHills(Transform root, Renderer look, Assets assets, MapFile map)
    {
        var none = new List<Vector2Int>();
        Tilemap low = CreateLayer(root, look, "Collision-Low", HillLowOrder, null, none);
        Tilemap high = CreateLayer(root, look, "Collision-High", HillHighOrder, null, none);
        Tilemap top = CreateLayer(root, look, "Non-Collision-High", HillHighOrder, null, none);

        foreach (Hill hill in map.hills)
        {
            RectInt area = hill.area;
            TileBase[] tiles = hill.grassTop ? assets.grassHill[map.grass[area.min] - 1] : assets.rockHill;
            foreach (Vector2Int cell in area.allPositionsWithin)
            {
                int column = area.width == 1 ? 3 : cell.x == area.xMin ? 0 : cell.x == area.xMax - 1 ? 2 : 1;
                int fromBottom = cell.y - area.yMin;
                bool isTop = cell.y == area.yMax - 1;
                int row = isTop ? 0 : fromBottom == 0 ? 3 : fromBottom == 1 ? 2 : 1;

                Tilemap layer = isTop ? top : fromBottom == 0 ? low : high;
                layer.SetTile((Vector3Int)cell, tiles[row * 4 + column]);
            }
        }
        AddCollider(high);
    }

    // Tide: những thứ đổi giữa ngày và đêm. Tool chỉ dựng cảnh ban ngày, script Tide đổi lúc chơi.
    //   Sand, SandFoam: bãi cát và bọt nước, đang trong suốt. Block: collider nước ở lối qua.
    //   Shores: điểm bờ phía nhà chính của từng lối.
    static int CreateTide(Transform root, TilemapRenderer look, Assets assets, MapFile map)
    {
        Transform tide = CreateChild(root, "Tide").transform;
        var crossing = new List<Vector2Int>(map.road).FindAll(map.IsCrossing);

        // Sand vẽ lại TOÀN BỘ đường: Rule Tile nhìn ô bên cạnh để chọn viền, vẽ riêng lối qua sẽ bị viền cắt ngang.
        Tilemap foam = CreateLayer(tide, look, "SandFoam", 11, assets.foam, crossing.FindAll(c => TouchesWater(map, c)));
        Tilemap sand = CreateLayer(tide, look, "Sand", 14, assets.road, new List<Vector2Int>(map.road));
        foam.color = sand.color = new Color(1f, 1f, 1f, 0f);

        Tilemap block = CreateLayer(tide, look, "Block", 20, assets.marker, crossing);
        block.GetComponent<TilemapRenderer>().enabled = false;
        AddCollider(block);

        Transform shores = NewEmpty("Shores", tide);
        foreach (Lane lane in map.lanes)
        {
            bool crossed = false;
            foreach (Vector2Int cell in MapFile.CellsAlong(lane))
            {
                if (AnyAround(cell, map.IsCrossing)) crossed = true;
                else if (crossed) // ô đầu tiên đã rời hẳn lối qua, về phía nhà chính
                {
                    NewEmpty("Shore_" + (shores.childCount + 1), shores).position = map.RoadCenter(cell);
                    crossed = false;
                }
            }
        }
        return shores.childCount;
    }

    // Lanes/Lane_L1_1/Point_0, Point_1...: điểm dẫn đường cho địch đi theo sau này. Point_0 là tâm trại địch.
    static void CreateLanes(Transform root, MapFile map)
    {
        Transform parent = CreateChild(root, "Lanes").transform;
        var countPerLevel = new int[4];
        foreach (Lane lane in map.lanes)
        {
            countPerLevel[lane.level]++;
            Transform laneObject = NewEmpty("Lane_L" + lane.level + "_" + countPerLevel[lane.level], parent);
            for (int i = 0; i < lane.points.Count; i++)
                NewEmpty("Point_" + i, laneObject).position = map.RoadCenter(lane.points[i]);
        }
    }

    static Transform NewEmpty(string name, Transform parent)
    {
        Transform t = new GameObject(name).transform;
        t.SetParent(parent, false);
        return t;
    }

    // ---------------------------------------------------------------- Trại địch

    static List<SpriteRenderer> CreateCamps(Transform root, SpriteRenderer look, Assets assets, MapFile map, StringBuilder report)
    {
        Transform parent = CreateChild(root, "Camps").transform;
        Transform lanes = root.Find("Lanes");
        int enemyHurt = LayerMask.NameToLayer("EnemyHurt");
        int unitLayers = LayerMask.GetMask("AllyHurt", "EnemyHurt");
        var buildings = new List<SpriteRenderer>();
        var countPerLevel = new int[4];
        foreach (Lane lane in map.lanes)
        {
            countPerLevel[lane.level]++;
            string suffix = "_L" + lane.level + "_" + countPerLevel[lane.level];
            Vector2 center = map.RoadCenter(lane.points[0]);
            int forward = Math.Sign(lane.points[1].x - lane.points[0].x);

            Transform camp = CreateChild(parent, "Camp" + suffix).transform;
            camp.position = center;
            int placed = 0;
            CampBuilding Place(Sprite sprite, float along, float side, CampSpec spec)
            {
                CampBuilding placedBuilding = TryPlace(camp, sprite, center + new Vector2(along * forward, side), spec);
                if (placedBuilding != null) placed++;
                return placedBuilding;
            }

            Place(assets.castle, 0f, 3.5f, CastleSpec);
            CampBuilding tower = Place(assets.tower, -2f, -3.5f, TowerSpec);
            CampBuilding house = Place(assets.house, 1f, -3f, HouseSpec);
            Place(assets.house2, 4f, 3f, HouseSpec);
            Place(assets.house3, 4f, -3f, HouseSpec);
            Place(assets.barracks, 7.5f, 3.5f, BarracksSpec);
            Place(assets.tower, 7f, -3.5f, TowerSpec);
            Place(assets.barracks, 10.5f, -3.5f, BarracksSpec);
            Place(assets.house, 10f, 3f, HouseSpec);
            Place(assets.house2, -4f, -3f, HouseSpec);
            Place(assets.house3, -4f, 3f, HouseSpec);

            var enemyCamp = camp.gameObject.AddComponent<EnemyCamp>();
            enemyCamp.zone = map.grass.TryGetValue(lane.points[0], out int zone) ? zone : 1;
            enemyCamp.rebuilds = enemyCamp.zone != 1;
            var so = new SerializedObject(enemyCamp);
            so.FindProperty("lane").objectReferenceValue = lanes != null ? lanes.Find("Lane" + suffix) : null;
            SetArray(so.FindProperty("growTemplates"), tower, house);
            so.FindProperty("unitLayers").intValue = unitLayers;
            so.FindProperty("maxBuildings").intValue = placed + 2;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        return buildings;

        CampBuilding TryPlace(Transform camp, Sprite sprite, Vector2 position, CampSpec spec)
        {
            var cells = new HashSet<Vector2Int>();
            AddCells(cells, new Bounds(position, sprite.bounds.size));
            foreach (Vector2Int cell in cells)
                if (!map.grass.ContainsKey(cell) || map.road.Contains(cell) || map.hillCells.Contains(cell))
                {
                    report.Append("\nTrại tại ").Append(position).Append(" không đủ chỗ cho ").Append(sprite.name).Append(".");
                    return null;
                }

            SpriteRenderer renderer = CreateSprite(camp, look, sprite, position, 0);
            GameObject go = renderer.gameObject;
            go.layer = enemyHurt;
            var box = go.AddComponent<BoxCollider2D>();
            box.size = spec.colliderSize;
            box.offset = spec.colliderOffset;
            box.includeLayers = LayerMask.GetMask("AllyHurt");
            go.AddComponent<SortByBase>();
            var health = go.AddComponent<HealthSystem>();
            health.maxHealth = health.currentHealth = spec.health;
            health.destroyOnDeath = false;
            var building = go.AddComponent<CampBuilding>();
            building.woodLoot = spec.wood;
            building.goldLoot = spec.gold;
            building.rebuildTime = spec.rebuild;
            var so = new SerializedObject(building);
            so.FindProperty("dustPrefab").objectReferenceValue = assets.dust;
            so.FindProperty("unitLayers").intValue = unitLayers;
            so.ApplyModifiedPropertiesWithoutUndo();
            buildings.Add(renderer);
            return building;
        }
    }

    struct CampSpec
    {
        public int health, wood, gold;
        public float rebuild;
        public Vector2 colliderSize, colliderOffset;
    }

    static readonly CampSpec CastleSpec = new CampSpec { health = 800, wood = 40, gold = 30, rebuild = 180f,
        colliderSize = new Vector2(3.9f, 0.8f), colliderOffset = new Vector2(0f, -0.75f) };
    static readonly CampSpec TowerSpec = new CampSpec { health = 400, wood = 15, gold = 20, rebuild = 120f,
        colliderSize = new Vector2(1.25f, 0.72f), colliderOffset = new Vector2(0f, -0.43f) };
    static readonly CampSpec BarracksSpec = new CampSpec { health = 350, wood = 20, gold = 15, rebuild = 120f,
        colliderSize = new Vector2(2.36f, 0.78f), colliderOffset = new Vector2(0f, -0.72f) };
    static readonly CampSpec HouseSpec = new CampSpec { health = 250, wood = 25, gold = 10, rebuild = 120f,
        colliderSize = new Vector2(1.4f, 0.6f), colliderOffset = new Vector2(0f, -0.55f) };

    static void SetArray(SerializedProperty array, params Object[] items)
    {
        Object[] kept = Array.FindAll(items, item => item != null);
        array.arraySize = kept.Length;
        for (int i = 0; i < kept.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = kept[i];
    }

    // ---------------------------------------------------------------- Cây, vàng

    static GameObject CreateResources(Transform root, Assets assets, int zone, List<Vector2Int> candidates,
        Random random, StringBuilder report)
    {
        GameObject parent = CreateChild(root, "Resources_L" + zone);
        MapSettings settings = assets.settings;
        MapSettings.ZoneResources amount = settings.GetZone(zone);
        var used = new List<Vector2Int>();

        int trees = PlaceClusters(parent.transform, assets.tree, amount.trees, settings.treesPerCluster, settings, candidates, used, random);
        int gold = PlaceClusters(parent.transform, assets.gold, amount.goldStones, settings.goldPerCluster, settings, candidates, used, random);

        report.Append("\nVùng ").Append(zone).Append(": ").Append(trees).Append("/").Append(amount.trees).Append(" cây, ")
            .Append(gold).Append("/").Append(amount.goldStones).Append(" vàng, ");
        return parent;
    }

    static int PlaceClusters(Transform parent, GameObject prefab, int total, int perCluster, MapSettings settings,
        List<Vector2Int> candidates, List<Vector2Int> used, Random random)
    {
        int placed = 0;
        // Giới hạn số lần thử để không lặp vô hạn khi vùng hết chỗ.
        for (int attempt = 0; attempt < 300 && placed < total && candidates.Count > 0; attempt++)
        {
            Vector2Int center = candidates[random.Next(candidates.Count)];
            for (int i = 0; i < perCluster && placed < total; i++)
            {
                List<Vector2Int> free = candidates.FindAll(c => Vector2Int.Distance(c, center) <= settings.clusterRadius
                    && used.TrueForAll(u => Vector2Int.Distance(c, u) >= settings.betweenResources));
                if (free.Count == 0) break;

                Vector2Int cell = free[random.Next(free.Count)];
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
                instance.transform.position = Center(cell);
                used.Add(cell);
                placed++;
            }
        }
        return placed;
    }

    // ---------------------------------------------------------------- Đá, mây, trang trí

    static SpriteRenderer CreateSprite(Transform parent, SpriteRenderer look, Sprite sprite, Vector2 position, int order)
    {
        var renderer = new GameObject(sprite.name).AddComponent<SpriteRenderer>();
        renderer.transform.SetParent(parent, false);
        renderer.transform.position = position;
        renderer.sprite = sprite;
        renderer.sharedMaterial = look.sharedMaterial;
        renderer.sortingLayerID = look.sortingLayerID;
        renderer.sortingOrder = order;
        return renderer;
    }

    static int CreateLandRocks(Transform root, SpriteRenderer look, Sprite[] rocks, int count, Random random, List<Vector2Int> cells)
    {
        Transform parent = CreateChild(root, "Rocks").transform;
        List<Vector2Int> picked = PickSpread(cells, count, 3f, random);
        foreach (Vector2Int cell in picked)
            CreateSprite(parent, look, rocks[random.Next(rocks.Length)], Center(cell), 0);
        return picked.Count;
    }

    static int CreateWaterRocks(Transform root, TilemapRenderer look, TileBase[] rocks, int count, Random random, List<Vector2Int> cells)
    {
        Tilemap tilemap = CreateLayer(root, look, "WaterRocks", 16, null, new List<Vector2Int>());
        List<Vector2Int> picked = PickSpread(cells, count, 4f, random);
        foreach (Vector2Int cell in picked)
            tilemap.SetTile((Vector3Int)cell, rocks[random.Next(rocks.Length)]);
        return picked.Count;
    }

    // Bụi cây dọc đường và đồ trang trí quanh chân đồi. Không chặn gì.
    // Cùng layer và order với Monastery, và vẽ từng ô riêng (Individual) để mỗi bụi so trục Y với nhân vật:
    // đứng thấp hơn thì che bụi, đứng cao hơn thì bị bụi che.
    static int CreateAutoDecor(Transform root, SpriteRenderer look, Assets assets, MapFile map,
        List<SpriteRenderer> obstacles, List<Vector2Int> grass, Random random)
    {
        Tilemap tilemap = CreateLayer(root, look, "AutoDecor", look.sortingOrder, null, new List<Vector2Int>());
        tilemap.GetComponent<TilemapRenderer>().mode = TilemapRenderer.Mode.Individual;
        var taken = new HashSet<Vector2Int>(map.hillCells);
        foreach (SpriteRenderer obstacle in obstacles) AddCells(taken, obstacle.bounds);
        List<Vector2Int> free = grass.FindAll(c => !taken.Contains(c) && !NearRoad(map, c) && !NearWater(map, c));

        int count = 0;
        foreach (Hill hill in map.hills)
        {
            TileBase[] theme = assets.hillDecor[map.grass[hill.area.min] - 1];
            List<Vector2Int> foot = free.FindAll(c => AnyAround(c, hill.area.Contains));
            Place(foot, assets.settings.decorPerHill, 1.5f, theme);
        }

        // Cách mép đường đúng 1 ô: bản thân ô không sát đường, nhưng có ô bên cạnh sát đường.
        List<Vector2Int> roadside = free.FindAll(c => tilemap.GetTile((Vector3Int)c) == null && AnyAround(c, n => NearRoad(map, n)));
        Place(roadside, assets.settings.roadBushes, 4f, assets.bushes);
        return count;

        void Place(List<Vector2Int> cells, int amount, float minDistance, TileBase[] tiles)
        {
            foreach (Vector2Int cell in PickSpread(cells, amount, minDistance, random))
            {
                tilemap.SetTile((Vector3Int)cell, tiles[random.Next(tiles.Length)]);
                count++;
            }
        }
    }

    // Chọn ngẫu nhiên các ô cách nhau ít nhất minDistance.
    static List<Vector2Int> PickSpread(List<Vector2Int> cells, int count, float minDistance, Random random)
    {
        var picked = new List<Vector2Int>();
        for (int attempt = 0; attempt < count * 30 && picked.Count < count && cells.Count > 0; attempt++)
        {
            Vector2Int cell = cells[random.Next(cells.Count)];
            if (picked.TrueForAll(p => Vector2Int.Distance(p, cell) >= minDistance)) picked.Add(cell);
        }
        return picked;
    }

    // Mây to thả rải rác, không phủ kín, để điện thoại đỡ phải vẽ nhiều lớp trong suốt chồng nhau.
    static int CreateClouds(Transform root, SpriteRenderer look, Sprite[] clouds, MapFile map, int zone, int count, Random random)
    {
        Transform parent = CreateChild(root, "Clouds_L" + zone).transform;
        List<Vector2Int> cells = new List<Vector2Int>(map.grass.Keys).FindAll(c => map.IsZone(c, zone) && CloudFits(map, Center(c)));
        List<Vector2Int> picked = PickSpread(cells, count, CloudSpacing, random);
        foreach (Vector2Int cell in picked)
        {
            SpriteRenderer cloud = CreateSprite(parent, look, clouds[random.Next(clouds.Length)], Center(cell), 100);
            cloud.transform.localScale = Vector3.one * CloudSize;
        }
        return picked.Count;
    }

    // Thân mây phải nằm trong map, không che vùng 1 và lối thủy triều.
    static bool CloudFits(MapFile map, Vector2 position)
    {
        int minX = Mathf.FloorToInt(position.x - CloudHalfWidth), maxX = Mathf.FloorToInt(position.x + CloudHalfWidth);
        int minY = Mathf.FloorToInt(position.y - CloudBottom), maxY = Mathf.FloorToInt(position.y + CloudTop);
        if (minX < MapFile.MinX || maxX >= MapFile.MinX + MapFile.Width) return false;
        if (minY < MapFile.MinY || maxY >= MapFile.MinY + MapFile.Height) return false;

        for (int x = minX; x <= maxX; x++)
            for (int y = minY; y <= maxY; y++)
            {
                var cell = new Vector2Int(x, y);
                if (map.IsZone(cell, 1) || AnyAround(cell, map.IsCrossing)) return false;
            }
        return true;
    }
}
