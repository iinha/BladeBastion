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
    [SerializeField] TMP_Text respawnText;

    PlayerController hero;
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
        RefreshRespawn();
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
        if (second == shownRespawn || respawnText == null) return;
        shownRespawn = second;
        respawnText.gameObject.SetActive(second > 0);
        respawnText.text = second.ToString();
    }
    void RefreshNight(bool night)
    {
        callNightButton.SetUsable(!night);
        clockFrame.sprite = night ? nightFrame : dayFrame;
        shownSecond = -1;
    }
}
