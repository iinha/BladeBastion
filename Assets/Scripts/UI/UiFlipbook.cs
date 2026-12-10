using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public class UiFlipbook : MonoBehaviour
{
    [SerializeField] Sprite[] frames;
    [SerializeField] float fps = 10f;

    Image image;

    void Awake() => image = GetComponent<Image>();

    void Update()
    {
        if (frames.Length == 0) return;
        image.sprite = frames[(int)(Time.unscaledTime * fps) % frames.Length];
    }
}
