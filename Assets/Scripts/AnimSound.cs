using UnityEngine;

public class AnimSound : MonoBehaviour
{
    public void PlaySound(string key) => AudioManager.Instance.PlaySound(key);
}
