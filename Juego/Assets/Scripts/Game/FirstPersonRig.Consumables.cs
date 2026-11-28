using AdventurersGuild.Core;
using UnityEngine;

// Drinking and eating in first person: the left hand lets go of what it holds (shield, off-hand weapon, bow: hidden meanwhile),
// brings a bottle or canteen to the mouth and tips it, or takes a loaf to the mouth bite after bite. The right hand keeps its weapon.
// One call from Animate after the hands are placed: it places the left hand again, blended in and out over ConsumableBlend seconds.
public sealed partial class FirstPersonRig
{
    const float ConsumableBlend = 0.25f; // s to raise the hand and to lower it
    const float TipFrom = 0.15f, TipOver = 0.3f; // share of the use at which the bottle starts to tip, and how long the tipping takes
    const float GulpBob = 0.006f;        // m the bottle bobs with each gulp
    const float GulpRate = 2.3f;         // gulps per second (ConsumableSound plays about this many)
    const float BiteRate = 1.2f;         // bites per second

    // Bottle upright in front of the chest, then at the mouth with its neck tipped back toward the face.
    static readonly Pose SipHold = P(-0.15f, -0.21f, 0.36f, V(0.1f, 1f, 0.1f), V(0.3f, 0, 1));
    static readonly Pose SipTip = P(-0.07f, -0.12f, 0.24f, V(0.35f, 0.45f, -0.85f), V(0.3f, 0.6f, 0.4f));
    // A loaf held below the chin, and at the mouth.
    static readonly Pose BiteHold = P(-0.13f, -0.22f, 0.33f, V(0.2f, 0.9f, -0.2f), V(0.3f, 0, 1));
    static readonly Pose BiteMouth = P(-0.06f, -0.13f, 0.22f, V(0.3f, 0.7f, -0.6f), V(0.3f, 0.3f, 0.8f));

    static readonly Color HealthGlass = new Color(0.76f, 0.14f, 0.16f), ManaGlass = new Color(0.2f, 0.4f, 0.9f), VigorGlass = new Color(0.9f, 0.68f, 0.15f),
        AntidoteGlass = new Color(0.16f, 0.62f, 0.28f), Cork = new Color(0.55f, 0.4f, 0.24f), CanteenLeather = new Color(0.36f, 0.24f, 0.14f),
        CanteenCap = new Color(0.6f, 0.6f, 0.62f), Crust = new Color(0.72f, 0.5f, 0.25f);

    Transform consumableProp;
    ConsumableKind consumablePropKind;

    void PoseConsumable(ArenaPlayer p, Pose left, Vector3 shift)
    {
        var use = p.Consumable;
        if (!use.Active)
        {
            if (consumableProp && consumableProp.gameObject.activeSelf) consumableProp.gameObject.SetActive(false);
            if (held[1] && !held[1].gameObject.activeSelf) held[1].gameObject.SetActive(true);
            return;
        }

        var def = use.Current;
        float t = use.Elapsed, total = Mathf.Max(def.UseSeconds, 1e-3f);
        Pose pose;
        if (def.IsDrink)
        {
            float tip = Ease((t / total - TipFrom) / TipOver);
            pose = Pose.Lerp(SipHold, SipTip, tip).Shifted(new Vector3(0, GulpBob * tip * Mathf.Sin(t * GulpRate * 2f * Mathf.PI), 0));
        }
        else pose = Pose.Lerp(BiteHold, BiteMouth, Mathf.Abs(Mathf.Sin(t * BiteRate * Mathf.PI)));
        float weight = Ease(t / ConsumableBlend) * Ease((total - t) / ConsumableBlend);
        Place(1, Pose.Lerp(left, Near(pose, 1), weight).Shifted(shift));

        if (held[1] && held[1].gameObject.activeSelf) held[1].gameObject.SetActive(false);
        if (!consumableProp || consumablePropKind != def.Kind)
        {
            if (consumableProp) Destroy(consumableProp.gameObject);
            consumableProp = ConsumableProp(def.Kind);
            consumablePropKind = def.Kind;
        }
        if (!consumableProp.gameObject.activeSelf) consumableProp.gameObject.SetActive(true);
        // Beside the fist rather than under it: the fist's renderers go off when the Boss's own arms show (ApplyArmsVisible).
        consumableProp.localPosition = hands[1].localPosition;
        consumableProp.localRotation = hands[1].localRotation;
    }

    // The thing in the hand, its length along +y like a weapon's grip: a corked bottle, a leather canteen or a loaf.
    Transform ConsumableProp(ConsumableKind kind)
    {
        var k = new FurnitureKit(0, null);
        switch (kind)
        {
            case ConsumableKind.Food:
                k.Ball(Furniture.Plain(Crust, 0, 0.15f), new Vector3(0, 0.05f, 0), new Vector3(0.09f, 0.14f, 0.07f));
                break;
            case ConsumableKind.Water:
                k.Ball(Furniture.Plain(CanteenLeather, 0, 0.3f), new Vector3(0, 0.03f, 0), new Vector3(0.1f, 0.13f, 0.055f));
                k.Rod(Furniture.Plain(CanteenCap, 0.6f, 0.5f), new Vector3(0, 0.09f, 0), new Vector3(0, 0.12f, 0), 0.012f);
                break;
            default:
                Color glass = kind == ConsumableKind.ManaPotion ? ManaGlass : kind == ConsumableKind.VigorPotion ? VigorGlass
                    : kind == ConsumableKind.Antidote ? AntidoteGlass : HealthGlass;
                k.Rod(Furniture.Plain(glass, 0, 0.8f), new Vector3(0, -0.02f, 0), new Vector3(0, 0.055f, 0), 0.024f);
                k.Rod(Furniture.Plain(glass, 0, 0.8f), new Vector3(0, 0.055f, 0), new Vector3(0, 0.1f, 0), 0.009f);
                k.Ball(Furniture.Plain(Cork), new Vector3(0, 0.105f, 0), new Vector3(0.02f, 0.02f, 0.02f));
                break;
        }
        var go = k.Build("Consumible");
        go.transform.SetParent(transform, false);
        NoShadows(go);
        return go.transform;
    }
}
