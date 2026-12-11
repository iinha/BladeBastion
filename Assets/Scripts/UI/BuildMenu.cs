using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

[Serializable]
public class BuildOption
{
    public GameObject prefab;
    public Vector2Int size = new Vector2Int(2, 2);
    public int woodCost;
    public int goldCost;
    public Button button;
    public PriceTag price;
}
public class BuildMenu : MonoBehaviour
{
    enum Step { Idle, Choosing, Placing }

    [SerializeField] HealthSystem player;
    [SerializeField] BuildOption[] options;

    [Header("UI")]
    [SerializeField] Button hammerButton;
    [SerializeField] GameObject panel;
    [SerializeField] Button confirmButton;
    [SerializeField] Button cancelButton;
    [SerializeField] float buttonSpread = 72f;
    [SerializeField] float buttonDrop = 80f;

    [Header("Trong thế giới")]
    [SerializeField] SpriteRenderer area;
    [SerializeField] SpriteRenderer ghost;
    [SerializeField] GameObject dustPrefab;
    [SerializeField] float hiddenTime = 0.3f;

    readonly Color good = new Color(0.3f, 1f, 0.3f, 0.4f);
    readonly Color bad = new Color(1f, 0.2f, 0.2f, 0.4f);

    Step step;
    BuildOption chosen;
    Vector2Int corner;
    public event Action Placed;

    void Start()
    {
        if (!HasAllReferences())
        {
            if (hammerButton != null) hammerButton.gameObject.SetActive(false);
            enabled = false;
            return;
        }
        BuildGrid.Instance.RemoveObstacle(area);
        BuildGrid.Instance.RemoveObstacle(ghost);
        hammerButton.onClick.AddListener(ToggleChoosing);
        confirmButton.onClick.AddListener(Place);
        cancelButton.onClick.AddListener(() => SetStep(Step.Idle));
        foreach (BuildOption option in options)
        {
            option.button.onClick.AddListener(() => Choose(option));
            option.button.AddTapSound();
        }
        hammerButton.AddTapSound();
        confirmButton.AddTapSound();
        cancelButton.AddTapSound();
        SetStep(Step.Idle);
    }

    void Update()
    {
        if (player.IsDead && step != Step.Idle) SetStep(Step.Idle);

        if (step == Step.Choosing && TapInput.TryGetTap(out Vector2 screen))
        {
            GameObject ui = TapInput.UiAt(screen);
            bool inside = ui != null
                && (ui.transform.IsChildOf(panel.transform) || ui.transform.IsChildOf(hammerButton.transform));
            if (!inside) SetStep(Step.Idle);
        }

        if (step == Step.Placing)
        {
            MovePreview();
            return;
        }

        bool onGrass = !player.IsDead
            && BuildGrid.Instance.CanBuild(FeetCell(), Vector2Int.one);
        hammerButton.SetUsable(onGrass);
        if (!onGrass && step == Step.Choosing) SetStep(Step.Idle);

        if (step == Step.Choosing)
            foreach (BuildOption option in options)
            {
                option.button.SetUsable(CanAfford(option));
                option.price.Show(option.woodCost, option.goldCost);
            }
    }

    bool HasAllReferences()
    {
        var missing = new System.Collections.Generic.List<string>();
        if (player == null) missing.Add("player");
        if (hammerButton == null) missing.Add("hammerButton");
        if (panel == null) missing.Add("panel");
        if (confirmButton == null) missing.Add("confirmButton");
        if (cancelButton == null) missing.Add("cancelButton");
        if (area == null) missing.Add("area");
        if (ghost == null) missing.Add("ghost");
        if (dustPrefab == null) missing.Add("dustPrefab");
        if (options == null || options.Length == 0) missing.Add("options (chưa có công trình nào)");
        else
            for (int i = 0; i < options.Length; i++)
            {
                BuildOption o = options[i];
                if (o.prefab == null) missing.Add($"options[{i}].prefab");
                else if (o.prefab.GetComponent<SpriteRenderer>() == null || o.prefab.GetComponent<Collider2D>() == null)
                    missing.Add($"options[{i}].prefab cần có SpriteRenderer và Collider2D");
                if (o.button == null) missing.Add($"options[{i}].button");
                if (o.price == null) missing.Add($"options[{i}].price");
            }

        if (missing.Count == 0) return true;
        Debug.LogError($"BuildMenu tắt vì thiếu: {string.Join(", ", missing)}", this);
        return false;
    }

    void ToggleChoosing()
    {
        SetStep(step == Step.Choosing ? Step.Idle : Step.Choosing);
    }

