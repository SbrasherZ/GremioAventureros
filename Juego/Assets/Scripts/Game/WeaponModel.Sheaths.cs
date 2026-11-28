using AdventurersGuild.Core;
using UnityEngine;
using static ProceduralMesh;

// What an equipped weapon hangs in while it is not in the hand, built from the weapon's own numbers and in the weapon's own
// frame: the fitting goes on the body at the very pose the sheathed weapon has, and stays there when the weapon is drawn.
public static partial class WeaponModel
{
    const float ScabbardWall = 0.007f;      // m of leather each side of the blade's width
    const float ScabbardMinWidth = 0.024f;  // m: the scabbard does not thin out to the point
    const float ScabbardThickness = 0.026f; // m through the flat
    const float ScabbardPastTip = 0.02f;    // m beyond the point
    const float ScabbardMouth = 0.012f;     // m under the guard where it starts
    const float LoopHalf = 0.012f;          // m: half the height of a leather loop or an iron ring
    const float LoopWall = 0.005f;          // m of leather or iron round what goes through it
    const float BackLoopSpread = 0.14f;     // m from the grip to each of the two loops that tie a shaft to the back
    const float HangStrap = 0.07f;          // m of strap from a hanging book or orb up to the belt
    public const float HangStrapLength = HangStrap;
    static readonly Color SheathLeather = new Color(0.2f, 0.12f, 0.07f);

    // Null: nothing shows for this weapon (gauntlets are worn; a bow, a shield and a crossbow are slung as they are).
    public static GameObject SheathFor(Weapon w)
    {
        Init();
        var spot = Sheath.SpotOf(w);
        if (spot == SheathSpot.Worn || w.Family is WeaponFamily.Bow or WeaponFamily.Shield or WeaponFamily.Crossbow or WeaponFamily.RepeatingCrossbow) return null;
        var root = new GameObject("Funda");
        var k = new Kit(root.transform, w);
        switch (w.Family)
        {
            case WeaponFamily.Sword: Scabbard(k, t => w.Curve * t * t, 0.015f); break;
            case WeaponFamily.Dagger: Scabbard(k, t => w.Curve * t * t, 0.01f); break;
            case WeaponFamily.Katana: Scabbard(k, t => -w.Curve * t * t, 0.007f); break;
            case WeaponFamily.Rapier: Scabbard(k, t => 0f, 0.008f); break;
            case WeaponFamily.Wand:
                // A narrow holster the rod drops into, open at the top.
                float top = w.Length - w.GripLength;
                k.Mesh("Funda", Lathe(new[] { new Vector2(w.Width * 1.2f + LoopWall, 0.014f), new Vector2(w.Width + LoopWall, top * 0.5f), new Vector2(w.Width * 0.6f + LoopWall * 0.6f, top + 0.008f), new Vector2(0, top + 0.012f) }, 10),
                    Vector3.zero, SheathLeather, 0f, twoSided: true);
                SheathLoop(k, 0.02f, w.Width * 1.2f + LoopWall, k.Trim, 0.8f);
                break;
            case WeaponFamily.Axe when spot == SheathSpot.HipRing:
                SheathRing(k, HipRingY(w), w.Width);
                break;
            case WeaponFamily.Mace when spot == SheathSpot.HipRing:
                SheathRing(k, HipRingY(w), w.Width);
                break;
            case WeaponFamily.Grimoire:
                // A strap round the book and up to the belt.
                float bottom = -w.Length * GrimoireBelow, bookTop = bottom + w.Length;
                k.Box("Correa", new Vector3(w.Width * 0.5f, (bottom + bookTop) * 0.5f, 0), new Vector3(0.022f, w.Length + 0.006f, w.HeadSize + 0.006f), SheathLeather, 0f);
                k.Box("Tirante", new Vector3(w.Width * 0.5f, bookTop + HangStrap * 0.5f, 0), new Vector3(0.018f, HangStrap, 0.004f), SheathLeather, 0f);
                k.Box("Hebilla", new Vector3(w.Width * 0.5f, bookTop + 0.004f, 0), new Vector3(0.028f, 0.012f, w.HeadSize + 0.01f), k.Trim, 0.8f);
                break;
            case WeaponFamily.Orb:
                // A band round the sphere and a strap over it up to the belt.
                var centre = new Vector3(0, w.Length + w.HeadSize * 0.8f, 0);
                k.Mesh("Aro", Lathe(new[] { new Vector2(w.HeadSize + 0.003f, -LoopHalf * 0.5f), new Vector2(w.HeadSize + 0.004f, 0), new Vector2(w.HeadSize + 0.003f, LoopHalf * 0.5f) }, 16), centre, SheathLeather, 0f, twoSided: true);
                k.Mesh("Asa", Lathe(new[] { new Vector2(w.HeadSize + 0.003f, -0.004f), new Vector2(w.HeadSize + 0.003f, 0.004f) }, 16), centre, SheathLeather, 0f, new Vector3(90, 0, 0), twoSided: true);
                k.Box("Tirante", centre + Vector3.up * (w.HeadSize + HangStrap * 0.5f), new Vector3(0.016f, HangStrap, 0.004f), SheathLeather, 0f);
                break;
            default:
                // A shaft across the back (spear, staff, long focus, great axe or mace) or through the belt (a short focus): two loops.
                var grip = GripOf(w, upright: true);
                float spread = spot == SheathSpot.Back ? BackLoopSpread : 0.03f;
                SheathLoop(k, grip.Centre.y + spread, grip.Radius + LoopWall, SheathLeather, 0f, grip.Centre.x);
                SheathLoop(k, grip.Centre.y - spread, grip.Radius + LoopWall, SheathLeather, 0f, grip.Centre.x);
                break;
        }
        return root;
    }

