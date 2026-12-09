using UnityEngine;
using System.Collections.Generic;

public class TownHall : MonoBehaviour
{
    public static List<TownHall> ActiveTownHalls = new List<TownHall>();
    public Transform spawnPoint;

    void OnEnable() => ActiveTownHalls.Add(this);
    void OnDisable() => ActiveTownHalls.Remove(this);
}
