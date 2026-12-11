using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
public class GameResult : MonoBehaviour
{
    [SerializeField] HealthSystem home;
    [SerializeField] DayNight dayNight;
    const string BestKey = "BestDay";
    const string MenuScene = "Menu";
    public static int BestDay => PlayerPrefs.GetInt(BestKey, 0);
    [SerializeField] GameObject panel;
    [SerializeField] TMP_Text title;
    [SerializeField] TMP_Text message;
    [SerializeField] Button restartButton;
    [SerializeField] Button menuButton;
    [SerializeField] Image bestRibbon;
    [SerializeField] TMP_Text bestText;
    [SerializeField] GameObject recordFrame;
    [SerializeField] Sprite normalRibbon;
    [SerializeField] Sprite recordRibbon;
    [SerializeField] Color normalTextColor = Color.white;
    [SerializeField] Color recordTextColor = new Color(0.29f, 0.23f, 0.06f);
    bool ended;
    void Awake()
    {
        Time.timeScale = 1f;
        panel.SetActive(false);
        restartButton.onClick.AddListener(Restart);
        restartButton.AddTapSound();
        menuButton.onClick.AddListener(GoToMenu);
        menuButton.AddTapSound();
        home.OnDied += Lose;
    }
    void OnDestroy()
    {
        if (home != null) home.OnDied -= Lose;
    }
    public void Lose()
    {
        if (ended) return;
        int day = dayNight.Day;
        bool newRecord = day > BestDay;
        if (newRecord)
        {
            PlayerPrefs.SetInt(BestKey, day);
            PlayerPrefs.Save();
        }
        bestRibbon.sprite = newRecord ? recordRibbon : normalRibbon;
        bestText.text = newRecord ? "Kỷ lục mới!" : $"Kỷ lục {BestDay}";
        bestText.color = newRecord ? recordTextColor : normalTextColor;
        recordFrame.SetActive(newRecord);
        AudioManager.Instance.StopBgm();
        AudioManager.Instance.PlaySound(SoundKeys.Lose);
        Show("Tổng kết", $"{day} ngày");
    }
    public void Win() => Show("Chiến thắng", "Đã chiếm hết trại địch.");

    void Show(string result, string detail)
    {
        if (ended) return;
        ended = true;
        title.text = result;
        message.text = detail;
        panel.SetActive(true);
        Time.timeScale = 0f;
    }

    public static void Restart()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public static void GoToMenu()
    {
        Time.timeScale = 1f;
        AudioManager.Instance.SetNight(false);
        SceneManager.LoadScene(MenuScene);
    }
}
