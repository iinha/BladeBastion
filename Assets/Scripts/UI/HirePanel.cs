using UnityEngine;
using TMPro;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections.Generic;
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

    [Header("Nút")]
    [SerializeField] Button axeButton;
    [SerializeField] Button pickaxeButton;
    [SerializeField] Button soldierButton;

    [Header("Viền nhà đang chọn")]
    [SerializeField] SpriteRenderer outline;

    HireBuilding current;
    readonly List<RaycastResult> uiHits = new List<RaycastResult>();
    PointerEventData pointer;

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
        // Nhà đang chọn bị địch phá thì đóng bảng.
        if (current == null && !ReferenceEquals(current, null)) Show(null);

        if (TryGetTap(out Vector2 screen)) HandleTap(screen);
    }

    // Xử lý một lần bấm theo bảng quy tắc.
    void HandleTap(Vector2 screen)
    {
        GameObject ui = UiAt(screen);
        if (ui != null)
        {
            // Trong bảng thuê: để nút tự xử lý. UI khác (joystick, kiếm, búa, HUD): đóng.
            if (!ui.transform.IsChildOf(panel.transform)) Show(null);
            return;
        }
        // Ngoài UI: trúng nhà khác thì chuyển sang nhà đó, trúng chỗ trống (null) thì đóng.
        // Trúng đúng nhà đang chọn thì không làm gì.
        HireBuilding tapped = BuildingAt(screen);
        if (tapped != current) Show(tapped);
    }

    // Lấy một lần chạm mới. Chạm thật được xét trước, chuột chỉ dùng khi thử trên máy tính.
    bool TryGetTap(out Vector2 screen)
    {
        for (int i = 0; i < Input.touchCount; i++)
        {
            Touch touch = Input.GetTouch(i);
            if (touch.phase != TouchPhase.Began) continue;
            screen = touch.position;
            return true;
        }
        if (Input.touchCount == 0 && Input.GetMouseButtonDown(0))
        {
            screen = Input.mousePosition;
            return true;
        }
        screen = default;
        return false;
    }

    // UI trên cùng tại điểm bấm, không có thì trả về null.
    GameObject UiAt(Vector2 screen)
    {
        EventSystem events = EventSystem.current;
        if (events == null) return null;
        if (pointer == null) pointer = new PointerEventData(events);
        pointer.position = screen;
        uiHits.Clear();
        events.RaycastAll(pointer, uiHits);
        foreach (RaycastResult hit in uiHits)
            if (hit.module is GraphicRaycaster) return hit.gameObject;
        return null;
    }

    // Nhà tại điểm bấm. Hai nhà đè lên nhau thì lấy nhà đứng thấp hơn (nằm phía trước).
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

    // Đặt viền trùng với hình nhà đang chọn. Không có nhà thì tắt viền.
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
        outline.sortingOrder = look.sortingOrder + 1;   // vẽ đè lên nhà; phần thân đã bị shader bỏ nên không che nhà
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
