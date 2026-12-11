using UnityEngine;

public static class Extensions
{
    public static void FaceX(this Transform transform, float dx, float deadZone = 0.01f)
    {
        if (Mathf.Abs(dx) <= deadZone) return;
        Vector3 scale = transform.localScale;
        scale.x = Mathf.Abs(scale.x) * Mathf.Sign(dx);
        transform.localScale = scale;
    }

    public static bool NearScreen(Vector2 position)
    {
        Camera cam = Camera.main;
        if (cam == null) return false;
        Vector3 view = cam.WorldToViewportPoint(position);
        return view.x > -0.1f && view.x < 1.1f && view.y > -0.1f && view.y < 1.25f;
    }
}
