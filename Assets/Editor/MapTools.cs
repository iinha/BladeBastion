using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

// Công cụ dựng map, chỉ chạy trong Editor (thư mục tên "Editor" không được đưa vào bản build).
public static class MapTools
{
    const string FlatTexture = "Assets/Sprites/Tilemap_Flat.png";
    const string UserTiles = "Assets/Sprites/Grass Tiles/";
    const string RuleTileFolder = "Assets/Map/RuleTiles";
    const string OldGrassPath = RuleTileFolder + "/OldGrass.asset";
    const string FixSceneName = "SampleScene";

    // Vùng cỏ/cát hiện có: ô (-37,-16), rộng 88, cao 36.
    static readonly BoundsInt MapArea = new BoundsInt(-37, -16, 0, 88, 36, 1);

    // ---------------------------------------------------------------- Menu 1

    [MenuItem("Tools/Map/1. Tạo Rule Tile cỏ cũ")]
    static void CreateOldGrass()
    {
        // Bốn hàng của khối cỏ trong Tilemap_Flat.png, mỗi hàng 4 mảnh.
        // Cột 0,1,2 = trái, giữa, phải. Cột 3 = dải dọc rộng 1 ô.
        // Hàng 0,1,2 = trên, giữa, dưới. Hàng 3 = dải ngang cao 1 ô.
        int[] pieces =
        {
             0,  1,  2,  3,
            10, 11, 12, 13,
            18, 19, 20, 21,
            26, 27, 28, 29
        };
        RuleTile tile = CreateGroundRuleTile(OldGrassPath, FlatTexture, "Tilemap_Flat_", pieces);
        if (tile == null) return;

        EditorGUIUtility.PingObject(tile);
        Debug.Log("[MapTools] Đã tạo " + OldGrassPath + " với " + tile.m_TilingRules.Count + " luật.");
    }

    static RuleTile CreateGroundRuleTile(string assetPath, string texturePath, string spritePrefix, int[] pieces)
    {
        var sprites = new Dictionary<string, Sprite>();
        foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(texturePath))
            if (asset is Sprite sprite) sprites[sprite.name] = sprite;

        var rules = new List<RuleTile.TilingRule>();
        for (int row = 0; row < 4; row++)
        {
            for (int col = 0; col < 4; col++)
            {
                string spriteName = spritePrefix + pieces[row * 4 + col];
                if (!sprites.TryGetValue(spriteName, out Sprite sprite))
                {
                    Debug.LogError("[MapTools] Không thấy sprite " + spriteName + " trong " + texturePath);
                    return null;
                }

                // Mảnh này cần có đất ở phía nào?
                bool up = row == 1 || row == 2;
                bool down = row == 0 || row == 1;
                bool left = col == 1 || col == 2;
                bool right = col == 0 || col == 1;
                rules.Add(CreateRule(sprite, up, right, down, left));
            }
        }

        // Asset đã có thì cập nhật tại chỗ để giữ GUID, map đang dùng nó không bị mất tile.
        RuleTile tile = AssetDatabase.LoadAssetAtPath<RuleTile>(assetPath);
        bool isNew = tile == null;
        if (isNew) tile = ScriptableObject.CreateInstance<RuleTile>();

        tile.m_DefaultSprite = rules[5].m_Sprites[0]; // hàng 1, cột 1 = mảnh giữa
        tile.m_DefaultColliderType = Tile.ColliderType.None;
        tile.m_TilingRules = rules;
        tile.UpdateNeighborPositions();

