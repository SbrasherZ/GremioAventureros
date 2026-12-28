using UnityEngine;

// A four-pointed star of light that always faces the eye: what a blow warns with before it lands, a charged weapon's tip and
// a parry's flash (in place of the glowing balls of the first prototype: the author, 2026-12-28).
// Gold: parry it. Red: get out of the way. Small and pale: a basic blow, only blocked. On a side blow a long ray points to where
// the guard has to look (CombatRules.GuardMeets).
public sealed class CombatStar : MonoBehaviour
{
    public static readonly Color ParryGold = new Color(1f, 0.78f, 0.22f), DodgeRed = new Color(1f, 0.1f, 0.08f), Pale = new Color(0.92f, 0.95f, 1f),
        ParryBlue = new Color(0.55f, 0.82f, 1f);
    /// Seconds before the blow lands that the big star is at its brightest: raising the guard there parries (CombatTuning.ParryWindow).
    public const float PressBefore = 0.12f;
    public const float BigSize = 0.62f, SmallSize = 0.2f; // m, seen from 3 m; further away it grows, not to be lost
    const float TowardsEye = 0.22f, FadeSeconds = 0.14f;

    Transform star, ray;
    MeshRenderer starRenderer, rayRenderer;
    Transform follow;
    Vector2 side;
    float size, born, peak, steady;
    static Mesh quad;

    public static Camera Eye; // the player's (ArenaPlayer): it carries no MainCamera tag
    public bool Showing => gameObject.activeSelf;
    public Color Colour { get; private set; }

    public static CombatStar Create(Transform parent)
    {
        var s = new GameObject("Destello").AddComponent<CombatStar>();
        s.transform.SetParent(parent, false);
        s.gameObject.layer = parent ? parent.gameObject.layer : 0;
        (s.star, s.starRenderer) = s.Quad("Estrella");
        (s.ray, s.rayRenderer) = s.Quad("Rayo");
        s.gameObject.SetActive(false);
        return s;
    }

    (Transform, MeshRenderer) Quad(string name)
    {
        if (!quad)
        {
            quad = new Mesh { name = "Estrella" };
            quad.vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(0.5f, -0.5f), new Vector3(0.5f, 0.5f), new Vector3(-0.5f, 0.5f) };
            quad.uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up };
            quad.colors = new[] { Color.white, Color.white, Color.white, Color.white };
            quad.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            quad.RecalculateBounds();
        }
        var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)) { layer = gameObject.layer };
        go.transform.SetParent(transform, false);
        go.GetComponent<MeshFilter>().sharedMesh = quad;
        var r = go.GetComponent<MeshRenderer>();
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return (go.transform, r);
    }

    /// A warning on `at` that is brightest `untilPeak` seconds from now and then goes out. side: where the guard must look, on screen.
    public void Warn(Transform at, Color color, float bigness, float untilPeak, Vector2 towards = default)
    {
        Set(at, color, bigness, towards);
        born = Time.time;
        peak = Time.time + Mathf.Max(untilPeak, 0.02f);
        steady = 0f;
        gameObject.SetActive(true);
        LateUpdate();
    }

    /// Held at a point for as long as it is called (a charged weapon's tip).
    public void Hold(Vector3 at, Color color, float bigness)
    {
        Set(null, color, bigness, default);
        steady = bigness;
        transform.position = at;
        gameObject.SetActive(true);
    }

    public void Hide() => gameObject.SetActive(false);

    /// One flash that removes itself: a parry.
    public static void Burst(Vector3 at, Color color, float bigness)
    {
        var s = Create(null);
        s.transform.position = at;
        s.Warn(null, color, bigness, 0.04f);
        Destroy(s.gameObject, 0.04f + FadeSeconds + 0.1f);
    }

    void Set(Transform at, Color color, float bigness, Vector2 towards)
    {
        follow = at;
        size = bigness;
        Colour = color;
        side = towards;
        starRenderer.sharedMaterial = rayRenderer.sharedMaterial = CombatFx.StarMaterial(color);
        rayRenderer.enabled = towards != default;
    }

    void LateUpdate()
    {
        float grow, roll = 0f;
        if (steady > 0f) grow = 1f + 0.12f * Mathf.Sin(Time.unscaledTime * 22f);
        else if (Time.time < peak)
        {
            // It opens at once, so it is seen, draws in while the blow comes, and bursts at the moment to press.
            float t = Mathf.InverseLerp(born, peak, Time.time);
            grow = t < 0.75f ? Mathf.Lerp(0.95f, 0.5f, t / 0.75f) : Mathf.Lerp(0.5f, 1.45f, (t - 0.75f) / 0.25f);
            roll = Mathf.Lerp(45f, 0f, t);
        }
        else
        {
            float out_ = (Time.time - peak) / FadeSeconds;
            if (out_ >= 1f) { Hide(); return; }
            grow = 1.45f * (1f - out_) * (1f - out_);
        }
        if (follow) transform.position = follow.position;
        var eye = Eye ? Eye : Camera.main;
        if (!eye) return;
        var to = eye.transform.position - transform.position;
        float far = to.magnitude, reach = steady > 0f ? 1f : Mathf.Clamp(far / 3f, follow ? 0.8f : 0.22f, 2.4f);
        transform.rotation = eye.transform.rotation;
        float parent = transform.parent ? Mathf.Max(transform.parent.lossyScale.x, 1e-3f) : 1f;
        transform.localScale = Vector3.one * (size * reach * grow / parent);
        var ahead = steady > 0f || far < 0.6f ? Vector3.zero : Quaternion.Inverse(transform.rotation) * (to / far) * (TowardsEye / (size * reach * Mathf.Max(grow, 0.05f)));
        star.localPosition = ahead;
        star.localRotation = Quaternion.Euler(0f, 0f, roll);
        if (!rayRenderer.enabled) return;
        const float Long = 2.4f;
        ray.localPosition = ahead + (Vector3)(side * (Long * 0.32f));
        ray.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(side.y, side.x) * Mathf.Rad2Deg);
        ray.localScale = new Vector3(Long, 0.5f, 1f);
    }
}
