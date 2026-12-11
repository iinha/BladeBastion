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

    public bool Blocks(Vector2 from, Vector2 to)
    {
        if (IsOpen) return false;
        int steps = Mathf.CeilToInt(Vector2.Distance(from, to) / 0.25f);
        for (int i = 0; i <= steps; i++)
        {
            Vector2 point = Vector2.Lerp(from, to, steps == 0 ? 0f : (float)i / steps);
            if (block.HasTile(block.WorldToCell(point))) return true;
        }
        return false;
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
        MoveToShore(player);
        foreach (CharacterBase unit in FindObjectsByType<CharacterBase>(FindObjectsSortMode.None))
            if (unit.TryGetComponent(out Rigidbody2D body)) MoveToShore(body);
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

    void MoveToShore(Rigidbody2D body)
    {
        if (body == null) return;
        Vector2 feet = body.position + Vector2.down * 0.4f;
        if (!block.HasTile(block.WorldToCell(feet))) return;

        Transform nearest = shores.GetChild(0);
        foreach (Transform shore in shores)
            if (Vector2.Distance(shore.position, body.position) < Vector2.Distance(nearest.position, body.position))
                nearest = shore;

        body.position = nearest.position;
        body.linearVelocity = Vector2.zero;
    }
}