    void Choose(BuildOption option)
    {
        chosen = option;
        ghost.sprite = option.prefab.GetComponent<SpriteRenderer>().sprite;
        area.transform.localScale = new Vector3(option.size.x, option.size.y, 1f);
        SetStep(Step.Placing);
        MovePreview();
    }
    void SetStep(Step next)
    {
        step = next;
        bool placing = step == Step.Placing;
        panel.SetActive(step == Step.Choosing);
        confirmButton.gameObject.SetActive(placing);
        cancelButton.gameObject.SetActive(placing);
        area.gameObject.SetActive(placing);
        ghost.gameObject.SetActive(placing);
        hammerButton.gameObject.SetActive(!placing);
    }

    void MovePreview()
    {
        corner = CornerBesidePlayer(chosen.size);
        bool fits = BuildGrid.Instance.CanBuild(corner, chosen.size) && !HasUnits(corner, chosen.size);
        area.transform.position = Center();
        area.color = fits ? good : bad;
        ghost.transform.position = BuildingPosition();
        confirmButton.SetUsable(fits && CanAfford(chosen));
        PlaceButtonsBelow();
    }

    void PlaceButtonsBelow()
    {
        if (Camera.main == null) return;
        Vector3 bottom = Center() + Vector3.down * (chosen.size.y * 0.5f);
        Vector2 screen = Camera.main.WorldToScreenPoint(bottom);
        float scale = cancelButton.transform.lossyScale.x;
        PutCenter(cancelButton, screen + new Vector2(-buttonSpread, -buttonDrop) * scale);
        PutCenter(confirmButton, screen + new Vector2(buttonSpread, -buttonDrop) * scale);
    }

    static void PutCenter(Button button, Vector2 screen)
    {
        var rect = (RectTransform)button.transform;
        Vector2 pivotShift = (rect.pivot - Vector2.one * 0.5f) * rect.rect.size * rect.lossyScale.x;
        rect.position = screen + pivotShift;
    }

    void Place()
    {
        if (!BuildGrid.Instance.CanBuild(corner, chosen.size) || HasUnits(corner, chosen.size)) return;
        var wallet = ResourceManager.Instance;
        if (!wallet.SpendResources(chosen.woodCost, chosen.goldCost)) return;

        Vector3 spot = BuildingPosition();
        GameObject building = Instantiate(chosen.prefab, spot, Quaternion.identity);
        SpriteRenderer look = building.GetComponent<SpriteRenderer>();
        BuildGrid.Instance.AddObstacle(look);
        BuildGrid.Instance.ClearDecor(corner, chosen.size);

        GameObject dust = Instantiate(dustPrefab, Center(), Quaternion.identity);
        Destroy(dust, 0.8f);
        StartCoroutine(Reveal(look));
        SetStep(Step.Idle);
        Placed?.Invoke();
    }
    IEnumerator Reveal(SpriteRenderer look)
    {
        look.enabled = false;
        yield return new WaitForSeconds(hiddenTime);
        if (look != null) look.enabled = true;
    }

    bool HasUnits(Vector2Int at, Vector2Int size)
    {
        Vector2 center = at + (Vector2)size * 0.5f;
        Vector2 area = (Vector2)size - Vector2.one * 0.1f;
        foreach (Collider2D hit in Physics2D.OverlapBoxAll(center, area, 0f, Layers.Units | Layers.Bodies))
            if (!hit.transform.IsChildOf(player.transform)) return true;
        return false;
    }

    bool CanAfford(BuildOption option)
    {
        return ResourceManager.Instance.CanAfford(option.woodCost, option.goldCost);
    }

    Vector2Int FeetCell()
    {
        Vector2 feet = (Vector2)player.transform.position + Vector2.down * 0.4f;
        return Vector2Int.FloorToInt(feet);
    }
    Vector2Int CornerBesidePlayer(Vector2Int size)
    {
        float x = player.transform.position.x;
        bool right = player.transform.localScale.x > 0f;
        int cornerX = right
            ? Mathf.CeilToInt(x + 0.45f)
            : Mathf.FloorToInt(x - 0.45f) - size.x;
        return new Vector2Int(cornerX, FeetCell().y);
    }

    Vector3 Center()
    {
        Vector2 half = (Vector2)chosen.size * 0.5f;
        return corner + half;
    }
    Vector3 BuildingPosition()
    {
        Vector2 offset = chosen.prefab.GetComponent<Collider2D>().offset;
        return Center() - (Vector3)offset;
    }
}
