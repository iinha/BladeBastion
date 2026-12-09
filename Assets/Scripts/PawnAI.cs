using UnityEngine;
using System.Collections.Generic;

public class PawnAI: CharacterBase
{
    public static readonly List<PawnAI> All= new List<PawnAI>();
    public TaskType startTask = TaskType.ChopWood;
    public TaskType currentTask = TaskType.None;
    private TaskType carriedType = TaskType.None;
    public int carryCapacity = 10;
    public int gatherPerHit = 2;
    public float workCooldown = 0.1f;
    private float nextWorkTime = 0f;
    private float nextSearchTime = 0f;
    private enum PawnState {Idle, MovingToWork, Working, ReturnToBase};
    private PawnState currentState = PawnState.Idle;
    private WorkPoint currentWorkPoint;
    private int currentCarriedAmount = 0;
    private HealthSystem health;
    public float reach = 0.35f;
    private float feetOffset;
    private Collider2D targetBody;
    protected override void Awake()
    {
        base.Awake();
        health = GetComponent<HealthSystem>();
        feetOffset = SortByBase.BaseOffset(GetComponent<Collider2D>());
    }
    void Start()
    {
        AssignTask(startTask);
    }
    void OnEnable() => All.Add(this);
    void OnDisable() => All.Remove(this);
    public static int CountDoing(TaskType task)
    {
        int count = 0;
        foreach (PawnAI pawn in All)
        {
            if (pawn.IsDoing(task)) count++;
        }
        return count;
    }
    public static void MoveOne(TaskType task)
    {
        foreach (PawnAI pawn in All)
        {
            if(pawn.IsDoing(task)) continue;
            pawn.AssignTask(task);
            return;
        }
    }
    bool IsDoing(TaskType task)
    {
        return currentTask == task && (health == null || !health.IsDead);
    }
    protected override void FindClosestTarget (){}
    public void AssignTask (TaskType newTask)
    {
        animator.ResetTrigger("Work");
        if (currentWorkPoint != null)
        {
            currentWorkPoint.ReleasePawn();
            currentWorkPoint = null;
        }
        currentTask = newTask;
        if (currentCarriedAmount > 0)
        {
            GoToNearestTownHall();
        }
        else
        {
            FindNearestAvailableWorkPoint();
        }
    }
    private void FindNearestAvailableWorkPoint()
    {
        if (currentWorkPoint != null) currentWorkPoint.ReleasePawn();
        currentWorkPoint = null;
        if (currentTask == TaskType.None)
        {
            currentTarget = null;
            currentState = PawnState.Idle;
            return;
        }
        WorkPoint bestPoint = null;
        float minSqrDist = Mathf.Infinity;

        foreach (WorkPoint point in WorkPoint.AllWorkPoints)
        {
            if (point.taskType != currentTask || point.IsOccupied()) continue;
            if (!InUnlockedZone(point)) continue;

            float sqrDist = ((Vector2)point.transform.position - (Vector2)transform.position).sqrMagnitude;
            if (sqrDist < minSqrDist)
            {
                minSqrDist = sqrDist;
                bestPoint = point;
            }
        }

        if (bestPoint != null)
        {
            currentWorkPoint = bestPoint;
            currentWorkPoint.AssignPawn(this);
            SetTarget(currentWorkPoint.transform);
            currentState = PawnState.MovingToWork;
        }
        else
        {
            currentTarget = null;
            currentState = PawnState.Idle;
        }
    }
    bool InUnlockedZone(WorkPoint point)
    {
        BuildGrid grid = BuildGrid.Instance;
        if (grid == null) return true;
        return grid.ZoneOf(point.transform.position) <= grid.unlockedZones;
    }
    void SetTarget(Transform target)
    {
        currentTarget = target;
        targetBody = target != null ? target.GetComponent<Collider2D>() : null;
    }
    Vector2 Feet => (Vector2)transform.position + Vector2.up * feetOffset;
    Vector2 Goal => targetBody != null && targetBody.enabled ? targetBody.ClosestPoint(Feet) : (Vector2)currentTarget.position;
    bool Arrived => (Goal - Feet).sqrMagnitude <= reach * reach;
    private void GoToNearestTownHall()
    {
        TownHall nearestBase = null;
        float minSqrDist = Mathf.Infinity;

        foreach (TownHall baseObj in TownHall.ActiveTownHalls)
        {
            float sqrDist = ((Vector2)baseObj.transform.position - (Vector2)transform.position).sqrMagnitude;
            if (sqrDist < minSqrDist)
            {
                minSqrDist = sqrDist;
                nearestBase = baseObj;
            }
        }

        if (nearestBase != null)
        {
            SetTarget(nearestBase.transform);
            currentState = PawnState.ReturnToBase;
        }
        else
        {
            currentState = PawnState.Idle;
        }
    }
    protected override void Update()
    {
        switch (currentState)
        {
            case PawnState.Idle:
                IdleAction();
                if (Time.time >= nextSearchTime)
                {
                    nextSearchTime = Time.time + 1f;
                    if (currentCarriedAmount > 0) GoToNearestTownHall();
                    else FindNearestAvailableWorkPoint();
                }
                break;
            case PawnState.MovingToWork:
                if (currentWorkPoint == null || !currentWorkPoint.isActiveAndEnabled)
                {
                    FindNearestAvailableWorkPoint();
                    return;
                }
                if (Arrived)
                {
                    rb.linearVelocity = Vector2.zero;
                    animator.SetFloat("Speed", 0);
                    currentState = PawnState.Working;
                }
                else
                {
                    MoveAction();
                }
                break;
            case PawnState.Working:
                if (Time.time < nextWorkTime) break;
                if (currentWorkPoint == null || !currentWorkPoint.isActiveAndEnabled)
                {
                    if (currentCarriedAmount > 0) {GoToNearestTownHall();}
                    else FindNearestAvailableWorkPoint();
                    return;
                }
                InteractAction();
                nextWorkTime = Time.time + workCooldown;
                break;
            case PawnState.ReturnToBase:
                if (currentTarget == null)
                {
                    GoToNearestTownHall();
                    return;
                }
                if (Arrived)
                {
                    DeliverResources();
                }
                else
                {
                    MoveAction();
                }
                break;
        }
    }
    private void DeliverResources()
    {
        if (carriedType == TaskType.ChopWood)
        {
            ResourceManager.Instance.AddWood(currentCarriedAmount);
        }
        else if (carriedType == TaskType.MineGold)
        {
            ResourceManager.Instance.AddGold(currentCarriedAmount);
        }
        currentCarriedAmount = 0;
        carriedType = TaskType.None;
        if (currentWorkPoint != null && currentWorkPoint.isActiveAndEnabled)
        {
            SetTarget(currentWorkPoint.transform);
            currentState = PawnState.MovingToWork;
        }
        else
        {
            FindNearestAvailableWorkPoint();
        }

    }
    protected override void MoveAction()
    {
        Vector2 direction = (Goal - Feet).normalized;
        rb.linearVelocity = direction * moveSpeed;
        animator.SetFloat("Speed",rb.linearVelocity.magnitude);
        if (Mathf.Abs(direction.x) > 0.01f)
        {
            Vector3 scale = transform.localScale;
            scale.x = Mathf.Abs(scale.x) * Mathf.Sign(direction.x);
            transform.localScale = scale;
        }
    }
    protected override void IdleAction()
    {
        rb.linearVelocity = Vector2.zero;
        animator.SetFloat("Speed",0);
    }
     protected override void InteractAction()
    {
        if (currentCarriedAmount >= carryCapacity)
        {            
            GoToNearestTownHall();
            return;
        }
            animator.SetTrigger("Work");
            animator.SetInteger("TaskType", (int)currentTask);

        if (currentTask == TaskType.ChopWood || currentTask == TaskType.MineGold)
        {
            ResourceNode node = currentWorkPoint.resourceNode;
            if (node != null)
            {
                int amount = Mathf.Min(gatherPerHit, carryCapacity-currentCarriedAmount);
                int harvested = node.Harvest(amount);
                if (harvested>0){
                    carriedType = currentTask;
                    currentCarriedAmount += harvested;
                }
            }
        }
    }
        void OnDestroy()
    {
        if(currentWorkPoint != null)
        {
            currentWorkPoint.ReleasePawn();
        }
    }
    private int GetLook()
    {
        bool showCarry = currentCarriedAmount > 0 && (currentState == PawnState.ReturnToBase|| currentState == PawnState.Idle);
        if (showCarry)
        {
            if (carriedType == TaskType.ChopWood) return 4;
            if (carriedType == TaskType.MineGold) return 5;
        }
        return (int) currentTask;
    }
    void LateUpdate()
    {
        animator.SetInteger("TaskType", (int)currentTask);
        animator.SetInteger("Look",GetLook());
    }
}