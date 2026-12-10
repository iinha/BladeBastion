using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class SettingsMenu : MonoBehaviour
{
    [SerializeField] bool inGame = true;
    [SerializeField] Button openButton;
    [SerializeField] GameObject panel;
    [SerializeField] Button closeButton;
    [SerializeField] Button restartButton;
    [SerializeField] Button menuButton;

    [Header("Âm lượng")]
    [SerializeField] Slider musicSlider;
    [SerializeField] Slider sfxSlider;
    [SerializeField] Button musicIcon;
    [SerializeField] Button sfxIcon;
    [SerializeField] Color mutedColor = new Color(1f, 1f, 1f, 0.4f);

    float musicBefore = 1f, sfxBefore = 1f;

    void Awake()
    {
        panel.SetActive(false);
        openButton.onClick.AddListener(Open);
        closeButton.onClick.AddListener(Close);
        if (inGame)
        {
            restartButton.onClick.AddListener(() => { Close(); GameResult.Restart(); });
            menuButton.onClick.AddListener(() => { Close(); GameResult.GoToMenu(); });
            restartButton.AddTapSound();
            menuButton.AddTapSound();
        }
        foreach (Button b in new[] { openButton, closeButton, musicIcon, sfxIcon })
            b.AddTapSound();

        AudioManager audio = AudioManager.Instance;
        Setup(musicSlider, musicIcon, audio.musicVolume, audio.SetMusicVolume);
        Setup(sfxSlider, sfxIcon, audio.sfxVolume, audio.SetSfxVolume);
        musicIcon.onClick.AddListener(() => Mute(musicSlider, ref musicBefore));
        sfxIcon.onClick.AddListener(() => Mute(sfxSlider, ref sfxBefore));
        PreviewOnRelease(sfxSlider, "tap");
    }

    static void PreviewOnRelease(Slider slider, string key)
    {
        EventTrigger trigger = slider.gameObject.AddComponent<EventTrigger>();
        var up = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
        up.callback.AddListener(_ => AudioManager.Instance.PlaySound(key));
        trigger.triggers.Add(up);
    }

    void Setup(Slider slider, Button icon, float value, UnityAction<float> apply)
    {
        slider.SetValueWithoutNotify(value);
        ShowMuted(icon, value);
        slider.onValueChanged.AddListener(apply);
        slider.onValueChanged.AddListener(v => ShowMuted(icon, v));
    }

    void Mute(Slider slider, ref float before)
    {
        if (slider.value > 0f)
        {
            before = slider.value;
            slider.value = 0f;
        }
        else slider.value = before;
    }

    void ShowMuted(Button icon, float value) => icon.image.color = value > 0f ? Color.white : mutedColor;

    void OnApplicationPause(bool paused)
    {
        if (paused && inGame) Open();
    }

    void Open()
    {
        if (Time.timeScale == 0f) return;
        panel.SetActive(true);
        if (inGame) Time.timeScale = 0f;
    }

    void Close()
    {
        panel.SetActive(false);
        Time.timeScale = 1f;
        PlayerPrefs.Save();
    }
}
