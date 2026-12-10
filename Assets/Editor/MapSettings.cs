using System;
using UnityEngine;

// Các số để cân bằng map. Chỉnh trong Inspector của Assets/Map/MapSettings.asset rồi chạy lại Tools > Dựng Map_Main.
public class MapSettings : ScriptableObject
{
    [Serializable]
    public class ZoneResources
    {
        [Min(0)] public int trees;
        [Min(0)] public int goldStones;
    }

    [Tooltip("Cùng seed thì ra cùng bố cục. Đổi số để có bố cục khác.")]
    public int seed = 7;

    [Tooltip("Đường đất rộng mấy ô. Rộng 1 ô thì Player không qua được lối ngang sông, vì collider cao hơn 1 ô.")]
    [Range(1, 3)] public int roadWidth = 2;

    [Header("Số lượng từng vùng")]
    public ZoneResources zone1 = new ZoneResources { trees = 14, goldStones = 10 };
    public ZoneResources zone2 = new ZoneResources { trees = 10, goldStones = 12 };
    public ZoneResources zone3 = new ZoneResources { trees = 6, goldStones = 14 };

    [Header("Cụm")]
    [Min(1)] public int treesPerCluster = 4;
    [Min(1)] public int goldPerCluster = 3;
    [Min(1)] public float clusterRadius = 4f;

    [Header("Khoảng cách tối thiểu (ô)")]
    [Min(0)] public float fromBase = 8f;
    [Min(0)] public float fromCamp = 9f;
    [Min(0)] public float betweenResources = 2f;

    [Header("Mây che vùng chưa mở")]
    [Tooltip("Số mây mỗi vùng. Mây to trong suốt là thứ nặng trên điện thoại, nên giữ ít.")]
    [Min(0)] public int cloudsPerZone = 14;

    [Header("Đá nhỏ trang trí, không chặn xây")]
    [Min(0)] public int landRocks = 24;
    [Min(0)] public int waterRocks = 20;

    [Header("Bụi cây, đá, gốc cây, không chặn xây")]
    [Min(0)] public int roadBushes = 30;
    [Min(0)] public int decorPerHill = 4;

    public ZoneResources GetZone(int zone)
    {
        return zone == 1 ? zone1 : zone == 2 ? zone2 : zone3;
    }
}
