using UnityEngine;
public class HomeAlarm : MonoBehaviour
{
    [SerializeField] HealthSystem home;
    [SerializeField] RectTransform sign;
    [SerializeField] float quietTime = 5f;
    [SerializeField] float angle = 8f;
    [SerializeField] float speed = 40f;

    int lastHealth;
    float hideTime;

    void Start()
    {
        lastHealth = home.CurrentHealth;
        home.OnHealthChanged += HandleHealthChanged;
        sign.gameObject.SetActive(false);
    }

    void OnDestroy()
    {
        if (home != null) home.OnHealthChanged -= HandleHealthChanged;
    }

    void HandleHealthChanged(int current, int max)
    {
        if (current < lastHealth)
        {
            hideTime = Time.time + quietTime;
            sign.gameObject.SetActive(true);
        }
        lastHealth = current;
    }
    void Update()
    {
        if (!sign.gameObject.activeSelf) return;

        sign.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * speed) * angle);
        if (Time.time >= hideTime) sign.gameObject.SetActive(false);
    }
}
