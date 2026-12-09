using System.Collections;
using System.Collections.Generic;
using UnityEngine;
public class CloudCover : MonoBehaviour
{
    [SerializeField] DayNight dayNight;
    [SerializeField] float fadeTime = 3f;
    [Tooltip("Độ đậm của mây ban đêm. 0 = tan hẳn.")]
    [SerializeField, Range(0f, 1f)] float nightAlpha = 0f;

    readonly List<SpriteRenderer> clouds = new List<SpriteRenderer>();
    readonly List<float> baseAlpha = new List<float>();
    float alpha = 1f;
    Coroutine running;

    void Awake()
    {
        foreach (Transform child in transform)
        {
            if (!child.name.StartsWith("Clouds_")) continue;
            foreach (SpriteRenderer cloud in child.GetComponentsInChildren<SpriteRenderer>(true))
            {
                clouds.Add(cloud);
                baseAlpha.Add(cloud.color.a);
            }
        }
    }

    void OnEnable() => dayNight.NightChanged += HandleNightChanged;
    void OnDisable() => dayNight.NightChanged -= HandleNightChanged;

    void HandleNightChanged(bool night)
    {
        if (running != null) StopCoroutine(running);
        running = StartCoroutine(Fade(night ? nightAlpha : 1f));
    }

    IEnumerator Fade(float target)
    {
        while (!Mathf.Approximately(alpha, target))
        {
            alpha = Mathf.MoveTowards(alpha, target, Time.deltaTime / fadeTime);
            SetAlpha(alpha);
            yield return null;
        }
    }

    void SetAlpha(float value)
    {
        for (int i = 0; i < clouds.Count; i++)
        {
            Color color = clouds[i].color;
            color.a = baseAlpha[i] * value;
            clouds[i].color = color;
            clouds[i].enabled = value > 0.001f;   
        }
    }
}
