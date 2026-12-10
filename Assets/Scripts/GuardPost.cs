using UnityEngine;

public class GuardPost : MonoBehaviour, IWalker
{
    public float guardRadius = 6f;
    public float arriveDistance = 0.4f;

    Vector2 post;
    CharacterBase unit;

    public void Init()
    {
        post = transform.position;
        unit = GetComponent<CharacterBase>();
        if (unit != null) unit.Walker = this;
    }

    public bool TryGetDestination(Vector2 position, out Vector2 destination)
    {
        destination = post;
        return (post - position).sqrMagnitude > arriveDistance * arriveDistance;
    }

    public bool Allows(Vector2 position, Vector2 target)
    {
        if ((target - post).sqrMagnitude > guardRadius * guardRadius) return false;
        BuildGrid grid = BuildGrid.Instance;
        if (grid == null || grid.LandOf(post) == grid.LandOf(target)) return true;
        float range = unit.interactRange;
        return unit is ArcherAI && (target - position).sqrMagnitude <= range * range;
    }
}
