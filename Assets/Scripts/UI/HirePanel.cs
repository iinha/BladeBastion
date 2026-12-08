using UnityEngine;
using TMPro;
using UnityEngine.UI;
using UnityEditor.Search;
public class HirePanel : MonoBehaviour
{
    [SerializeField] HealthSystem player;
    [SerializeField] float range = 1.5f;

    [Header("Các phần của bảng")]
    [SerializeField] GameObject panel;
    [SerializeField] Image icon;
    [SerializeField] TMP_Text title;
    [SerializeField] PriceTag price;
    [SerializeField] TMP_Text count;
    [SerializeField] Color roomColor = new Color(0.24f, 0.18f,0.16f);
    [SerializeField] Color fullColor = new Color(0.75f, 0.16f, 0.12f);

    [Header("Riêng cho Pawn")]
    [SerializeField] GameObject workers;
    [SerializeField] TMP_Text choppersText;
    [SerializeField] TMP_Text minersText;

    [Header("Nút")]
    [SerializeField] Button axeButton;
    [SerializeField] Button pickaxeButton;
    [SerializeField] Button soldierButton;
    HireBuilding current;

    void Start()
    {
        axeButton.onClick.AddListener(()=>UsePawnButton(TaskType.ChopWood));
        pickaxeButton.onClick.AddListener(()=>UsePawnButton(TaskType.MineGold));
        soldierButton.onClick.AddListener(()=>current.TryHire());
        ResourceManager.Instance.Changed += Refresh;
        Show(null);
    }
    void OnDestroy()
    {
        if (ResourceManager.Instance != null)
        {
            ResourceManager.Instance.Changed -= Refresh;
        }
        if (current!=null) current.Changed -= Refresh;
    }
    void Update()
    {
        HireBuilding nearest = player.IsDead ? null : FindNearest();
        if (!ReferenceEquals(nearest, current)) Show(nearest);
    }
    HireBuilding FindNearest()
    {
        HireBuilding nearest = null;
        float minDistance = range;
        foreach (HireBuilding building in HireBuilding.All)
        {
            float distance = building.DistanceTo(player.transform.position);
            if (distance>=minDistance) continue;
            minDistance = distance;
            nearest = building;
        }
        return nearest;
    }
    void Show(HireBuilding building)
    {
        if (current!=null) current.Changed -= Refresh;
        current = building;
        if (current!=null) current.Changed += Refresh;
        panel.SetActive(current!=null);
        Refresh();
    }
    void UsePawnButton(TaskType task)
    {
        if(current.HasRoom) current.TryHire(task);
        else PawnAI.MoveOne(task);
        Refresh();
    }
    void Refresh()
    {
        if (current == null) return;

        bool pawns = current.HiresPawns;
        bool switching = pawns && !current.HasRoom;
        bool canHire = current.HasRoom && ResourceManager.Instance.CanAfford(current.woodCost,current.goldCost);
        int choppers = PawnAI.CountDoing(TaskType.ChopWood);
        int miners = PawnAI.CountDoing(TaskType.MineGold);

        icon.sprite = current.icon;
        title.text = switching ? current.unitName : $"{current.unitName} x {current.unitsPerHire}";
        price.gameObject.SetActive(!switching);
        price.Show(current.woodCost, current.goldCost);
        count.text = $"{current.Alive}/{current.maxAlive}";
        count.color = current.HasRoom ? roomColor : fullColor;

        workers.SetActive(pawns);
        choppersText.text = choppers.ToString();
        minersText.text = miners.ToString();

        axeButton.gameObject.SetActive(pawns);
        pickaxeButton.gameObject.SetActive(pawns);
        soldierButton.gameObject.SetActive(!pawns);
        
        axeButton.SetUsable(switching ? miners >0 :canHire);
        pickaxeButton.SetUsable(switching ? choppers >0: canHire);
        soldierButton.SetUsable(canHire);
    }
}
