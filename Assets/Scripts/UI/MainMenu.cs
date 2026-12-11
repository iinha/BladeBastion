using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MainMenu : MonoBehaviour
{
    const string GameScene = "Map_Main";

    [SerializeField] GameObject menuPanel;
    [SerializeField] Button newGameButton;
    [SerializeField] Button continueButton;
    [SerializeField] TMP_Text recordText;
    [SerializeField] LoadingScreen loading;

    void Start()
    {
        Time.timeScale = 1f;
        AudioManager.Instance.ChangeBgm(SoundKeys.BgmDay);
        int best = GameResult.BestDay;
        recordText.text = best > 0 ? $"Kỷ lục: {best} ngày" : "";
        continueButton.SetUsable(false);
        newGameButton.onClick.AddListener(Play);
        continueButton.onClick.AddListener(Play);
        newGameButton.AddTapSound();
        continueButton.AddTapSound();
        loading.gameObject.SetActive(false);
    }

    void Play()
    {
        menuPanel.SetActive(false);
        loading.gameObject.SetActive(true);
        loading.Load(GameScene);
    }
}
