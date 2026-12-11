using System.Collections.Generic;
using UnityEngine;

public class LaneWalker : MonoBehaviour, IWalker
{
    public static readonly List<LaneWalker> All = new List<LaneWalker>();

    public float arriveDistance = 0.6f;
    public float leaveDistance = 1.2f;

    static Tide tide;
    EnemyCamp camp;
    Vector2 post;
    int nextPoint;
    bool resting;

    public bool Marching { get; private set; }

    public CharacterBase Unit { get; private set; }

    void OnEnable() => All.Add(this);
    void OnDisable() => All.Remove(this);

    public void Init(EnemyCamp home)
    {
        camp = home;
        post = home.RandomPost();
        if (tide == null) tide = FindAnyObjectByType<Tide>();
        if (TryGetComponent(out CharacterBase unit)) { unit.Walker = this; Unit = unit; }
        transform.rotation = Quaternion.identity;
        if (TryGetComponent(out Rigidbody2D body)) body.freezeRotation = true;
    }

    public void March()
    {
        Marching = true;
        nextPoint = 1;
    }

    public bool TryGetDestination(Vector2 position, out Vector2 destination)
    {
        destination = post;
        if (camp == null) return false;
        float near = arriveDistance * arriveDistance;
        if (!Marching)
        {
            float sqr = (post - position).sqrMagnitude;
            if (resting && sqr <= leaveDistance * leaveDistance) return false;
            resting = sqr <= near;
            return !resting;
        }

        var route = camp.Route;
        while (nextPoint < route.Count && (route[nextPoint] - position).sqrMagnitude <= near) nextPoint++;
        if (nextPoint >= route.Count) return false;
        destination = route[nextPoint];
        return tide == null || !tide.Blocks(position, destination);
    }

    public bool Allows(Vector2 position, Vector2 target)
    {
        if (camp == null) return true;
        if (!Marching && !camp.InTerritory(target)) return false;
        if (tide != null && tide.IsOpen) return true;
        BuildGrid grid = BuildGrid.Instance;
        return grid == null || grid.LandOf(position) == grid.LandOf(target);
    }
}
