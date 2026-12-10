using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class Tutorial : MonoBehaviour
{
    const string DoneKey = "tutorial_done";
    public static bool IsDone => PlayerPrefs.GetInt(DoneKey) == 1;

    [SerializeField] DayNight dayNight;
    [SerializeField] PlayerController player;
    [SerializeField] BuildMenu buildMenu;
    [SerializeField] Transform monastery;
    [SerializeField] GuideMenu guide;

    [Header("Mục tiêu trên UI")]
    [SerializeField] RectTransform joystick;
    [SerializeField] RectTransform attackButton;
    [SerializeField] RectTransform hammerButton;
    [SerializeField] RectTransform callNightButton;

    [Header("Bảng hướng dẫn")]
    [SerializeField] GameObject panel;
    [SerializeField] TMP_Text text;
    [SerializeField] RectTransform arrow;
    [SerializeField] RectTransform frame;
    [SerializeField] Button nextButton;
    [SerializeField] Button skipButton;

    [Header("Mũi tên")]
    [SerializeField] float arrowGap = 10f;
    [SerializeField] float bounce = 20f;
    [SerializeField] float bounceSpeed = 6f;
    [SerializeField] float framePadding = 16f;
    [SerializeField] Vector4 monasteryTrim = new Vector4(16, 10, 16, 45);

    static readonly string[] Lines =
    {
        "Kéo cần điều khiển để di chuyển.",
        "Bấm nút kiếm để chém kẻ địch.",
        "Chạm Nhà chính, chọn rìu hoặc cuốc để thuê thợ. Thợ rìu đốn gỗ, thợ cuốc đào vàng.",
        "Đứng trên cỏ, bấm búa rồi chọn công trình để xây bằng gỗ và vàng.",
        "Ban đêm địch sẽ đột kích! Khi phe ta bị đánh ngoài màn hình, icon kiếm đỏ ở mép sẽ chỉ hướng. Đừng để bị kẹt trong lãnh thổ địch!",
        "Bấm nút tăng tốc để đến ban đêm nhanh hơn hoặc tiếp tục chờ đợi. Nhà chính sập là thua, trụ được càng nhiều ngày càng tốt!"
    };

    int step;
    Vector2 startPosition;
    int startPawns;
    bool built;
    readonly Vector3[] corners = new Vector3[4];
    SpriteRenderer monasteryLook;

    void Start()
    {
        if (PlayerPrefs.GetInt(DoneKey) == 1)
        {
            Hide();
            return;
        }
        nextButton.onClick.AddListener(Next);
        skipButton.onClick.AddListener(Finish);
        nextButton.AddTapSound();
        skipButton.AddTapSound();
        buildMenu.Placed += HandlePlaced;
        if (monastery != null) monasteryLook = monastery.GetComponentInChildren<SpriteRenderer>();
        Show(0);
    }

    void OnDestroy()
    {
        if (buildMenu != null) buildMenu.Placed -= HandlePlaced;
    }

    void Update()
    {
        if (IsStepDone()) Next();
        if (enabled) PlaceArrow();
    }

    bool IsStepDone()
    {
        switch (step)
        {
            case 0: return ((Vector2)player.transform.position - startPosition).sqrMagnitude > 4f;
            case 1: return player.CooldownLeft > 0f;
            case 2: return PawnAI.All.Count > startPawns;
            case 3: return built;
            case 5: return dayNight.IsNight;
            default: return false;
        }
    }

    void Show(int index)
    {
        step = index;
        text.text = Lines[step];
        nextButton.gameObject.SetActive(step >= 4);
        startPosition = player.transform.position;
        startPawns = PawnAI.All.Count;
        built = false;
    }

    void Next()
    {
        if (step + 1 >= Lines.Length) Finish();
        else Show(step + 1);
    }

    void HandlePlaced() => built = true;

    void PlaceArrow()
    {
        bool found = TryGetTarget(out Rect area);
        arrow.gameObject.SetActive(found);
        frame.gameObject.SetActive(found);
        if (!found) return;

        float scale = arrow.lossyScale.x;
        float wave = (Mathf.Sin(Time.unscaledTime * bounceSpeed) + 1f) * 0.5f * bounce;
        float reach = (framePadding + arrowGap + wave) * scale;
        bool fromBelow = area.center.y > Screen.height * 0.5f;
        arrow.localEulerAngles = new Vector3(0f, 0f, fromBelow ? 0f : 180f);
        arrow.position = fromBelow
            ? new Vector2(area.center.x, area.yMin - reach)
            : new Vector2(area.center.x, area.yMax + reach);

        frame.position = area.center;
        frame.sizeDelta = area.size / scale + Vector2.one * (framePadding * 2f + wave * 0.5f);
    }

    bool TryGetTarget(out Rect area)
    {
        area = default;
        RectTransform ui = UiTarget();
        if (ui != null)
        {
            if (!ui.gameObject.activeInHierarchy) return false;
            ui.GetWorldCorners(corners);
            area = Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
            return true;
        }
        if (step != 2 || monasteryLook == null || Camera.main == null) return false;
        Bounds b = monasteryLook.bounds;
        float unit = Mathf.Abs(monasteryLook.transform.lossyScale.y) / monasteryLook.sprite.pixelsPerUnit;
        Vector3 min = Camera.main.WorldToScreenPoint(b.min + new Vector3(monasteryTrim.x, monasteryTrim.y) * unit);
        Vector3 max = Camera.main.WorldToScreenPoint(b.max - new Vector3(monasteryTrim.z, monasteryTrim.w) * unit);
        area = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        return true;
    }

    RectTransform UiTarget()
    {
        switch (step)
        {
            case 0: return joystick;
            case 1: return attackButton;
            case 3: return hammerButton;
            case 5: return callNightButton;
            default: return null;
        }
    }

    void Finish()
    {
        PlayerPrefs.SetInt(DoneKey, 1);
        PlayerPrefs.Save();
        Hide();
        // Tutorial chỉ chạy một lần, nên xong là luôn mở Guide, kể cả khi đã từng mở Guide bằng nút.
        if (guide != null) guide.Open();
    }

    void Hide()
    {
        panel.SetActive(false);
        arrow.gameObject.SetActive(false);
        frame.gameObject.SetActive(false);
        enabled = false;
    }

    [ContextMenu("Reset tutorial")]
    void ResetTutorial() => ClearProgress();

#if UNITY_EDITOR
    [UnityEditor.MenuItem("Tools/Reset tutorial")]
#endif
    static void ClearProgress()
    {
        PlayerPrefs.DeleteKey(DoneKey);
        PlayerPrefs.DeleteKey("guide_seen");
        PlayerPrefs.Save();
        Debug.Log("Đã reset tutorial và Guide, lần chơi tới sẽ chạy lại từ đầu.");
    }
}
