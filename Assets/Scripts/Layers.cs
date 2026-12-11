using UnityEngine;

public static class Layers
{
    public static readonly int AllyHurt = LayerMask.NameToLayer("AllyHurt");
    public static readonly int EnemyHurt = LayerMask.NameToLayer("EnemyHurt");
    public static readonly int AllyBody = LayerMask.NameToLayer("AllyBody");
    public static readonly int EnemyBody = LayerMask.NameToLayer("EnemyBody");

    public static readonly int Units = LayerMask.GetMask("AllyHurt", "EnemyHurt");
    public static readonly int Bodies = LayerMask.GetMask("AllyBody", "EnemyBody");
    public static readonly int Allies = LayerMask.GetMask("AllyHurt", "AllyBuilding");
    public static readonly int Obstacles = LayerMask.GetMask("Default", "AllyBuilding");
    public static readonly int StandBlockers = LayerMask.GetMask("Default", "AllyBuilding", "Resource");
}
