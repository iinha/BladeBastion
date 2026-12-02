using UnityEngine;
using System.Collections.Generic;

public enum TaskType { None, ChopWood, MineGold, Build }

public class WorkPoint : MonoBehaviour
{
    public static readonly List<WorkPoint> AllWorkPoints = new List<WorkPoint>();
    public TaskType taskType;
    [HideInInspector] public ResourceNode resourceNode;
    [HideInInspector] public PawnAI assignedPawn;
    void OnEnable() => AllWorkPoints.Add(this);
    void OnDisable() => AllWorkPoints.Remove(this);

    public bool IsOccupied() => assignedPawn != null;
    public void AssignPawn(PawnAI pawn) => assignedPawn = pawn;
    public void ReleasePawn() => assignedPawn = null;
}