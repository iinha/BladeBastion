using UnityEngine;
using System.Collections.Generic;

public class TownHall : MonoBehaviour
{
    public static readonly List<TownHall> ActiveTownHalls = new List<TownHall>();
    public Transform spawnPoint;

    void OnEnable() => ActiveTownHalls.Add(this);
    void OnDisable() => ActiveTownHalls.Remove(this);

    public static TownHall Nearest(Vector2 position)
    {
        TownHall nearest = null;
        float minSqrDist = Mathf.Infinity;
        foreach (TownHall hall in ActiveTownHalls)
        {
            float sqrDist = ((Vector2)hall.transform.position - position).sqrMagnitude;
            if (sqrDist < minSqrDist)
            {
                minSqrDist = sqrDist;
                nearest = hall;
            }
        }
        return nearest;
    }
}
