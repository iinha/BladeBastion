using UnityEngine;
using TMPro;
using UnityEngine.UI;
public class HirePanel : MonoBehaviour
{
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
    [SerializeField] Button toWoodButton;
    [SerializeField] Button toGoldButton;

    [Header("Nút")]
    [SerializeField] Button axeButton;
    [SerializeField] Button pickaxeButton;
    [SerializeField] Button soldierButton;

    [Header("Viền nhà đang chọn")]
    [SerializeField] SpriteRenderer outline;

    HireBuilding current;

    void Start()
    {
        axeButton.onClick.AddListener(()=>UsePawnButton(TaskType.ChopWood));
        pickaxeButton.onClick.AddListener(()=>UsePawnButton(TaskType.MineGold));
        soldierButton.onClick.AddListener(()=>current.TryHire());
        if (toWoodButton != null) toWoodButton.onClick.AddListener(() => MovePawn(TaskType.ChopWood));
        if (toGoldButton != null) toGoldButton.onClick.AddListener(() => MovePawn(TaskType.MineGold));
        axeButton.AddTapSound();
        pickaxeButton.AddTapSound();
        soldierButton.AddTapSound();
        toWoodButton.AddTapSound();
        toGoldButton.AddTapSound();
        ResourceManager.Instance.Changed += Refresh;
        if (outline != null && BuildGrid.Instance != null) BuildGrid.Instance.RemoveObstacle(outline);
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
        if (current == null && !ReferenceEquals(current, null)) Show(null);
        if (Hud.InputLocked)
        {
            if (current != null) Show(null);
            return;
        }

        if (TapInput.TryGetTap(out Vector2 screen)) HandleTap(screen);
    }

    void HandleTap(Vector2 screen)
    {
        GameObject ui = TapInput.UiAt(screen);
        if (ui != null)
        {
            if (!ui.transform.IsChildOf(panel.transform)) Show(null);
            return;
        }
        HireBuilding tapped = BuildingAt(screen);
        if (tapped != current) Show(tapped);
    }

    HireBuilding BuildingAt(Vector2 screen)
    {
        Camera cam = Camera.main;
        if (cam == null) return null;
        Vector2 world = cam.ScreenToWorldPoint(screen);
        HireBuilding best = null;
        foreach (HireBuilding building in HireBuilding.All)
        {
            if (!building.Contains(world)) continue;
            if (best == null || building.transform.position.y < best.transform.position.y) best = building;
        }
        return best;
    }

    void Show(HireBuilding building)
    {
        if (current!=null) current.Changed -= Refresh;
        current = building;
        if (current!=null) current.Changed += Refresh;
        panel.SetActive(current!=null);
        ShowOutline(current);
        Refresh();
    }

    void ShowOutline(HireBuilding building)
    {
        if (outline == null) return;
        SpriteRenderer look = building != null ? building.Look : null;
        outline.gameObject.SetActive(look != null);
        if (look == null) return;

        outline.sprite = look.sprite;
        outline.transform.SetPositionAndRotation(look.transform.position, look.transform.rotation);
        outline.transform.localScale = look.transform.lossyScale;
        outline.flipX = look.flipX;
        outline.flipY = look.flipY;
        outline.sortingLayerID = look.sortingLayerID;
        outline.sortingOrder = look.sortingOrder + 1;   
    }
    void UsePawnButton(TaskType task)
    {
        if(current.HasRoom) current.TryHire(task);
        else PawnAI.MoveOne(task);
        Refresh();
    }
    void MovePawn(TaskType task)
    {
        PawnAI.MoveOne(task);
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
        if (toWoodButton != null) toWoodButton.SetUsable(miners > 0);
        if (toGoldButton != null) toGoldButton.SetUsable(choppers > 0);
    }
}
