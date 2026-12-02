using UnityEngine;
using System.Collections.Generic;

public class TownHall : MonoBehaviour
{
    public static List<TownHall> ActiveTownHalls = new List<TownHall>();

    public GameObject pawnPrefab;
    public Transform spawnPoint;
    public int hireWoodCost = 50; 
    public int pawnsPerHire = 2;  
    private HealthSystem health;
    void Awake()
    {
        health = GetComponent<HealthSystem>();
    }
    void OnEnable()
    {
        ActiveTownHalls.Add(this);
        if (health!=null) health.OnDied += HandleDestroyed;
    }
    void OnDisable()
    {
        ActiveTownHalls.Remove(this);
        if (health!=null) health.OnDied -= HandleDestroyed;
    }

    private void HandleDestroyed()
    {
        Debug.Log("Căn cứ bị phá", this);
    }
    public void HirePawns()
    {
        if (ActiveTownHalls.Count > 0 && ResourceManager.Instance.SpendResources(hireWoodCost, 0))
        {
            for (int i = 0; i < pawnsPerHire; i++)
            {
                Vector3 offset = new Vector3(Random.Range(-0.5f, 0.5f), Random.Range(-0.5f, 0.5f), 0);
                Instantiate(pawnPrefab, spawnPoint.position + offset, Quaternion.identity);
            }
        }
        else
        {
            
        }
    }
}