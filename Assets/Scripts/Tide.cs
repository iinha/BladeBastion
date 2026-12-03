using System.Collections;
using UnityEngine;
using UnityEngine.Tilemaps;

// Gắn vào MapGrid. Đêm: nước rút, bãi cát hiện ra. Ngày: nước dâng, lối qua sông bị chặn.
public class Tide : MonoBehaviour
{
    [SerializeField] DayNight dayNight;
    [SerializeField] Rigidbody2D player;
    [SerializeField] float fadeTime = 3f;

    public bool IsOpen { get; private set; } // AI địch sẽ hỏi biến này trước khi qua sông

    Tilemap sand, sandFoam, block;
    Collider2D blockCollider;
    Transform shores;
    Coroutine running;

    void Awake()
    {
        // Tìm theo tên, không kéo thả: chạy lại tool thì các object con này bị tạo mới.
        sand = transform.Find("Tide/Sand").GetComponent<Tilemap>();
        sandFoam = transform.Find("Tide/SandFoam").GetComponent<Tilemap>();
        block = transform.Find("Tide/Block").GetComponent<Tilemap>();
        blockCollider = block.GetComponent<CompositeCollider2D>();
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

    // Triều rút: cát hiện xong mới cho qua.
    IEnumerator Ebb()
    {
        yield return Fade(1f);
        blockCollider.enabled = false;
        IsOpen = true;
    }

    // Triều lên: đưa Tướng ra khỏi lối qua, chặn lại, rồi nước mới phủ dần.
    IEnumerator Rise()
    {
        IsOpen = false;
        MovePlayerToShore();
        blockCollider.enabled = true;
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
        // Hỏi ô dưới chân: ở mép trên của lối qua, giữa người Tướng đã nằm ở ô nước phía trên.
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
