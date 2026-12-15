using AdventurersGuild.Core;
using UnityEngine;

// A caster's orb floating over the open left palm (DECISIONES 2026-11-24): the spell comes out of it, and while a spell is
// prepared it swells and takes the colour of the spell's element, then flashes as the spell leaves. Same place as the
// grimoire (GrimoireBook): level over the hand's middle, in the body's frame.
public sealed class CasterOrb : MonoBehaviour
{
    const float Radius = 0.055f;
    const float Lift = 0.10f, Forward = 0.02f;      // m above and ahead of the fist's middle
    const float BobHeight = 0.008f, BobSpeed = 2.2f;
    const float AppearTime = 0.3f;
    const float SwellMax = 1.35f;
    const float FlashTime = 0.3f;
    const float ReturnTime = 0.6f;                  // s the orb takes to go back to its rest colour after a spell
    static readonly Color Rest = new Color(0.62f, 0.78f, 1f);

    Transform facing, shell, core;
    Material shellMaterial, coreMaterial;
    float appear, target, charge, chargeLength, flash, settle;
    Color from = Rest, tint = Rest;

    public bool IsOpen => target > 0f;

    public static CasterOrb Create(Transform hand, Transform facing, float figureScale)
    {
        var go = new GameObject("Orbe");
        go.transform.SetParent(hand, false);
        go.transform.localScale = Vector3.one / figureScale;
        var orb = go.AddComponent<CasterOrb>();
        orb.facing = facing;
        orb.Build();
        go.SetActive(false);
        return orb;
    }

    void Build()
    {
        shellMaterial = new Material(Furniture.Plain(Rest, 0f, 0.9f).Material);
        coreMaterial = new Material(Furniture.Glow(Rest, 2f).Material);
        shell = Sphere("Cristal", shellMaterial, Radius * 2f);
        core = Sphere("Nucleo", coreMaterial, Radius * 1.1f);
        Paint(Rest, 0.25f);
    }

    Transform Sphere(string name, Material m, float size)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = name;
        Object.Destroy(go.GetComponent<Collider>());
        var r = go.GetComponent<Renderer>();
        r.sharedMaterial = m;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        go.transform.SetParent(transform, false);
        go.transform.localScale = Vector3.one * size;
        return go.transform;
    }

    void OnDestroy()
    {
        if (shellMaterial != null) Destroy(shellMaterial);
        if (coreMaterial != null) Destroy(coreMaterial);
    }

    void Paint(Color c, float glow)
    {
        SetColor(shellMaterial, Color.Lerp(c, Color.white, 0.35f), c * glow * 0.6f);
        SetColor(coreMaterial, c, c * (1.2f + glow * 2.5f));
    }

    static void SetColor(Material m, Color baseColor, Color emission)
    {
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", baseColor);
        m.color = baseColor;
        m.SetColor("_EmissionColor", emission);
        m.EnableKeyword("_EMISSION");
    }

    public void SetOpen(bool on)
    {
        target = on ? 1f : 0f;
        if (on) gameObject.SetActive(true);
    }

    // Prepares a spell for `seconds`: swells and goes from the rest colour to the element's (or a healer tint override).
    public void Charge(Element element, float seconds, Color? tintOverride = null)
    {
        tint = element == Element.None ? (tintOverride ?? new Color(0.8f, 0.9f, 1f)) : CombatFx.ElementColor(element);
        chargeLength = Mathf.Max(0.05f, seconds);
        charge = chargeLength;
        settle = 0f;
    }

    // The spell leaves: a flash, then back to rest.
    public void Flash()
    {
        flash = FlashTime;
        charge = 0f;
        settle = ReturnTime;
    }

    void LateUpdate()
    {
        if (facing == null || transform.parent == null) return;
        var fwd = Vector3.ProjectOnPlane(facing.forward, Vector3.up).normalized;
        float bob = Mathf.Sin(Time.time * BobSpeed) * BobHeight;
        transform.SetPositionAndRotation(transform.parent.position + Vector3.up * (Lift + bob) + fwd * Forward, Quaternion.LookRotation(fwd, Vector3.up));
    }

    void Update()
    {
        float dt = Time.deltaTime;
        appear = Mathf.MoveTowards(appear, target, dt / AppearTime);
        if (appear <= 0f && target <= 0f) { gameObject.SetActive(false); return; }
        float scale = Mathf.SmoothStep(0f, 1f, appear);
        Color c = Rest;
        float glow = 0.25f, swell = 1f;
        if (charge > 0f)
        {
            charge -= dt;
            float u = Mathf.Clamp01(1f - charge / chargeLength);
            from = Color.Lerp(Rest, tint, Mathf.SmoothStep(0f, 1f, u));
            c = from;
            glow = 0.25f + 0.9f * u;
            swell = 1f + (SwellMax - 1f) * u;
        }
        else if (flash > 0f)
        {
            flash -= dt;
            float k = Mathf.Clamp01(flash / FlashTime);
            c = tint;
            glow = 1.15f + 1.2f * k;
            swell = SwellMax + 0.25f * k;
        }
        else if (settle > 0f)
        {
            settle -= dt;
            float k = Mathf.Clamp01(settle / ReturnTime);
            c = Color.Lerp(Rest, tint, k);
            glow = 0.25f + 0.9f * k;
            swell = 1f + (SwellMax - 1f) * k;
        }
        Paint(c, glow);
        shell.localScale = Vector3.one * (Radius * 2f * swell * scale);
        core.localScale = Vector3.one * (Radius * 1.1f * swell * scale);
    }
}
