using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
public class Hud : MonoBehaviour
{
    [SerializeField] DayNight dayNight;
    [SerializeField] HealthSystem player;

    [Header("Các phần của HUD")]
    [SerializeField] Image healthFill;

    [Header("Máu nhà chính")]
    [SerializeField] HealthSystem home;
    [SerializeField] Image homeFill;
    [SerializeField] RectTransform homeMarker;
  
    [SerializeField] TMP_Text wood;
    [SerializeField] TMP_Text gold;
    [SerializeField] TMP_Text clock;
    [SerializeField] TMP_Text dayText;   
    [SerializeField] Button callNightButton;

    [Header("Đồng hồ")]
    [SerializeField] Image clockFrame;
    [SerializeField] Sprite dayFrame;
    [SerializeField] Sprite nightFrame;
    [SerializeField] int warnSeconds = 10;
    [SerializeField] Color dayColor = new Color(0.24f, 0.18f, 0.16f);
    [SerializeField] Color nightColor = Color.white;
    [SerializeField] Color warnColor = new Color(0.75f, 0.16f, 0.12f);

    [Header("Hồi sinh")]
    [SerializeField] Image respawnFill;

    [Header("Chỉ hướng địch đang giao tranh")]
    [SerializeField] Sprite threatBack;
    [SerializeField] Sprite threatIcon;
    [SerializeField] Sprite threatArrow;

    // Đang chờ hồi sinh: khóa mọi tương tác của người chơi.
    public static bool InputLocked { get; private set; }

    PlayerController hero;
    GameObject respawnBanner;
    TMP_Text respawnBannerText;
    int shownSecond = -1;
    int shownRespawn = -1;
    int shownWood = -1;
    int shownGold = -1;
    void Start()
    {
        callNightButton.onClick.AddListener(dayNight.CallNight);
        callNightButton.AddTapSound();
        ResourceManager.Instance.Changed += RefreshResources;
        player.OnHealthChanged += RefreshHealth;
        dayNight.NightChanged += RefreshNight;
        dayNight.DayStarted += RefreshDay;
        RefreshDay(dayNight.Day);

        RefreshResources();
        RefreshHealth(player.currentHealth, player.maxHealth);
        if (home != null)
        {
            home.OnHealthChanged += RefreshHome;
            RefreshHome(home.currentHealth, home.maxHealth);
        }
        RefreshNight(dayNight.IsNight);

        hero = player.GetComponent<PlayerController>();
        CreateRespawnBanner();
        RefreshRespawn();

        if (threatBack != null && threatIcon != null)
            ThreatPointer.Create(transform, player.transform, threatBack, threatIcon, threatArrow);
    }
    // Phủ tối nhẹ cả màn hình + chữ đếm ngược ở giữa. Nằm trên cùng HUD và chặn mọi lần chạm,
    // nên lúc chờ hồi sinh không bấm được nút nào, cũng không chạm được nhà trên map.
    void CreateRespawnBanner()
    {
        respawnBanner = new GameObject("RespawnBanner", typeof(RectTransform), typeof(Image));
        var rect = (RectTransform)respawnBanner.transform;
        rect.SetParent(transform, false);
        rect.SetAsLastSibling();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        Image dim = respawnBanner.GetComponent<Image>();
        dim.color = new Color(0f, 0f, 0f, 0.35f);
        dim.raycastTarget = true;

        var label = new GameObject("Text", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        label.rectTransform.SetParent(rect, false);
        label.rectTransform.anchorMin = label.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        label.rectTransform.sizeDelta = new Vector2(900f, 140f);
        if (dayText != null) label.font = dayText.font;
        label.fontSize = 84;
        label.alignment = TextAlignmentOptions.Center;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.color = Color.white;
        label.outlineWidth = 0.2f;
        label.outlineColor = new Color32(40, 28, 20, 255);
        label.raycastTarget = false;
        respawnBannerText = label;
        respawnBanner.SetActive(false);
    }
        void Update()
    {
        RefreshRespawn();

        int second = Mathf.Max(0, Mathf.CeilToInt(dayNight.TimeLeft));
        if (second == shownSecond) return;

        shownSecond = second;
        clock.text = $"{second / 60}:{second % 60:00}";
        if (dayNight.IsNight) clock.color = nightColor;
        else clock.color = second <= warnSeconds ? warnColor : dayColor;
    }
    void OnDestroy()
    {
        InputLocked = false;
        if (ResourceManager.Instance != null)
        {
            ResourceManager.Instance.Changed -= RefreshResources;
        }    
        if (player!=null) player.OnHealthChanged -= RefreshHealth;
        if (home != null) home.OnHealthChanged -= RefreshHome;
        if (dayNight!=null) dayNight.NightChanged -= RefreshNight;
        if (dayNight != null) dayNight.DayStarted -= RefreshDay;
    }
    void RefreshDay(int day)
    {
        if (dayText == null) return;       
        dayText.text = $"Ngày {day}";
        if (day > 1) StartCoroutine(Pop(dayText.transform));   
    }
    void RefreshResources()
    {
        ShowAmount(wood, ResourceManager.Instance.currentWood, ref shownWood);
        ShowAmount(gold, ResourceManager.Instance.currentGold, ref shownGold);
    }
    void ShowAmount (TMP_Text label, int amount, ref int shown)
    {
        if (amount == shown) return;
        if (shown >= 0 && amount >shown) StartCoroutine (Pop(label.transform));
        shown = amount;
        label.text = amount.ToString();
    }
    IEnumerator Pop(Transform label)
    {
        const float length = 0.2f;
        for (float time = 0f; time <length; time += Time.deltaTime)
        {
            float wave = Mathf.Sin(time/length *Mathf.PI);
            label.localScale = Vector3.one*(1f+0.3f*wave);
            yield return null;
        }
        label.localScale = Vector3.one;
    }
    void RefreshHealth(int current, int max)
    {
        healthFill.fillAmount = (float) current/max;
    }
    void RefreshHome(int current, int max)
    {
        float value = (float)current / max;
        homeFill.fillAmount = value;
        homeMarker.anchorMin = new Vector2(value, homeMarker.anchorMin.y);
        homeMarker.anchorMax = new Vector2(value, homeMarker.anchorMax.y);
    }
    // Giống nút kiếm: lớp tối phủ kín Avatar lúc Tướng chết rồi quét vòng về 0.
    void RefreshRespawn()
    {
        if (hero == null || respawnFill == null) return;

        respawnFill.fillAmount = hero.RespawnLeft;

        int second = hero.RespawnSeconds;
        if (second == shownRespawn) return;
        shownRespawn = second;
        if (respawnBanner != null)
        {
            respawnBanner.SetActive(second > 0);
            InputLocked = second > 0;
            respawnBannerText.text = $"Hồi sinh sau {second}";
        }
    }
    void RefreshNight(bool night)
    {
        callNightButton.SetUsable(!night);
        clockFrame.sprite = night ? nightFrame : dayFrame;
        shownSecond = -1;
    }
}
