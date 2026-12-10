using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

public class WaterBorder : MonoBehaviour
{
    [SerializeField] int border = 20;

    void Awake()
    {
        Tilemap water = transform.Find("Water").GetComponent<Tilemap>();
        water.CompressBounds();
        BoundsInt map = water.cellBounds;
        TileBase tile = water.GetTile(map.min);

        var cells = new List<Vector3Int>();
        for (int y = map.yMin - border; y < map.yMax + border; y++)
            for (int x = map.xMin - border; x < map.xMax + border; x++)
            {
                var cell = new Vector3Int(x, y, 0);
                if (!map.Contains(cell)) cells.Add(cell);
            }

        var tiles = new TileBase[cells.Count];
        System.Array.Fill(tiles, tile);
        water.SetTiles(cells.ToArray(), tiles);
    }
}
