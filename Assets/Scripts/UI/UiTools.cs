using UnityEngine;
using UnityEngine.UI;

public static class UiTools
{
    public static void SetUsable(this Button button, bool usable)
    {
        button.interactable = usable;
        if (button.TryGetComponent(out CanvasGroup group))
        {
            group.alpha = usable ? 1f :0.4f;
        }
    }

    public static void AddTapSound(this Button button)
    {
        if (button != null) button.onClick.AddListener(() => AudioManager.Instance.PlaySound(SoundKeys.Tap));
    }
}