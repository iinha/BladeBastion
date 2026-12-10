using UnityEngine;

public class LaneWalker : MonoBehaviour, IWalker
{
    public float guardRadius = 6f;
    public float arriveDistance = 0.6f;

    static Tide tide;
    EnemyCamp camp;
    Vector2 post;
    int nextPoint;

    public bool Marching { get; private set; }

    public void Init(EnemyCamp home)
    {
        camp = home;
        post = home.GuardPost + Random.insideUnitCircle * 1.5f;
        if (tide == null) tide = FindAnyObjectByType<Tide>();
        if (TryGetComponent(out CharacterBase unit)) unit.Walker = this;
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
        if (!Marching) return (post - position).sqrMagnitude > near;

        var route = camp.Route;
        while (nextPoint < route.Count && (route[nextPoint] - position).sqrMagnitude <= near) nextPoint++;
        if (nextPoint >= route.Count) return false;
        destination = route[nextPoint];
        return true;
    }

    public bool Allows(Vector2 position, Vector2 target)
    {
        if (camp == null) return true;
        if (!Marching && (target - camp.GuardPost).sqrMagnitude > guardRadius * guardRadius) return false;
        if (tide != null && tide.IsOpen) return true;
        BuildGrid grid = BuildGrid.Instance;
        return grid == null || grid.LandOf(position) == grid.LandOf(target);
    }
}
