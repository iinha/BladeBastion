using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Bảng Hướng dẫn nhiều trang, dùng chung cho màn chơi và Menu.
public class GuideMenu : MonoBehaviour
{
    const string SeenKey = "guide_seen";

    [SerializeField] bool inGame = true;
    [SerializeField] GameObject panel;
    [SerializeField] GameObject[] pages;
    [SerializeField] Button[] openButtons;
    [SerializeField] GameObject hideWhileOpen;
    [SerializeField] Button prevButton;
    [SerializeField] Button nextButton;
    [SerializeField] Button closeButton;
    [SerializeField] TMP_Text nextLabel;
    [SerializeField] Image[] dots;
    [SerializeField] Color dotOn = Color.white;
    [SerializeField] Color dotOff = new Color(0.45f, 0.38f, 0.32f);

    int page;
    float timeScaleBefore = 1f;
    bool hidden;

    public bool IsOpen => panel.activeSelf;

    void Awake()
    {
        foreach (Button b in openButtons)
        {
            if (b == null) continue;
            b.onClick.AddListener(Open);
            b.AddTapSound();
        }
        prevButton.onClick.AddListener(() => Show(page - 1));
        nextButton.onClick.AddListener(() => { if (page >= pages.Length - 1) Close(); else Show(page + 1); });
        closeButton.onClick.AddListener(Close);
        foreach (Button b in new[] { prevButton, nextButton, closeButton }) b.AddTapSound();
        panel.SetActive(false);
    }

    void Start()
    {
        if (inGame && Tutorial.IsDone) OpenFirstTime();
    }

    public void OpenFirstTime()
    {
        if (PlayerPrefs.GetInt(SeenKey) == 1) return;
        Open();
    }

    public void Open()
    {
        if (IsOpen) return;
        PlayerPrefs.SetInt(SeenKey, 1);
        PlayerPrefs.Save();
        panel.transform.SetAsLastSibling();
        panel.SetActive(true);
        Show(0);
        hidden = hideWhileOpen != null && hideWhileOpen.activeSelf;
        if (hidden) hideWhileOpen.SetActive(false);
        timeScaleBefore = Time.timeScale;
        if (inGame) Time.timeScale = 0f;
    }

    public void Close()
    {
        if (!IsOpen) return;
        panel.SetActive(false);
        if (hidden) hideWhileOpen.SetActive(true);
        hidden = false;
        if (inGame) Time.timeScale = timeScaleBefore;
    }

    void Show(int index)
    {
        page = Mathf.Clamp(index, 0, pages.Length - 1);
        for (int i = 0; i < pages.Length; i++) pages[i].SetActive(i == page);

        for (int i = 0; i < dots.Length; i++) dots[i].color = i == page ? dotOn : dotOff;
        prevButton.SetUsable(page > 0);
        nextLabel.text = page == pages.Length - 1 ? "Xong" : "Tiếp";
    }
}