    // Where the ring takes a one-handed axe or mace: on the haft right under the head (model space, metres).
    public static float HipRingY(Weapon w)
    {
        float top = w.Length + HaftBottom(w);
        return w.Family == WeaponFamily.Axe ? top - w.HeadSize * 0.825f - 0.02f : top - w.HeadSize * 2.05f - 0.025f;
    }

    // A scabbard on the blade's own line: its width and curve, a little wider, blunt at the point, with a metal throat and chape.
    static void Scabbard(Kit k, System.Func<float, float> offset, float bladeThickness)
    {
        var w = k.W;
        float length = w.Length + ScabbardPastTip - ScabbardMouth;
        float taper = w.Family is WeaponFamily.Dagger or WeaponFamily.Katana ? 0.25f : 0f; // these blades narrow along their length
        float Width(float t) => Mathf.Max(ScabbardMinWidth, w.Width * (1 - taper * t) + 2 * ScabbardWall) * (t > 0.94f ? Mathf.Lerp(1f, 0.55f, (t - 0.94f) / 0.06f) : 1f);
        float Offset(float t) => offset(Mathf.Clamp01((ScabbardMouth + t * length) / w.Length));
        float thick = Mathf.Max(ScabbardThickness, bladeThickness + 2 * ScabbardWall);
        var at = new Vector3(0, ScabbardMouth, 0);
        k.Mesh("Vaina", Blade(length, Width, Offset, thick), at, SheathLeather, 0f);
        k.Box("Brocal", at + new Vector3(Offset(0.03f), 0.016f, 0), new Vector3(Width(0) + 0.006f, 0.032f, thick * 0.8f), k.Trim, 0.8f);
        k.Box("Contera", at + new Vector3(Offset(0.95f), length * 0.95f, 0), new Vector3(Width(0.95f) + 0.004f, length * 0.1f, thick * 0.55f), k.Trim, 0.8f);
    }

    static void SheathLoop(Kit k, float y, float radius, Color color, float metallic, float x = 0f) =>
        k.Mesh("Presilla", Lathe(new[] { new Vector2(radius, -LoopHalf), new Vector2(radius + 0.002f, 0), new Vector2(radius, LoopHalf) }, 10), new Vector3(x, y, 0), color, metallic, twoSided: true);

    // An iron ring on a leather tab: the haft goes through, the head rests on it.
    static void SheathRing(Kit k, float y, float haftRadius)
    {
        float r = haftRadius * 1.5f + LoopWall;
        k.Mesh("Aro", Lathe(new[] { new Vector2(r, -0.004f), new Vector2(r + 0.005f, 0), new Vector2(r, 0.004f), new Vector2(r - 0.004f, 0), new Vector2(r, -0.004f) }, 14), new Vector3(0, y, 0), k.Trim, 0.85f);
        k.Box("Lengüeta", new Vector3(0, y + 0.03f, -r), new Vector3(0.03f, 0.07f, 0.005f), SheathLeather, 0f);
    }
}
