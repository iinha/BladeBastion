using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public class DayNight : MonoBehaviour
{
    [Header("Thời lượng (giây)")]
    [SerializeField] float dayLength = 300f;
    [SerializeField] float nightLength = 120f;

    [Header("Màu trời")]
    [SerializeField] Light2D sun;
    [SerializeField] Color dayColor = Color.white;
    [SerializeField] Color nightColor = new Color(0.35f, 0.4f, 0.7f);
    [SerializeField] float fadeTime = 3f;

    public event Action<bool> NightChanged;
    public event Action<int> DayStarted;          // báo khi sang ngày mới, kèm số ngày

    public int Day { get; private set; } = 1;     // ngày đầu tiên là ngày 1

    public bool IsNight { get; private set; }
    public float TimeLeft { get; private set; }
    float darkness; 

    void Start()
    {
        TimeLeft = dayLength;
        AudioManager.Instance.SetNight(false);
        AudioManager.Instance.ChangeBgm("inn");
    }

    void Update()
    {
        TimeLeft -= Time.deltaTime;
        bool skip = false;
#if UNITY_EDITOR
        skip = Input.GetKeyDown(KeyCode.N); // Phím test, bản build không có.
#endif
        if (TimeLeft <= 0f || skip) SetNight(!IsNight);

        float target = IsNight ? 1f : 0f;
        darkness = Mathf.MoveTowards(darkness, target, Time.deltaTime / fadeTime);
        sun.color = Color.Lerp(dayColor, nightColor, darkness);
    }
    public void CallNight()
    {
        if (!IsNight) SetNight(true);
    }

    void SetNight(bool night)
    {
        IsNight = night;
        TimeLeft = night ? nightLength : dayLength;
        if (!night) Day++;                        // hết đêm là sang ngày mới
        AudioManager.Instance.SetNight(night);
        AudioManager.Instance.ChangeBgm(night ? "war" : "inn");
        NightChanged?.Invoke(night);
        if (!night) DayStarted?.Invoke(Day);
        if (!night) HealAllies();
    }

    static void HealAllies()
    {
        int allies = LayerMask.GetMask("AllyHurt", "AllyBuilding");
        foreach (HealthSystem unit in FindObjectsByType<HealthSystem>(FindObjectsSortMode.None))
            if ((allies & (1 << unit.gameObject.layer)) != 0) unit.HealFull();
    }
}
