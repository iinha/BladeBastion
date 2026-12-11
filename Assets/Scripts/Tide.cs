using System.Collections;
using UnityEngine;
using UnityEngine.Tilemaps;

public class Tide : MonoBehaviour
{
    [SerializeField] DayNight dayNight;
    [SerializeField] Rigidbody2D player;
    [SerializeField] float fadeTime = 3f;

    public bool IsOpen { get; private set; }

    Tilemap sand, sandFoam, block;
    Rigidbody2D blockBody;
    Transform shores;
    Coroutine running;

    void Awake()
    {
        sand = transform.Find("Tide/Sand").GetComponent<Tilemap>();
        sandFoam = transform.Find("Tide/SandFoam").GetComponent<Tilemap>();
        block = transform.Find("Tide/Block").GetComponent<Tilemap>();
        blockBody = block.GetComponent<Rigidbody2D>();
        shores = transform.Find("Tide/Shores");
        SetAlpha(0f);
    }

    void OnEnable()
    {
        dayNight.NightChanged += HandleNightChanged;
    }

    void OnDisable()
    {
        dayNight.NightChanged -= HandleNightChanged;
    }

    void HandleNightChanged(bool night)
    {
        if (running != null) StopCoroutine(running);
        running = StartCoroutine(night ? Ebb() : Rise());
    }

    IEnumerator Ebb()
    {
        yield return Fade(1f);
        blockBody.simulated = false;
        IsOpen = true;
    }

    IEnumerator Rise()
    {
        IsOpen = false;
        MovePlayerToShore();
        blockBody.simulated = true;
        yield return Fade(0f);
    }

    IEnumerator Fade(float target)
    {
        float alpha = sand.color.a;
        while (!Mathf.Approximately(alpha, target))
        {
            alpha = Mathf.MoveTowards(alpha, target, Time.deltaTime / fadeTime);
            SetAlpha(alpha);
            yield return null;
        }
    }

    void SetAlpha(float alpha)
    {
        sand.color = sandFoam.color = new Color(1f, 1f, 1f, alpha);
    }

    void MovePlayerToShore()
    {
        Vector2 feet = player.position + Vector2.down * 0.4f;
        if (!block.HasTile(block.WorldToCell(feet))) return;

        Transform nearest = shores.GetChild(0);
        foreach (Transform shore in shores)
            if (Vector2.Distance(shore.position, player.position) < Vector2.Distance(nearest.position, player.position))
                nearest = shore;

        player.position = nearest.position;
        player.linearVelocity = Vector2.zero;
    }
}
