using UnityEngine;

public class TitlePulse : MonoBehaviour
{
    [SerializeField] float period = 1.2f;
    [SerializeField] float scale = 0.035f;
    [SerializeField] float angle = 0.6f;

    void Update()
    {
        float t = Time.unscaledTime / period * Mathf.PI * 2f;
        transform.localScale = Vector3.one * (1f + scale * Mathf.Abs(Mathf.Sin(t)));
        transform.localRotation = Quaternion.Euler(0f, 0f, -angle * Mathf.Sin(t));
    }
}
