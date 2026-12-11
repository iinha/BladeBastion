using System.Collections.Generic;
using UnityEngine;

public class EnemyDirector : MonoBehaviour
{
    [SerializeField] DayNight dayNight;
    [SerializeField] HealthSystem lancerPrefab;
    [SerializeField] HealthSystem archerPrefab;

    [Header("Giữ trại (ban ngày)")]
    public int guardsBase = 2;
    public float guardsPerDay = 1f;
    public float guardInterval = 4f;
    public int stayBase = 1;
    public float stayPerDay = 1f / 3f;

    [Header("Tốp đánh (ban đêm)")]
    public int squadBase = 2;
    public float squadPerDay = 0.5f;
    public float squadInterval = 12f;
    public float squadIntervalPerDay = 1f;
    public float squadIntervalMin = 4f;

    [Header("Sức mạnh theo ngày")]
    [Min(0f)] public float statPerDay = 0.1f;
    [Min(1)] public int zone2FromDay = 3;
    [Min(1)] public int zone3FromDay = 5;

    [Header("Archer")]
    [Range(0f, 1f)] public float archerBase = 0.3f;
    [Range(0f, 1f)] public float archerPerDay = 0.1f;
    [Range(0f, 1f)] public float archerMax = 0.5f;

    [Min(1)] public int maxAlive = 60;

    [Header("Thưởng khi giết")]
    [Min(0)] public int goldPerLancer = 2;
    [Min(0)] public int goldPerArcher = 3;

    class CampState
    {
        public readonly List<LaneWalker> guards = new List<LaneWalker>();
        public float nextGuard, nextSquad;
    }

    readonly Dictionary<EnemyCamp, CampState> states = new Dictionary<EnemyCamp, CampState>();
    int alive;

    int Grow(int start, float perDay) => start + Mathf.FloorToInt(perDay * (dayNight.Day - 1));
    int GuardCap => Grow(guardsBase, guardsPerDay);
    int StayCount => Grow(stayBase, stayPerDay);
    int SquadSize => Grow(squadBase, squadPerDay);
    float SquadDelay => Mathf.Max(squadIntervalMin, squadInterval - squadIntervalPerDay * (dayNight.Day - 1));
    float ArcherChance => Mathf.Min(archerMax, archerBase + archerPerDay * (dayNight.Day - 1));
    float StatScale => 1f + statPerDay * (dayNight.Day - 1);

    bool Attacks(EnemyCamp camp) =>
        dayNight.Day >= (camp.zone == 3 ? zone3FromDay : camp.zone == 2 ? zone2FromDay : 1);

    void OnEnable() => dayNight.NightChanged += HandleNightChanged;
    void OnDisable() => dayNight.NightChanged -= HandleNightChanged;

    void Update()
    {
        foreach (EnemyCamp camp in EnemyCamp.All)
        {
            CampState state = StateOf(camp);
            state.guards.RemoveAll(g => g == null || g.Marching);
            if (!camp.HasStanding) continue;

            if (!dayNight.IsNight)
            {
                if (Time.time < state.nextGuard || state.guards.Count >= GuardCap) continue;
                state.nextGuard = Time.time + guardInterval;
                LaneWalker guard = Spawn(camp);
                if (guard != null) state.guards.Add(guard);
            }
            else if (Attacks(camp) && Time.time >= state.nextSquad)
            {
                state.nextSquad = Time.time + SquadDelay;
                for (int i = 0; i < SquadSize; i++)
                {
                    LaneWalker soldier = Spawn(camp);
                    if (soldier != null) soldier.March();
                }
            }
        }
    }

    void HandleNightChanged(bool night)
    {
        if (!night) return;
        foreach (EnemyCamp camp in EnemyCamp.All)
        {
            CampState state = StateOf(camp);
            state.guards.RemoveAll(g => g == null);
            if (!Attacks(camp)) continue;
            for (int i = state.guards.Count - 1; i >= StayCount; i--)
            {
                state.guards[i].March();
                state.guards.RemoveAt(i);
            }
            state.nextSquad = Time.time + SquadDelay;
        }
    }

    CampState StateOf(EnemyCamp camp)
    {
        if (!states.TryGetValue(camp, out CampState state))
        {
            state = new CampState();
            states.Add(camp, state);
        }
        return state;
    }

    LaneWalker Spawn(EnemyCamp camp)
    {
        if (alive >= maxAlive) return null;
        bool archer = archerPrefab != null && Random.value < ArcherChance;
        HealthSystem prefab = archer ? archerPrefab : lancerPrefab;
        if (prefab == null) return null;

        Vector2 at = camp.GuardPost + Random.insideUnitCircle;
        HealthSystem unit = Instantiate(prefab, at, Quaternion.identity);
        Strengthen(unit);
        alive++;
        int bounty = archer ? goldPerArcher : goldPerLancer;
        unit.OnDied += () =>
        {
            alive--;
            ResourceManager.Instance.AddGold(bounty);
        };

        LaneWalker walker = unit.gameObject.AddComponent<LaneWalker>();
        walker.Init(camp);
        return walker;
    }

    void Strengthen(HealthSystem unit)
    {
        float scale = StatScale;
        if (scale <= 1f) return;
        unit.maxHealth = Mathf.RoundToInt(unit.maxHealth * scale);
        unit.ResetHealth();
        foreach (HitBox hit in unit.GetComponentsInChildren<HitBox>(true))
            hit.damage = Mathf.RoundToInt(hit.damage * scale);
        if (unit.TryGetComponent(out ArcherAI archer)) archer.damageScale = scale;
    }
}
