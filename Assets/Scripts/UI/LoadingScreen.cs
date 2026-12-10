using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class LoadingScreen : MonoBehaviour
{
    [SerializeField] RectTransform fill;
    [SerializeField] RectTransform runner;
    [SerializeField] float minTime = 2f;

    public void Load(string scene) => StartCoroutine(Loading(scene));

    IEnumerator Loading(string scene)
    {
        AsyncOperation op = SceneManager.LoadSceneAsync(scene);
        op.allowSceneActivation = false;
        float time = 0f, shown = 0f;
        while (shown < 1f)
        {
            time += Time.unscaledDeltaTime;
            float ready = Mathf.Clamp01(op.progress / 0.9f);
            shown = Mathf.Min(ready, time / minTime);
            SetProgress(shown);
            yield return null;
        }
        op.allowSceneActivation = true;
    }

    void SetProgress(float value)
    {
        fill.anchorMax = new Vector2(value, 1f);
        runner.anchorMin = new Vector2(value, runner.anchorMin.y);
        runner.anchorMax = new Vector2(value, runner.anchorMax.y);
    }
}
