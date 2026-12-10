using UnityEngine;
using System;
using System.Collections.Generic;
using Random = UnityEngine.Random;

[RequireComponent (typeof(Collider2D))]
public class HireBuilding : MonoBehaviour
{
    public static readonly List <HireBuilding> All = new List<HireBuilding>();
    [Header("Hiển thị")]
    public string unitName ="Pawn";
    public Sprite icon;

    [Header ("Thuê")]
    [SerializeField] HealthSystem unitPrefab;
    [SerializeField] Transform spawnPoint;
    [Min(0)] public int woodCost = 50;
    [Min(0)] public int goldCost = 0;
    [Min(0)] public int unitsPerHire = 1;
    [Header("Giới hạn")]
    [Min(1)] public int maxAlive =6;
    [SerializeField] List <HealthSystem> startingUnits = new List<HealthSystem>();

    public event Action Changed;
    public int Alive { get; private set;}
    public bool HasRoom => Alive + unitsPerHire <= maxAlive;
    public bool HiresPawns {get; private set;}
    Collider2D body;
    SpriteRenderer look;
    public SpriteRenderer Look => look;   // HirePanel lấy hình để vẽ viền
    void Awake()
    {
        body = GetComponent<Collider2D>();
        look = GetComponent<SpriteRenderer>();
        if (unitPrefab == null)
        {
            Debug.LogError($"{name}: chưa kéo prefab lính vào unitPrefab.", this);
        }
        else
        {
            HiresPawns = unitPrefab.GetComponent<PawnAI>() != null;
            // Object trong scene có scene hợp lệ, prefab trong Assets thì không.
            if (unitPrefab.gameObject.scene.IsValid())
                Debug.LogWarning($"{name}: unitPrefab đang là lính trong scene. Con này chết thì không thuê được nữa. Hãy kéo prefab từ Assets/Prefabs vào.", this);
        }
        foreach (HealthSystem unit in startingUnits)
        {
            if (unit !=null ) Register(unit);
        }
    }
    void OnEnable()=>All.Add(this);
    void OnDisable()=>All.Remove(this);
    public float DistanceTo(Vector2 point)
    {
        return Vector2.Distance(body.ClosestPoint(point), point);
    }
    // Điểm trên bản đồ có nằm trên hình nhà không. Dùng hình chứ không dùng collider,
    // vì collider chỉ là phần chân nhà, bấm rất khó trúng.
    public bool Contains(Vector2 point)
    {
        if (look == null) return body.OverlapPoint(point);
        Bounds b = look.bounds;
        return point.x >= b.min.x && point.x <= b.max.x
            && point.y >= b.min.y && point.y <= b.max.y;
    }
    public bool TryHire(TaskType task = TaskType.None)
    {
        if (unitPrefab == null || !HasRoom) return false;
        if (!ResourceManager.Instance.SpendResources(woodCost, goldCost)) return false;
        for (int i=0; i<unitsPerHire; i++)
        {
            Vector3 offset = Random.insideUnitCircle * 0.5f;
            Vector3 position = spawnPoint.position + offset;
            int slot = HiresPawns ? -1 : FreeSlot();
            if (slot >= 0) position = SlotPosition(slot);
            HealthSystem unit = Instantiate(unitPrefab, position, Quaternion.identity);
            if(unit.TryGetComponent(out PawnAI pawn)) pawn.startTask = task;
            Register(unit, slot);
        }
        AudioManager.Instance.PlaySound("summon");
        Changed?.Invoke();
        return true;
    }
    void Register(HealthSystem unit, int slot = -1)
    {
        Alive++;
        unit.OnDied += HandleUnitDied;
        if (unit.TryGetComponent(out PawnAI _)) return;
        bool hired = slot >= 0;
        if (slot < 0) slot = FreeSlot();
        while (slots.Count <= slot) slots.Add(null);
        slots[slot] = unit;
        unit.gameObject.AddComponent<GuardPost>().Init(SlotPosition(slot), hired);
    }

    readonly List<HealthSystem> slots = new List<HealthSystem>();

    int FreeSlot()
    {
        for (int i = 0; i < slots.Count; i++)
            if (slots[i] == null || slots[i].IsDead) return i;
        return slots.Count;
    }

    public Vector2 SlotPosition(int i)
    {
        Vector2 origin = spawnPoint != null ? spawnPoint.position : transform.position;
        Vector2 forward = (origin - (Vector2)transform.position).normalized;
        if (forward == Vector2.zero) forward = Vector2.down;
        Vector2 side = new Vector2(-forward.y, forward.x);
        int row = i / 3, col = i % 3;
        float x = row % 2 == 0 ? col - 1 : col - 0.5f;
        return origin + side * x + forward * (row * 0.9f);
    }
    void HandleUnitDied()
    {
        Alive--;
        Changed?.Invoke();
    }
}