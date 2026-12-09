using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
public class GameResult : MonoBehaviour
{
    [SerializeField] HealthSystem home;
    [SerializeField] GameObject panel;
    [SerializeField] TMP_Text title;
    [SerializeField] TMP_Text message;
    [SerializeField] Button restartButton;
    bool ended;
    void Awake()
    {
        Time.timeScale = 1f; 
        panel.SetActive(false);
        restartButton.onClick.AddListener(Restart);
        restartButton.AddTapSound();
        home.OnDied += Lose;
    }
    void OnDestroy()
    {
        if (home != null) home.OnDied -= Lose;
    }
    public void Lose() => Show("Thất bại", "Nhà chính đã bị phá.");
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
}