        if (isNew)
        {
            Directory.CreateDirectory(RuleTileFolder);
            AssetDatabase.Refresh();
            AssetDatabase.CreateAsset(tile, assetPath);
        }
        EditorUtility.SetDirty(tile);
        AssetDatabase.SaveAssetIfDirty(tile);
        return tile;
    }

    static RuleTile.TilingRule CreateRule(Sprite sprite, bool up, bool right, bool down, bool left)
    {
        return new RuleTile.TilingRule
        {
            m_Sprites = new[] { sprite },
            m_ColliderType = Tile.ColliderType.None,
            m_NeighborPositions = new List<Vector3Int> { Vector3Int.up, Vector3Int.right, Vector3Int.down, Vector3Int.left },
            m_Neighbors = new List<int> { Need(up), Need(right), Need(down), Need(left) }
        };
    }

    // This = ô kề phải cùng loại. NotThis = ô kề phải khác loại (hoặc trống).
    static int Need(bool sameTile)
    {
        return sameTile ? RuleTile.TilingRuleOutput.Neighbor.This : RuleTile.TilingRuleOutput.Neighbor.NotThis;
    }

    // ---------------------------------------------------------------- Menu 2

    [MenuItem("Tools/Map/2. Sửa map hiện tại")]
    static void FixCurrentMap()
    {
        // 1) Kiểm tra đủ mọi thứ trước, thiếu thì dừng khi chưa đổi gì.
        if (EditorApplication.isPlaying)
        {
            Debug.LogError("[MapTools] Hãy thoát Play Mode trước.");
            return;
        }
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.name != FixSceneName)
        {
            Debug.LogError("[MapTools] Menu này chỉ chạy trong " + FixSceneName + ", scene đang mở là " + scene.name);
            return;
        }

        GameObject grid = GameObject.Find("Grid");
        Tilemap ground = FindTilemap(grid, "Ground");
        Tilemap cliffTop = FindTilemap(grid, "Non-Collision-High");
        Tilemap cliffMiddle = FindTilemap(grid, "Collision-High");
        Tilemap cliffFace = FindTilemap(grid, "Collision-Low");
        Tilemap decor = FindTilemap(grid, "Non-Collision-Low");
        if (!ground || !cliffTop || !cliffMiddle || !cliffFace || !decor) return;

        RuleTile oldGrass = AssetDatabase.LoadAssetAtPath<RuleTile>(OldGrassPath);
        if (oldGrass == null)
        {
            Debug.LogError("[MapTools] Chưa có OldGrass. Chạy menu 1 trước.");
            return;
        }
        TileBase sandTile = LoadUserTile("Tilemap_Flat_15");
        TileBase[] topRow = LoadCliffRow(0, 1, 2);
        TileBase[] middleRow = LoadCliffRow(8, 9, 10);
        TileBase[] faceRow = LoadCliffRow(12, 13, 14);
        if (sandTile == null || topRow == null || middleRow == null || faceRow == null) return;

        // 2) Gộp mọi thay đổi thành một bước Undo.
        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Sửa map hiện tại");
        foreach (Tilemap map in new[] { ground, cliffTop, cliffMiddle, cliffFace, decor })
            Undo.RegisterCompleteObjectUndo(map, "Sửa map hiện tại");

        // Lỗi 1 + 2: cát nằm dưới, cỏ nằm trên và tự chọn mảnh viền.
        FillSand(grid, ground, sandTile);
        int grassCount = RepaintGrass(ground, oldGrass);

        // Lỗi 4: vách đá x 1→6 đúng mảnh trái / giữa / phải.
        // Mặt vách (Collision-Low) cố ý không có collider: Player đứng sát vách, thân che lên mặt đá.
        // Hàng y 2 (Collision-High) mới là hàng chặn.
        PaintRow(cliffTop, 3, topRow);
        PaintRow(cliffMiddle, 2, middleRow);
        PaintRow(cliffFace, 1, faceRow);

        // Lỗi 5: hai bụi cỏ nằm đè lên vách.
        decor.SetTile(new Vector3Int(4, 1, 0), null);
        decor.SetTile(new Vector3Int(6, 3, 0), null);

        // Lỗi 6: rìa map chặn được Player.
        CreateMapBounds();

        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("[MapTools] Đã sửa map: " + grassCount + " ô cỏ dùng OldGrass. Scene CHƯA lưu: ưng thì Ctrl+S, không ưng thì Ctrl+Z.");
    }

    static Tilemap FindTilemap(GameObject grid, string name)
    {
        Transform child = grid != null ? grid.transform.Find(name) : null;
        Tilemap map = child != null ? child.GetComponent<Tilemap>() : null;
        if (map == null) Debug.LogError("[MapTools] Không thấy tilemap Grid/" + name);
        return map;
    }

    static TileBase LoadUserTile(string name)
    {
        TileBase tile = AssetDatabase.LoadAssetAtPath<TileBase>(UserTiles + name + ".asset");
        if (tile == null) Debug.LogError("[MapTools] Không thấy tile " + UserTiles + name + ".asset");
        return tile;
    }

    // Một hàng vách rộng 6 ô: trái, giữa x4, phải.
    static TileBase[] LoadCliffRow(int left, int middle, int right)
    {
        TileBase l = LoadUserTile("Tilemap_Elevation_" + left);
        TileBase m = LoadUserTile("Tilemap_Elevation_" + middle);
        TileBase r = LoadUserTile("Tilemap_Elevation_" + right);
        if (l == null || m == null || r == null) return null;
        return new[] { l, m, m, m, m, r };
    }

    static void PaintRow(Tilemap map, int y, TileBase[] row)
    {
        for (int i = 0; i < row.Length; i++)
            map.SetTile(new Vector3Int(1 + i, y, 0), row[i]);
    }

    static void FillSand(GameObject grid, Tilemap ground, TileBase sandTile)
    {
        Transform existing = grid.transform.Find("Sand");
        if (existing != null) return; // đã chạy lần trước

        var go = new GameObject("Sand", typeof(Tilemap), typeof(TilemapRenderer));
        Undo.RegisterCreatedObjectUndo(go, "Tạo Sand");
        go.transform.SetParent(grid.transform, false);

        var renderer = go.GetComponent<TilemapRenderer>();
        var groundRenderer = ground.GetComponent<TilemapRenderer>();
        renderer.sharedMaterial = groundRenderer.sharedMaterial;
        renderer.sortingLayerID = groundRenderer.sortingLayerID;
        renderer.sortingOrder = groundRenderer.sortingOrder - 1; // ngay dưới Ground

        var tiles = new TileBase[MapArea.size.x * MapArea.size.y];
        for (int i = 0; i < tiles.Length; i++) tiles[i] = sandTile;
        go.GetComponent<Tilemap>().SetTilesBlock(MapArea, tiles);
    }

    static int RepaintGrass(Tilemap ground, RuleTile oldGrass)
    {
        // Đọc hết trước rồi mới ghi, để việc ghi không ảnh hưởng việc đọc.
        var tiles = new TileBase[MapArea.size.x * MapArea.size.y];
        int index = 0, grassCount = 0;
        for (int y = MapArea.yMin; y < MapArea.yMax; y++)
        {
            for (int x = MapArea.xMin; x < MapArea.xMax; x++)
            {
                if (IsGrass(ground.GetSprite(new Vector3Int(x, y, 0))))
                {
                    tiles[index] = oldGrass;
                    grassCount++;
                }
                index++; // ô cát giữ null: bỏ trống để thấy lớp Sand bên dưới
            }
        }
        ground.SetTilesBlock(MapArea, tiles);
        return grassCount;
    }

    // Trong Tilemap_Flat.png, khối cỏ nằm ở 256 px bên trái, khối cát nằm bên phải.
    static bool IsGrass(Sprite sprite)
    {
        return sprite != null && sprite.rect.x < 256;
    }

    static void CreateMapBounds()
    {
        if (GameObject.Find("MapBounds") != null) return; // đã chạy lần trước

        var go = new GameObject("MapBounds");
        Undo.RegisterCreatedObjectUndo(go, "Tạo MapBounds");
        var edge = go.AddComponent<EdgeCollider2D>();
        edge.points = new[]
        {
            new Vector2(MapArea.xMin, MapArea.yMin),
            new Vector2(MapArea.xMin, MapArea.yMax),
            new Vector2(MapArea.xMax, MapArea.yMax),
            new Vector2(MapArea.xMax, MapArea.yMin),
            new Vector2(MapArea.xMin, MapArea.yMin) // quay về điểm đầu để khép kín
        };
    }
}
