using UnityEngine;
using System.Collections.Generic;

public class TownHall : MonoBehaviour
{
    public static List<TownHall> ActiveTownHalls = new List<TownHall>();
    public Transform spawnPoint;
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
}