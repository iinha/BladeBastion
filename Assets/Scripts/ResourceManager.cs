using System;
using UnityEngine;

public class ResourceManager : MonoBehaviour
{
    public static ResourceManager Instance { get; private set; }

    [Header("Tài nguyên Khởi điểm")]
    public int currentWood = 100;
    public int currentGold = 50;
    public event Action Changed;

    void Awake()
    {
        if (Instance != null && Instance != this) Destroy(gameObject);
        else Instance = this;
    }

    public void AddWood(int amount)
    {
        currentWood += amount;
        Changed?.Invoke();
    }

    public void AddGold(int amount)
    {
        currentGold += amount;
        Changed?.Invoke();
    }
    public bool CanAfford(int woodCost, int goldCost)
    {
        return currentWood>=woodCost && currentGold>=goldCost;
    }
    public bool SpendResources(int woodCost, int goldCost)
    {
        if (!CanAfford(woodCost,goldCost)) return false;
        currentWood -= goldCost;
        currentGold -= goldCost;
        Changed?.Invoke();
        return true;
    }
}