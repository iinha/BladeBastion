using UnityEngine;

public class ResourceManager : MonoBehaviour
{
    public static ResourceManager Instance { get; private set; }

    [Header("Tài nguyên Khởi điểm")]
    public int currentWood = 100;
    public int currentGold = 50;

    void Awake()
    {
        if (Instance != null && Instance != this) Destroy(gameObject);
        else Instance = this;
    }

    public void AddWood(int amount)
    {
        currentWood += amount;
        Debug.Log($"[Kho] +{amount} Gỗ. Tổng Gỗ: {currentWood}");
    }

    public void AddGold(int amount)
    {
        currentGold += amount;
        Debug.Log($"[Kho] +{amount} Vàng. Tổng Vàng: {currentGold}");
    }

    public bool SpendResources(int woodCost, int goldCost)
    {
        if (currentWood >= woodCost && currentGold >= goldCost)
        {
            currentWood -= woodCost;
            currentGold -= goldCost;
            return true;
        }
        return false;
    }
}