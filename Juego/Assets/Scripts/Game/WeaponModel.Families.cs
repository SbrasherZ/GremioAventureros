using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;
using static ProceduralMesh;

// One builder per weapon family. What each Weapon shape field means per family is listed on Weapon in Core.
public static partial class WeaponModel
{
    // ---------- Blades ----------

    // The original sword: blade, guard, grip and pommel; one rune per effect along the blade.
    static void Sword(Kit k)
    {
        var s = k.W;
        float Offset(float t) => s.Curve * t * t; // gives the saber its curve
        float Width(float t)
        {
            float tipStart = 1 - s.Tip;
            return t < tipStart ? s.Width : s.Width * (1 - (t - tipStart) / s.Tip);
        }
        k.Mesh("Filo", Blade(s.Length, Width, Offset, 0.015f), Vector3.zero, k.Metal, 0.9f);
        Hilt(k, s.HeadSize, s.HeadShape, s.GripLength, SwordGripRadius * 2, s.PommelSize, s.PommelShape);
        for (int i = 0; i < k.Runes; i++)
        {
            float t = (i + 1f) / (k.Runes + 1) * (1 - s.Tip);
            k.Rune(i, new Vector3(Offset(t), t * s.Length, 0), s.Width * 0.8f);
        }
    }

    // Guard (bar, round bar or flattened bead), grip and pommel (gem, disc or ball), as the sword always had.
    static void Hilt(Kit k, float guardWidth, int guardShape, float grip, float gripWidth, float pommel, int pommelShape)
    {
        float depth = gripWidth * 1.6f;
        if (guardShape == 1) k.Rod("Guarda", new Vector3(-guardWidth / 2, 0, 0), new Vector3(guardWidth / 2, 0, 0), depth * 0.4f, k.Trim, 0.8f);
        else k.Piece("Guarda", guardShape == 0 ? cube : sphere, Vector3.zero, Quaternion.identity, new Vector3(guardWidth, gripWidth * 1.15f, depth), k.Trim, 0.8f);
        k.Rod("Mango", Vector3.zero, new Vector3(0, -grip, 0), gripWidth / 2, LeatherColor, 0f);
        var at = new Vector3(0, -grip, 0);
        if (pommelShape == 0) k.Piece("Pomo", cube, at, Quaternion.Euler(45, 0, 45), Vector3.one * pommel, k.Trim, 0.8f);
        else if (pommelShape == 1) k.Disc("Pomo", at, Vector3.forward, pommel / 2, pommel * 0.35f, k.Trim, 0.8f);
        else k.Ball("Pomo", at, Vector3.one * pommel, k.Trim, 0.8f);
    }

    static void Dagger(Kit k)
    {
        var d = k.W;
        float Offset(float t) => d.Curve * t * t;
        float Width(float t) => t < 1 - d.Tip ? d.Width * (1 - 0.25f * t) : d.Width * (1 - 0.25f * t) * (1 - (t - (1 - d.Tip)) / d.Tip);
        k.Mesh("Filo", Blade(d.Length, Width, Offset, 0.01f), Vector3.zero, k.Metal, 0.9f);
        if (d.HeadShape == 0) k.Box("Guarda", Vector3.zero, new Vector3(d.HeadSize, 0.018f, 0.026f), k.Trim, 0.8f);
        else if (d.HeadShape == 1) k.Disc("Guarda", Vector3.zero, Vector3.up, d.HeadSize * 0.35f, 0.01f, k.Trim, 0.8f); // rondel
        else
        {
            var s = new List<Vector3>();
            for (int i = 0; i <= 10; i++)
            {
                float u = i / 10f * 2 - 1;
                s.Add(new Vector3(u * d.HeadSize / 2, 0.02f * Mathf.Sin(u * Mathf.PI), 0));
            }
            k.Mesh("Guarda", Tube(s, 0.007f, 0.004f), Vector3.zero, k.Trim, 0.8f);
        }
        k.Rod("Mango", Vector3.zero, new Vector3(0, -d.GripLength, 0), DaggerGripRadius, LeatherColor, 0f);
        for (int i = 1; i < 4; i++) k.Disc("Ligadura", new Vector3(0, -d.GripLength * i / 4, 0), Vector3.up, 0.0135f, 0.005f, DarkColor, 0f);
        var at = new Vector3(0, -d.GripLength - d.PommelSize * 0.6f, 0);
        if (d.PommelShape == 0) k.Ball("Pomo", at, Vector3.one * d.PommelSize * 1.4f, k.Trim, 0.8f);
        else if (d.PommelShape == 1) k.Mesh("Pomo", Ring(d.PommelSize, 0.005f), at + Vector3.down * d.PommelSize * 0.4f, k.Trim, 0.8f);
        else k.Disc("Pomo", at, Vector3.forward, d.PommelSize, 0.012f, k.Trim, 0.8f);
        for (int i = 0; i < k.Runes; i++)
        {
            float t = (i + 1f) / (k.Runes + 1) * (1 - d.Tip);
            k.Rune(i, new Vector3(Offset(t), t * d.Length, 0), d.Width * 0.6f);
        }
    }

    static readonly Color[] WrapColor = { new Color(0.07f, 0.07f, 0.08f), new Color(0.1f, 0.13f, 0.32f), new Color(0.5f, 0.06f, 0.08f), new Color(0.38f, 0.24f, 0.1f) };

    // Curved single blade with a short point, a round or square tsuba and the long diamond-wrapped grip.
    static void Katana(Kit k)
    {
        var w = k.W;
        float Offset(float t) => -w.Curve * t * t;
        float Width(float t) => t < 1 - w.Tip ? w.Width * (1 - 0.2f * t) : w.Width * (1 - 0.2f * t) * Mathf.Sqrt(Mathf.Max(0, 1 - (t - (1 - w.Tip)) / w.Tip));
        k.Mesh("Filo", Blade(w.Length, Width, Offset, 0.007f), Vector3.zero, k.Metal, 0.95f);
        k.Box("Habaki", new Vector3(0, 0.018f, 0), new Vector3(w.Width * 1.15f, 0.03f, 0.02f), new Color(0.85f, 0.65f, 0.25f), 0.9f);
        var tsuba = Color.Lerp(DarkColor, k.Metal, 0.35f);
        float r = w.HeadSize;
        if (w.HeadShape == 0) k.Disc("Tsuba", Vector3.zero, Vector3.up, r, 0.008f, tsuba, 0.7f);
        else if (w.HeadShape == 1) k.Box("Tsuba", Vector3.zero, new Vector3(r * 1.6f, 0.008f, r * 1.6f), tsuba, 0.7f, new Vector3(0, 45, 0));
        else for (int i = 0; i < 4; i++)
        {
            float a = Mathf.PI / 2 * i + Mathf.PI / 4;
            k.Disc("Tsuba", new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * r * 0.45f, Vector3.up, r * 0.6f, 0.008f, tsuba, 0.7f);
        }
        float g = w.GripLength;
        k.Piece("Tsuka", cylinder, new Vector3(0, -g / 2, 0), Quaternion.identity, new Vector3(0.032f, g / 2, 0.026f), new Color(0.88f, 0.86f, 0.8f), 0f);
        var wrap = WrapColor[w.Detail];
        int diamonds = Mathf.FloorToInt(g / 0.028f);
        for (int i = 0; i < diamonds; i++)
            k.Box("Ito", new Vector3(0, -0.016f - i * g / diamonds, 0), new Vector3(0.019f, 0.019f, 0.03f), wrap, 0f, new Vector3(0, 0, 45));
        k.Piece("Kashira", w.PommelShape == 0 ? cylinder : sphere, new Vector3(0, -g, 0), Quaternion.identity, new Vector3(0.036f, w.PommelSize, 0.03f), tsuba, 0.7f);
        for (int i = 0; i < k.Runes; i++)
        {
            float t = (i + 1f) / (k.Runes + 1) * 0.8f;
            k.Rune(i, new Vector3(Offset(t), t * w.Length, 0), w.Width * 0.85f);
        }
    }

    // Long thin blade, quillons and a cup, swept rings or shells, with a knuckle bow on the last two.
    static void Rapier(Kit k)
    {
        var w = k.W;
        float Width(float t) => t < 1 - w.Tip ? w.Width : w.Width * (1 - (t - (1 - w.Tip)) / w.Tip);
        k.Mesh("Filo", Blade(w.Length, Width, t => 0, 0.008f), Vector3.zero, k.Metal, 0.9f);
        float g = w.GripLength;
        k.Rod("Gavilanes", new Vector3(-w.HeadSize / 2, 0, 0), new Vector3(w.HeadSize / 2, 0, 0), 0.006f, k.Trim, 0.85f);
        k.Ball("Remate", new Vector3(-w.HeadSize / 2, 0, 0), Vector3.one * 0.018f, k.Trim, 0.85f);
        k.Ball("Remate", new Vector3(w.HeadSize / 2, 0, 0), Vector3.one * 0.018f, k.Trim, 0.85f);
        if (w.HeadShape == 0)
            k.Mesh("Taza", Lathe(new[] { new Vector2(0.07f, -0.03f), new Vector2(0.068f, -0.005f), new Vector2(0.055f, 0.02f), new Vector2(0.03f, 0.035f), new Vector2(0.004f, 0.04f) }, 16),
                Vector3.zero, k.Metal, 0.85f, twoSided: true);
        else
        {
            if (w.HeadShape == 1)
                for (int i = 0; i < w.Detail; i++)
                {
                    float y = 0.012f + 0.016f * i, r = 0.03f - 0.004f * i;
                    k.Mesh("Anillo", Ring(r, 0.0045f), new Vector3(-r * 0.9f, y, 0), k.Trim, 0.85f);
                    k.Mesh("Anillo", Ring(r, 0.0045f), new Vector3(r * 0.9f, y, 0), k.Trim, 0.85f);
                }
            else
            {
                k.Ball("Concha", new Vector3(-0.035f, 0.006f, 0), new Vector3(0.065f, 0.016f, 0.05f), k.Metal, 0.85f);
                k.Ball("Concha", new Vector3(0.035f, 0.006f, 0), new Vector3(0.065f, 0.016f, 0.05f), k.Metal, 0.85f);
            }
            var bow = new List<Vector3>();
            for (int i = 0; i <= 10; i++)
            {
                float u = i / 10f;
                bow.Add(new Vector3(w.HeadSize / 2 * (1 - u) + 0.055f * Mathf.Sin(u * Mathf.PI) * (u < 0.5f ? 0.6f : 1), -u * (g + 0.01f), 0));
            }
            k.Mesh("Guardamano", Tube(bow, 0.0055f, 0.005f), Vector3.zero, k.Trim, 0.85f);
        }
        k.Rod("Puño", Vector3.zero, new Vector3(0, -g, 0), RapierGripRadius, DarkColor, 0.3f);
        for (int i = 1; i < 6; i++) k.Disc("Alambre", new Vector3(0, -g * i / 6, 0), Vector3.up, 0.0145f, 0.004f, k.Trim, 0.8f);
        var at = new Vector3(0, -g - w.PommelSize * 0.5f, 0);
        var size = w.PommelShape == 1 ? new Vector3(w.PommelSize, w.PommelSize * 1.4f, w.PommelSize) : Vector3.one * w.PommelSize;
        k.Piece("Pomo", w.PommelShape == 2 ? cube : sphere, at, Quaternion.Euler(0, 45, w.PommelShape == 2 ? 45 : 0), size, k.Trim, 0.85f);
        for (int i = 0; i < k.Runes; i++)
        {
            float t = (i + 1f) / (k.Runes + 1) * (1 - w.Tip);
            k.Rune(i, new Vector3(0, t * w.Length, 0), Mathf.Max(w.Width, 0.022f));
        }
    }

    // ---------- Hafted weapons ----------

    // A wooden haft from bottom to top along y with a knob, a leather grip at the bottom and metal rings.
    // Butt of an axe's or a mace's haft (y 0 is where the hand used to close, as on a sword's guard).
    static float HaftBottom(Weapon w) => -Mathf.Min(w.Family == WeaponFamily.Mace ? 0.45f : 0.5f, 0.3f * w.Length);

    // ---------- Where the hand holds each weapon ----------
    // The one source for every carry of AdventurerFigure and for the first-person rig: the middle of what the hand closes on, in
    // the model's own space (metres), how thick it is there (the fingers close by it) and what kind of hold it is.
    public enum GripKind { Handle, Book, Palm }

    public readonly struct Grip
    {
        public readonly Vector3 Centre;
        public readonly float Radius;
        public readonly GripKind Kind;
        public readonly bool Stout; // a handle thick enough that the palm needs its room (a bow's): see AdventurerFigure PalmPad
        public Grip(Vector3 centre, float radius, GripKind kind = GripKind.Handle, bool stout = false) { Centre = centre; Radius = radius; Kind = kind; Stout = stout; }
    }

    public const float TwoHandSpacing = 0.13f;   // m between the two fists on a shared grip (the first-person rig's off hand)
    const float FistHalfWidth = 0.045f;          // m: half a fist along the grip; the fist's middle stays this far below a guard
    const float MinHalfGrip = 0.04f;             // m: the fist's middle is at least this far below the guard on a short grip
    const float SwordGripRadius = 0.015f, DaggerGripRadius = 0.012f, RapierGripRadius = 0.013f, KatanaGripRadius = 0.0145f;
    const float WandGripRadius = 0.0115f, OrbStemRadius = 0.016f, StrapGripRadius = 0.015f;
    const float StockGripRadius = 0.0225f;       // m: half the depth of a crossbow's stock at the trigger
    const float HaftGripSwell = 1.15f;           // the leather wrap is this much thicker than the haft (Haft, HolySymbol)

    // upright: carried like a walking staff (a great axe, a great hammer): the hand at the haft's balance, y 0, not on the leather.
    public static Grip GripOf(Weapon w, bool upright = false)
    {
        // Below a guard at y 0: the middle of the leather; with two hands, the upper fist, so that the pair is centred on it.
        float two = w.Hands == Handedness.TwoHanded ? TwoHandSpacing * 0.5f : 0f;
        float hilt = Mathf.Min(-FistHalfWidth, -Mathf.Max(MinHalfGrip, w.GripLength * 0.5f) + two);
        switch (w.Family)
        {
            case WeaponFamily.Sword: return new Grip(new Vector3(0, hilt, 0), SwordGripRadius);
            case WeaponFamily.Katana: return new Grip(new Vector3(0, hilt, 0), KatanaGripRadius);
            case WeaponFamily.Rapier: return new Grip(new Vector3(0, hilt, 0), RapierGripRadius);
            case WeaponFamily.Dagger: return new Grip(new Vector3(0, hilt, 0), DaggerGripRadius);
            case WeaponFamily.Wand: return new Grip(new Vector3(0, hilt, 0), WandGripRadius);
            case WeaponFamily.Axe:
            case WeaponFamily.Mace:
                return upright ? new Grip(Vector3.zero, w.Width)
                    : new Grip(new Vector3(0, HaftBottom(w) + HaftGripFromButt + w.GripLength * 0.5f + two, 0), w.Width * HaftGripSwell);
            case WeaponFamily.Spear: return new Grip(Vector3.zero, w.Width);
            case WeaponFamily.Staff: return new Grip(GnarledAt(StaffShaft(w), 0f), w.Width);
            case WeaponFamily.DarkFocus:
                return w.Type == WeaponType.Totem ? new Grip(GnarledAt(TotemShaft(w), 0f), w.Width) : new Grip(Vector3.zero, w.Width * 0.8f);
            case WeaponFamily.HolySymbol: return new Grip(new Vector3(0, -0.005f, 0), w.Width * HaftGripSwell); // the middle of its wrap
            case WeaponFamily.Crossbow:
            case WeaponFamily.RepeatingCrossbow: return new Grip(Vector3.zero, Mathf.Max(StockGripRadius, w.Width * 0.5f));
            case WeaponFamily.Bow: return new Grip(Vector3.up * BowLift(w), BowHandle(w), stout: true); // a long bow's grip is over its origin; the handle's own thickness
            // A book rests by its bottom edge, near the spine (the hand beside the cover's emblem), in the hooked fingers; Radius is half its thickness.
            case WeaponFamily.Grimoire: return new Grip(new Vector3(w.Width * GrimoireHoldAcross, -w.Length * GrimoireBelow, 0), w.HeadSize * 0.5f, GripKind.Book);
            case WeaponFamily.Orb: return new Grip(Vector3.zero, OrbStemRadius, GripKind.Palm);
            default: return new Grip(Vector3.zero, StrapGripRadius); // shields and gauntlets place themselves
        }
    }

    const float GrimoireBelow = 0.3f; // of a book's height hangs below its origin
    const float GrimoireHoldAcross = 0.3f; // of its width from the spine: where the hand takes its bottom edge

    // The gnarled shafts (GnarledPath) of a staff and of a totem: bottom, top, sway and phase.
    static (float bottom, float top, float sway, float phase) StaffShaft(Weapon w) => (-0.5f, w.Length - 0.5f, w.Curve, w.Detail * 1.3f + w.Length * 7);
    static (float bottom, float top, float sway, float phase) TotemShaft(Weapon w) => (-w.Length * 0.6f, w.Length * 0.4f, w.Curve + 0.008f, w.Length * 11);

    // Where a gnarled shaft's axis passes at height y (the formula of GnarledPath).
    static Vector3 GnarledAt((float bottom, float top, float sway, float phase) g, float y)
    {
        float s = Mathf.InverseLerp(g.bottom, g.top, y);
        return new Vector3(g.sway * Mathf.Sin(s * 7 + g.phase) * (0.3f + s), y, g.sway * 0.6f * Mathf.Cos(s * 5 + g.phase));
    }

    const float HaftGripFromButt = 0.04f; // the leather wrap starts this far over the butt of a haft

    static void Haft(Kit k, float bottom, float top, float radius, float grip, int rings, Color wood)
    {
        k.Mesh("Asta", Lathe(new[] { new Vector2(radius * 1.35f, bottom), new Vector2(radius * 1.4f, bottom + 0.02f), new Vector2(radius * 1.05f, bottom + 0.04f),
            new Vector2(radius, (bottom + top) / 2), new Vector2(radius * 0.92f, top) }, 10), Vector3.zero, wood, 0f);
        k.Mesh("Empuñadura", Lathe(new[] { new Vector2(radius * 1.15f, bottom + HaftGripFromButt), new Vector2(radius * 1.15f, bottom + HaftGripFromButt + grip) }, 10), Vector3.zero, LeatherColor, 0f);
        for (int i = 0; i < rings; i++)
            k.Disc("Anilla", new Vector3(0, bottom + 0.08f + grip + (top - bottom - grip - 0.25f) * (i + 1) / (rings + 1), 0), Vector3.up, radius * 1.2f, 0.014f, k.Trim, 0.8f);
    }

    // The axe blade outline (to +x, from the haft), with the edge points flagged for thinning.
    static (List<Vector2> outline, List<float> half) AxeBlade(float h, float haft, float curve, float beard, bool crescent, bool symmetric)
    {
        float d = h * (crescent ? 1.05f : 0.95f), bulge = (curve * 0.35f + (crescent ? 0.15f : 0)) * h;
        float top = crescent ? 0.75f * h : 0.5f * h, bottom = (crescent ? -0.75f * h : -0.5f * h) - (symmetric ? 0 : beard * 0.45f * h);
        var outline = new List<Vector2> { new Vector2(haft, crescent ? 0.12f * h : 0.2f * h), new Vector2((crescent ? 0.3f : 0.45f) * d, crescent ? 0.14f * h : 0.22f * h) };
        var half = new List<float> { 0.014f, 0.011f };
        for (int i = 0; i <= 8; i++)
        {
            float s = i / 8f;
            outline.Add(new Vector2(Mathf.Lerp(d, d * 0.92f, s) + bulge * Mathf.Sin(s * Mathf.PI), Mathf.Lerp(top, bottom, s)));
            half.Add(0.0025f);
        }
        outline.Add(new Vector2((crescent ? 0.3f : 0.4f) * d, (crescent ? -0.14f : -0.18f) * h + (bottom + 0.5f * h) * 0.5f));
        outline.Add(new Vector2(haft, crescent ? -0.12f * h : -0.2f * h));
        half.AddRange(new[] { 0.011f, 0.014f });
        return (outline, half);
    }

    static void Axe(Kit k)
    {
        var w = k.W;
        float bottom = HaftBottom(w), top = w.Length + bottom, h = w.HeadSize;
        Haft(k, bottom, top, w.Width, w.GripLength, w.Detail, k.Wood);
        float y = top - h * 0.55f;
        k.Box("Ojo", new Vector3(0, y, 0), new Vector3(w.Width * 3.2f, h * 0.55f, w.Width * 2.8f), k.Trim, 0.8f);
        bool crescent = w.HeadShape == 1, twin = w.HeadShape == 2;
        var (outline, half) = AxeBlade(h, w.Width * 1.4f, w.Curve, w.Tip, crescent, twin);
        k.Mesh("Hoja", Extrude(outline, half), new Vector3(0, y, 0), k.Metal, 0.85f);
        if (twin)
        {
            var mirrored = outline.ConvertAll(p => new Vector2(-p.x, p.y));
            k.Mesh("Hoja", Extrude(mirrored, half), new Vector3(0, y, 0), k.Metal, 0.85f);
        }
        else if (w.PommelShape == 1)
            k.Mesh("Pico", Lathe(new[] { new Vector2(0.016f, 0), new Vector2(0, h * 0.6f) }, 8), new Vector3(-w.Width * 1.4f, y, 0), k.Trim, 0.8f, new Vector3(0, 0, 90));
        else if (w.PommelShape == 2)
            k.Box("Martillo", new Vector3(-w.Width * 1.6f - 0.022f, y, 0), new Vector3(0.045f, h * 0.35f, 0.04f), k.Trim, 0.8f);
        k.Disc("Tapa", new Vector3(0, top + 0.004f, 0), Vector3.up, w.Width * 1.2f, 0.01f, k.Trim, 0.8f);
        int slots = twin ? (k.Runes + 1) / 2 : k.Runes;
        for (int i = 0; i < k.Runes; i++)
        {
            int slot = twin ? i / 2 : i;
            float side = twin && i % 2 == 1 ? -1 : 1;
            k.Rune(i, new Vector3(side * h * 0.5f, y + h * (0.3f - 0.6f * (slot + 0.5f) / slots), 0), Mathf.Min(0.024f, 0.45f * h / slots));
        }
    }

    static void Mace(Kit k)
    {
        var w = k.W;
        bool great = w.Length > 1f;
        float bottom = HaftBottom(w), top = w.Length + bottom, r = w.HeadSize;
        Haft(k, bottom, top - r * 0.5f, w.Width, w.GripLength, great ? 2 : 0, great ? k.Wood : Dim(k.Metal, 0.75f));
        float y = top - r;
        var center = new Vector3(0, y, 0);
        k.Disc("Collar", new Vector3(0, y - r * 1.05f, 0), Vector3.up, w.Width * 1.8f, 0.02f, k.Trim, 0.8f);
        if (w.HeadShape == 0)
        {
            k.Mesh("Nucleo", Lathe(new[] { new Vector2(w.Width * 1.5f, -r), new Vector2(r * 0.45f, -r * 0.5f), new Vector2(r * 0.5f, r * 0.3f), new Vector2(r * 0.2f, r * 0.95f), new Vector2(0, r * 1.05f) }, 10),
                center, k.Trim, 0.8f);
            int flanges = 5 + w.Detail;
            var flange = Extrude(new[] { new Vector2(0.2f * r, -0.95f * r), new Vector2(0.75f * r, -0.5f * r), new Vector2(1f * r, 0.1f * r), new Vector2(0.85f * r, 0.65f * r), new Vector2(0.25f * r, 1f * r), new Vector2(0.15f * r, 0) },
                new[] { 0.006f, 0.003f, 0.003f, 0.003f, 0.006f, 0.008f });
            for (int i = 0; i < flanges; i++) k.Mesh("Pestaña", flange, center, k.Metal, 0.85f, new Vector3(0, 360f * i / flanges + 15, 0));
        }
        else if (w.HeadShape == 1)
        {
            k.Ball("Bola", center, Vector3.one * r * 1.6f, k.Metal, 0.85f);
            var spike = Lathe(new[] { new Vector2(r * 0.17f, 0), new Vector2(0, r * 0.6f) }, 6);
            int spikes = 10 + 2 * w.Detail;
            for (int i = 0; i < spikes; i++)
            {
                // Spread over the sphere (golden-angle spiral).
                float yN = 1 - 2 * (i + 0.5f) / spikes, ring = Mathf.Sqrt(1 - yN * yN), a = i * 2.39996f;
                var dir = new Vector3(ring * Mathf.Cos(a), yN, ring * Mathf.Sin(a));
                k.Piece("Púa", spike, center + dir * r * 0.72f, Quaternion.FromToRotation(Vector3.up, dir), Vector3.one, k.Trim, 0.85f);
            }
        }
        else
        {
            float span = r * (great ? 2.8f : 2.2f), thick = r * (great ? 1.4f : 1.1f);
            bool pick = !great && w.PommelShape == 1;
            k.Box("Cabeza", center + Vector3.right * (pick ? span * 0.2f : 0), new Vector3(pick ? span * 0.6f : span, thick, thick), k.Metal, 0.85f);
            k.Box("Cara", center + Vector3.right * (pick ? span * 0.5f : span / 2), new Vector3(0.012f, thick * 1.12f, thick * 1.12f), k.Trim, 0.85f);
            if (pick) k.Mesh("Pico", Lathe(new[] { new Vector2(thick * 0.4f, 0), new Vector2(0, span * 0.6f) }, 8), center + Vector3.left * span * 0.1f, k.Trim, 0.85f, new Vector3(0, 0, 90));
            else k.Box("Cara", center + Vector3.left * span / 2, new Vector3(0.012f, thick * 1.12f, thick * 1.12f), k.Trim, 0.85f);
        }
        if (w.Tip > 0.5f && w.HeadShape != 1)
            k.Mesh("Punta", Lathe(new[] { new Vector2(r * 0.18f, 0), new Vector2(0, r * 0.9f) }, 8), center + Vector3.up * r * (w.HeadShape == 2 ? 0.5f : 0.95f), k.Trim, 0.85f);
        var butt = new Vector3(0, bottom - 0.01f, 0);
        if (w.PommelShape == 0 || w.HeadShape == 2) k.Ball("Pomo", butt, Vector3.one * w.Width * 3.2f, k.Trim, 0.8f);
        else if (w.PommelShape == 1) k.Mesh("Pomo", Lathe(new[] { new Vector2(0, -0.06f), new Vector2(w.Width * 1.4f, 0) }, 8), butt, k.Trim, 0.8f);
        else k.Mesh("Pomo", Ring(0.022f, 0.005f), butt + Vector3.down * 0.022f, k.Trim, 0.8f);
        for (int i = 0; i < k.Runes; i++)
        {
            float a = (i - (k.Runes - 1) / 2f) * 0.55f;
            float reach = w.HeadShape == 2 ? r * (great ? 0.72f : 0.57f) : r * 0.82f;
            k.Rune(i, center + new Vector3(Mathf.Sin(a) * reach, (i % 2 == 0 ? 0.15f : -0.2f) * r, -Mathf.Cos(a) * reach), r * 0.32f, new Vector3(0, -a * Mathf.Rad2Deg, 0));
        }
    }

    static void Spear(Kit k)
    {
        var w = k.W;
        float bottom = -0.55f, top = w.Length + bottom - w.HeadSize, hw = w.Curve;
        Haft(k, bottom, top, w.Width, w.GripLength, 0, k.Wood);
        k.Mesh("Cubo", Lathe(new[] { new Vector2(w.Width * 1.5f, top - 0.04f), new Vector2(w.Width * 1.35f, top + 0.04f), new Vector2(w.Width * 0.8f, top + 0.08f) }, 10), Vector3.zero, k.Trim, 0.8f);
        float headY = top + 0.07f, len = w.HeadSize;
        if (w.HeadShape == 2)
        {
            k.Mesh("Moharra", Blade(len, t => 0.035f * (1 - t * 0.85f), t => 0, 0.012f, 8), new Vector3(0, headY, 0), k.Metal, 0.85f);
            var (outline, half) = AxeBlade(0.26f, w.Width * 1.2f, 0.4f, 0, true, true);
            k.Mesh("Hacha", Extrude(outline, half), new Vector3(0, headY + 0.02f, 0), k.Metal, 0.85f);
            k.Mesh("Gancho", Extrude(new[] { new Vector2(-w.Width, 0.03f), new Vector2(-0.07f, 0.05f), new Vector2(-0.14f, 0.12f), new Vector2(-0.09f, 0.02f), new Vector2(-w.Width, -0.02f) },
                new[] { 0.01f, 0.006f, 0.002f, 0.006f, 0.01f }), new Vector3(0, headY + 0.02f, 0), k.Metal, 0.85f);
        }
        else
        {
            float Leaf(float t) => hw * (t < 0.35f ? Mathf.Sin(t / 0.35f * Mathf.PI / 2) * (1 - 0.3f * w.Tip) + 0.3f * w.Tip : 1 - (t - 0.35f) / 0.65f);
            k.Mesh("Moharra", Blade(len, Leaf, t => 0, 0.012f), new Vector3(0, headY, 0), k.Metal, 0.85f);
            if (w.HeadShape == 1)
            {
                var lug = Extrude(new[] { new Vector2(w.Width, 0), new Vector2(0.07f, -0.015f), new Vector2(w.Width, 0.035f) }, 0.006f);
                k.Mesh("Aleta", lug, new Vector3(0, top + 0.02f, 0), k.Trim, 0.8f);
                k.Mesh("Aleta", lug, new Vector3(0, top + 0.02f, 0), k.Trim, 0.8f, new Vector3(0, 180, 0));
            }
        }
        if (w.Detail == 1)
            for (int i = 0; i < 6; i++)
            {
                float a = (i - 2.5f) * 9;
                k.Box("Borla", new Vector3(Mathf.Sin(a * Mathf.Deg2Rad) * 0.06f, top - 0.09f, 0), new Vector3(0.012f, 0.12f, 0.012f), new Color(0.65f, 0.08f, 0.08f), 0f, new Vector3(0, 0, -a));
            }
        else if (w.Detail == 2)
        {
            k.Box("Langet", new Vector3(0, top - 0.2f, -w.Width), new Vector3(0.012f, 0.32f, 0.004f), k.Trim, 0.8f);
            k.Box("Langet", new Vector3(0, top - 0.2f, w.Width), new Vector3(0.012f, 0.32f, 0.004f), k.Trim, 0.8f);
        }
        var butt = new Vector3(0, bottom, 0);
        if (w.PommelShape == 0) k.Mesh("Regatón", Lathe(new[] { new Vector2(w.Width * 1.2f, -0.03f), new Vector2(w.Width * 1.5f, 0.05f) }, 10), butt, k.Trim, 0.8f);
        else k.Mesh("Regatón", Lathe(new[] { new Vector2(0, -0.1f), new Vector2(w.Width * 1.4f, 0.04f) }, 8), butt, k.Trim, 0.8f);
        for (int i = 0; i < k.Runes; i++)
            k.Rune(i, new Vector3(0, headY + len * (0.12f + 0.55f * i / Mathf.Max(1, k.Runes)), 0), Mathf.Min(hw, 0.06f) * 0.45f);
    }

    // ---------- Ranged ----------

    const float BowHandleSwell = 1.6f; // the leather handle's radius over the limb's (the middle of its lathe)
    const float MaxBowHandle = 0.018f; // m: no handle thicker than a hand closes round (at 0.03 the fingers lay open on it); a stout bow's handle is a waist
    const float BowHandleFlat = 0.36f; // of the grip's length to each side of its middle: the handle's even part, as wide as the fist
    const float BowHandleEnd = 1.15f;  // the handle's radius over the limb's where it meets the ferrules
    const float BowHandlePast = 0.01f; // m the handle runs on under each ferrule
    static float BowHandle(Weapon w) => Mathf.Min(w.Width * BowHandleSwell, MaxBowHandle);
    /// The bow's handle as it is turned: its radius at a height from the grip's middle (m).
    public static float BowHandleRadius(Weapon w, float y)
    {
        float flat = w.GripLength * BowHandleFlat, a = Mathf.Abs(y);
        return a <= flat ? BowHandle(w) : Mathf.Lerp(BowHandle(w), w.Width * BowHandleEnd, (a - flat) / (w.GripLength / 2 + BowHandlePast - flat));
    }
    static float BowLift(Weapon w) => Mathf.Max(0, w.Length / 2 - 0.6f); // keeps the lower tip above the stand

    // Limbs bow toward +x so the string closes the D on that side; recurve and reflex tips curl back.
    static void Bow(Kit k)
    {
        var w = k.W;
        float half = w.Length / 2, g = w.GripLength, depth = w.Curve * w.Length * 0.55f;
        float curl = w.HeadShape == 0 ? 0 : w.Tip * (w.HeadShape == 2 ? 2.4f : 1.4f);
        float lift = BowLift(w);
        // The string is always on +x (the archer's side; every hold counts on it): a recurve whose tips curl past the grip is
        // mirrored, or its string would lie on the target's side and the bow read as held the wrong way round.
        float side = depth - curl < 0 ? -1f : 1f;
        var limb = new List<Vector3>();
        var radius = new List<float>();
        for (int i = 0; i <= 12; i++)
        {
            float s = i / 12f, end = Mathf.Max(0, (s - 0.68f) / 0.32f);
            limb.Add(new Vector3(side * (depth * Mathf.Pow(s, 1.6f) - curl * end * end), g / 2 + s * (half - g / 2) - curl * 0.3f * end * end, 0));
            radius.Add(Mathf.Lerp(w.Width, w.Width * 0.45f, s));
        }
        var limbColor = Color.Lerp(k.Wood, DarkColor, w.HeadShape == 2 ? 0.35f : 0);
        var upper = Tube(limb, radius, 7);
        var tip = limb[limb.Count - 1];
        var up = Vector3.up * lift;
        // What moves in the draw (BowString) hangs apart from the rest: each limb about its root, the string and the arrow.
        var moving = Hang(k.Root, "Tensado", Vector3.zero);
        Vector3 root = up + Vector3.up * (g / 2), rootLow = up + Vector3.down * (g / 2);
        Transform high = Hang(moving, "Pala", root), low = Hang(moving, "Pala", rootLow);
        low.localScale = new Vector3(1, -1, 1); // mirrored: same meshes, flipped
        foreach (var limbRoot in new[] { high, low })
        {
            k.Into = limbRoot;
            k.Mesh("Pala", upper, Vector3.down * (g / 2), limbColor, 0f);
            k.Ball("Culatín", tip + Vector3.down * (g / 2), Vector3.one * w.PommelSize * 2.2f, k.Metal, 0.8f);
        }
        for (int i = 0; i < k.Runes; i++)
        {
            var p = limb[3 + (i / 2) * 2];
            k.Into = i % 2 == 0 ? high : low;
            k.Rune(i, new Vector3(p.x, p.y - g / 2, -w.Width * 0.7f), w.Width * 1.3f);
        }
        k.Into = moving;
        var runs = new[] { k.Piece("Cuerda", cylinder, Vector3.zero, Quaternion.identity, Vector3.one, StringColor, 0f), k.Piece("Cuerda", cylinder, Vector3.zero, Quaternion.identity, Vector3.one, StringColor, 0f) };
        var arrow = Hang(moving, "Flecha", Vector3.zero);
        k.Into = arrow;
        k.Rod("Astil", Vector3.zero, Vector3.up * (BowString.ArrowLength - ArrowHead), ArrowShaftRadius, WoodColor, 0f);
        k.Mesh("Punta", Lathe(new[] { new Vector2(ArrowShaftRadius * 2.2f, 0), new Vector2(0, ArrowHead) }, 6), Vector3.up * (BowString.ArrowLength - ArrowHead), k.Trim, 0.8f);
        for (int i = 0; i < 3; i++)
            k.Box("Pluma", Quaternion.Euler(0, 120 * i, 0) * new Vector3(ArrowFeather.x / 2, 0, 0) + Vector3.up * (0.03f + ArrowFeather.y / 2), ArrowFeather, FeatherColor, 0f, new Vector3(0, 120 * i, 0));
        k.Into = null;
        var tipInLimb = tip + Vector3.down * (g / 2);
        // The arrow passes over the hand, beside the grip on the archer's left.
        moving.gameObject.AddComponent<BowString>().Build(high, tipInLimb, low, tipInLimb, runs[0], runs[1], arrow,
            up + new Vector3(0, g / 2 + ArrowShaftRadius, -(w.Width * 1.15f + ArrowShaftRadius)));
        k.Mesh("Empuñadura", Lathe(new[] { new Vector2(w.Width * BowHandleEnd, -g / 2 - BowHandlePast), new Vector2(BowHandle(w), -g * BowHandleFlat), new Vector2(BowHandle(w), g * BowHandleFlat), new Vector2(w.Width * BowHandleEnd, g / 2 + BowHandlePast) }, 8),
            up, LeatherColor, 0f);
        k.Disc("Virola", up + Vector3.up * (g / 2 + 0.01f), Vector3.up, w.Width * 1.35f, 0.012f, k.Trim, 0.8f);
        k.Disc("Virola", up + Vector3.down * (g / 2 + 0.01f), Vector3.up, w.Width * 1.35f, 0.012f, k.Trim, 0.8f);
        if (w.Detail == 2) k.Ball("Gema", up + new Vector3(-w.Width * 1.5f, 0, 0), new Vector3(0.025f, 0.035f, 0.025f), k.GemColor, 0.2f, k.GemGlow);
        else if (w.Detail == 1)
            foreach (float sign in new[] { 1f, -1f })
                k.Box("Placa", up + new Vector3(-w.Width * 0.6f, sign * (g / 2 + 0.05f), 0), new Vector3(0.012f, 0.06f, w.Width * 2.2f), k.Metal, 0.8f);
    }

    const float ArrowShaftRadius = 0.004f, ArrowHead = 0.045f; // m
    static readonly Vector3 ArrowFeather = new Vector3(0.016f, 0.07f, 0.0015f); // m: out from the shaft, along it, thick
    static readonly Color FeatherColor = new Color(0.7f, 0.15f, 0.12f);

    static Transform Hang(Transform parent, string name, Vector3 at)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        t.localPosition = at;
        return t;
    }

    // Stood on its butt: the stock runs up the y axis, the prod lies across x at the top and its string pulls back to the nut.
    static void Crossbow(Kit k)
    {
        var w = k.W;
        float bottom = -0.45f, front = w.Length + bottom, span = w.HeadSize / 2, prodY = front - 0.05f;
        var stock = new List<Vector2> { new Vector2(0.025f, bottom), new Vector2(0.025f, front), new Vector2(-0.02f, front), new Vector2(-0.02f, 0.02f), new Vector2(-0.04f, -0.14f) };
        if (w.PommelShape == 1) stock.AddRange(new[] { new Vector2(-0.085f, bottom + 0.03f), new Vector2(-0.06f, bottom - 0.03f), new Vector2(-0.02f, bottom - 0.02f) });
        else stock.Add(new Vector2(-0.08f, bottom));
        // Outline x becomes depth: rotated about y, the rail side (+x) ends up facing -z, toward the viewer.
        k.Mesh("Caja", Extrude(stock, w.Width / 2), Vector3.zero, k.Wood, 0f, new Vector3(0, 90, 0));
        var prod = new List<Vector3>();
        var radius = new List<float>();
        float thick = w.Type == WeaponType.HeavyCrossbow ? 0.022f : 0.016f;
        for (int i = 0; i <= 12; i++)
        {
            float u = i / 6f - 1, a = Mathf.Abs(u), recurve = w.HeadShape == 1 ? Mathf.Pow(Mathf.Max(0, (a - 0.75f) / 0.25f), 2) * w.Curve * 0.9f : 0;
            prod.Add(new Vector3(u * span, prodY - w.Curve * u * u + recurve, -0.01f));
            radius.Add(Mathf.Lerp(thick, thick * 0.5f, a));
        }
        k.Mesh("Arco", Tube(prod, radius, 7), Vector3.zero, k.Metal, 0.8f);
        k.Box("Abrazadera", new Vector3(0, prodY, -0.01f), new Vector3(w.Width * 1.3f, 0.05f, 0.05f), k.Trim, 0.8f);
        var nut = new Vector3(0, prodY - span * 0.55f, -0.03f);
        k.Rod("Cuerda", prod[0], nut, 0.003f, StringColor, 0f);
        k.Rod("Cuerda", prod[prod.Count - 1], nut, 0.003f, StringColor, 0f);
        k.Disc("Nuez", nut, Vector3.right, 0.014f, 0.022f, DarkColor, 0.5f);
        k.Rod("Virote", nut + new Vector3(0, 0.01f, -0.006f), new Vector3(0, front + 0.06f, -0.036f), 0.0045f, WoodColor, 0f);
        k.Mesh("Punta", Lathe(new[] { new Vector2(0.008f, 0), new Vector2(0, 0.035f) }, 6), new Vector3(0, front + 0.06f, -0.036f), k.Trim, 0.8f);
        k.Box("Pluma", nut + new Vector3(0, 0.05f, -0.006f), new Vector3(0.028f, 0.045f, 0.002f), new Color(0.7f, 0.15f, 0.12f), 0f);
        k.Box("Gatillo", new Vector3(0, -0.06f, 0.05f), new Vector3(0.008f, 0.05f, 0.02f), k.Trim, 0.8f, new Vector3(-20, 0, 0));
        if (w.Detail == 0)
            k.Mesh("Estribo", Tube(new[] { new Vector3(-0.04f, front - 0.01f, -0.01f), new Vector3(-0.05f, front + 0.05f, -0.01f), new Vector3(-0.025f, front + 0.1f, -0.01f),
                new Vector3(0.025f, front + 0.1f, -0.01f), new Vector3(0.05f, front + 0.05f, -0.01f), new Vector3(0.04f, front - 0.01f, -0.01f) }, 0.006f, 0.006f, 6), Vector3.zero, k.Trim, 0.8f);
        else if (w.Detail == 2)
        {
            k.Box("Torno", new Vector3(0, bottom + 0.1f, 0.01f), new Vector3(0.1f, 0.06f, 0.07f), k.Trim, 0.8f);
            k.Rod("Manivela", new Vector3(-0.12f, bottom + 0.1f, 0.01f), new Vector3(0.12f, bottom + 0.1f, 0.01f), 0.008f, k.Trim, 0.8f);
            k.Rod("Mango", new Vector3(0.12f, bottom + 0.1f, 0.01f), new Vector3(0.12f, bottom + 0.1f, -0.06f), 0.008f, WoodColor, 0f);
        }
        for (int i = 0; i < k.Runes; i++)
        {
            float x = (i / 2 + 1) * span * 0.22f * (i % 2 == 0 ? 1 : -1);
            k.Rune(i, new Vector3(x, prodY - w.Curve * (x / span) * (x / span), -0.01f - thick), thick * 1.1f);
        }
    }

    // ---------- Foci ----------

    // A slightly gnarled shaft as a tube: Curve sways it, knots thicken it.
    static List<Vector3> GnarledPath(float bottom, float top, float sway, float phase, int points = 10)
    {
        var path = new List<Vector3>();
        for (int i = 0; i <= points; i++)
        {
            float s = i / (float)points;
            path.Add(new Vector3(sway * Mathf.Sin(s * 7 + phase) * (0.3f + s), Mathf.Lerp(bottom, top, s), sway * 0.6f * Mathf.Cos(s * 5 + phase)));
        }
        return path;
    }

    static List<float> Knotted(int count, float radius, float from, float to)
    {
        var r = new List<float>();
        for (int i = 0; i < count; i++) r.Add(radius * Mathf.Lerp(from, to, i / (count - 1f)) * (i % 3 == 1 ? 1.18f : 1));
        return r;
    }

    // A crystal: a hexagonal bipyramid, faceted.
    static Mesh Crystal(float radius, float height) =>
        Lathe(new[] { new Vector2(0, 0), new Vector2(radius, height * 0.22f), new Vector2(radius * 0.9f, height * 0.72f), new Vector2(0, height) }, 6, true);

    static void Staff(Kit k)
    {
        var w = k.W;
        var shaft = StaffShaft(w);
        float bottom = shaft.bottom, top = shaft.top, r = w.HeadSize * 1.3f;
        var path = GnarledPath(bottom, top, shaft.sway, shaft.phase);
        k.Mesh("Asta", Tube(path, Knotted(path.Count, w.Width, 1.05f, 0.9f), 8), Vector3.zero, k.Wood, 0f);
        var head = path[path.Count - 1];
        for (int i = 0; i < w.Detail; i++) k.Disc("Banda", head + Vector3.down * (0.05f + 0.045f * i), Vector3.up, w.Width * 1.2f, 0.016f, k.Trim, 0.8f);
        if (w.HeadShape == 0)
        {
            var orb = head + Vector3.up * r * 1.35f;
            k.Ball("Orbe", orb, Vector3.one * r * 2, k.GemColor, 0.3f, k.GemGlow);
            int prongs = 3 + w.Detail % 2;
            for (int p = 0; p < prongs; p++)
            {
                var turn = Quaternion.Euler(0, 360f * p / prongs + 30, 0);
                var prong = new List<Vector3>();
                foreach (var q in new[] { new Vector3(w.Width * 0.6f, -0.02f, 0), new Vector3(r * 1.0f, r * 0.45f, 0), new Vector3(r * 1.12f, r * 1.4f, 0), new Vector3(r * 0.55f, r * 2.35f, 0) })
                    prong.Add(head + turn * q);
                k.Mesh("Garra", Tube(prong, w.Width * 0.55f, w.Width * 0.25f, 6), Vector3.zero, k.Wood, 0f);
            }
        }
        else if (w.HeadShape == 1)
        {
            float cr = r * 2.1f;
            var center = head + new Vector3(cr, 0.1f, 0);
            var crook = new List<Vector3> { head };
            for (int i = 0; i <= 18; i++)
            {
                float a = Mathf.PI - i / 18f * Mathf.PI * 1.55f, shrink = 1 - 0.4f * i / 18f;
                crook.Add(center + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * cr * shrink);
            }
            k.Mesh("Cayado", Tube(crook, w.Width * 0.9f, w.Width * 0.55f, 8), Vector3.zero, k.Wood, 0f);
            k.Ball("Gema", center + Vector3.down * cr * 0.05f, Vector3.one * r * 1.1f, k.GemColor, 0.3f, k.GemGlow);
        }
        else
        {
            k.Mesh("Engaste", Lathe(new[] { new Vector2(w.Width * 1.1f, -0.03f), new Vector2(r * 0.9f, 0.02f), new Vector2(r * 0.95f, 0.035f) }, 10), head, k.Trim, 0.8f);
            int crystals = 3 + w.Detail % 3;
            for (int i = 0; i < crystals; i++)
            {
                var tilt = i == 0 ? Quaternion.identity : Quaternion.Euler(0, 360f * i / (crystals - 1), 0) * Quaternion.Euler(0, 0, 24);
                float size = i == 0 ? 1 : 0.6f;
                k.Piece("Cristal", Crystal(r * 0.55f * size, r * 3.2f * size), head + Vector3.up * 0.02f, tilt, Vector3.one, k.GemColor, 0.2f, k.GemGlow);
            }
        }
        var foot = path[0];
        if (w.PommelShape == 0) k.Mesh("Contera", Lathe(new[] { new Vector2(w.Width * 1.1f, -0.01f), new Vector2(w.Width * 1.25f, 0.06f) }, 10), foot, k.Trim, 0.8f);
        else k.Mesh("Contera", Lathe(new[] { new Vector2(0, -0.08f), new Vector2(w.Width * 1.25f, 0.04f) }, 8), foot, k.Trim, 0.8f);
        // The first effect is in the gem; every effect also rings the upper shaft.
        for (int i = 0; i < k.Runes; i++)
        {
            var p = Vector3.Lerp(path[path.Count - 3], path[path.Count - 5], i / 4f);
            k.Piece("Runa", cylinder, p, Quaternion.identity, new Vector3(w.Width * 2.5f, 0.006f, w.Width * 2.5f), k.EffectColorOf(i), 0, k.EffectColorOf(i) * RuneGlow);
        }
    }

    static void Wand(Kit k)
    {
        var w = k.W;
        float g = w.GripLength, top = w.Length - g, r = w.HeadSize;
        k.Mesh("Varilla", Lathe(new[] { new Vector2(0, -g - 0.016f), new Vector2(0.012f, -g - 0.01f), new Vector2(0.011f, -g), new Vector2(0.0115f, -0.01f),
            new Vector2(0.014f, 0), new Vector2(w.Width * 1.2f, 0.012f), new Vector2(w.Width * 0.6f, top), new Vector2(0, top + 0.004f) }, 10), Vector3.zero, k.Wood, 0f);
        for (int i = 0; i < w.Detail; i++) k.Disc("Anilla", new Vector3(0, -g * (i + 1) / (w.Detail + 1), 0), Vector3.up, 0.0125f, 0.006f, k.Trim, 0.8f);
        if (w.PommelShape == 1) k.Ball("Pomo", new Vector3(0, -g - 0.014f, 0), Vector3.one * 0.022f, k.Trim, 0.8f);
        var tip = new Vector3(0, top, 0);
        if (w.HeadShape == 0) k.Mesh("Cristal", Crystal(r * 0.6f, r * 2.6f), tip, k.GemColor, 0.2f, glow: k.GemGlow);
        else if (w.HeadShape == 1)
        {
            var star = new List<Vector2>();
            for (int i = 0; i < 10; i++)
            {
                float a = Mathf.PI / 2 + i * Mathf.PI / 5, rr = i % 2 == 0 ? r * 1.3f : r * 0.55f;
                star.Add(new Vector2(Mathf.Cos(a) * rr, Mathf.Sin(a) * rr));
            }
            k.Mesh("Estrella", Extrude(star, 0.005f), tip + Vector3.up * r * 1.1f, k.GemGlow != null ? k.GemColor : new Color(0.95f, 0.8f, 0.35f), 0.6f, glow: k.GemGlow);
        }
        else
        {
            k.Ball("Orbe", tip + Vector3.up * r * 1.2f, Vector3.one * r * 1.4f, k.GemColor, 0.3f, k.GemGlow);
            k.Mesh("Aro", Ring(r * 1.25f, 0.003f), tip + Vector3.up * r * 1.2f, k.Trim, 0.8f);
        }
        for (int i = 0; i < k.Runes; i++)
            k.Ball("Runa", new Vector3(0, 0.03f + (top - 0.06f) * i / Mathf.Max(1, k.Runes), -w.Width), Vector3.one * w.Width * 1.1f, k.EffectColorOf(i), 0, k.EffectColorOf(i) * RuneGlow);
    }

    static void Skull(Kit k, Vector3 c, float s)
    {
        var w = k.W;
        var bone = Color.Lerp(BoneColor, DarkColor, 0.12f);
        k.Ball("Cráneo", c + new Vector3(0, 0.1f * s, 0.05f * s), new Vector3(s, 0.92f * s, 1.08f * s), BoneColor, 0f);
        k.Box("Rostro", c + new Vector3(0, -0.27f * s, -0.2f * s), new Vector3(0.66f * s, 0.36f * s, 0.5f * s), BoneColor, 0f);
        k.Box("Mandíbula", c + new Vector3(0, -0.52f * s, -0.18f * s), new Vector3(0.56f * s, 0.14f * s, 0.46f * s), bone, 0f);
        for (int i = 0; i < 6; i++) k.Box("Diente", c + new Vector3((i - 2.5f) * 0.085f * s, -0.43f * s, -0.44f * s), new Vector3(0.06f * s, 0.07f * s, 0.03f * s), BoneColor, 0f);
        k.Box("Nariz", c + new Vector3(0, -0.22f * s, -0.455f * s), new Vector3(0.09f * s, 0.13f * s, 0.02f * s), DarkColor, 0f, new Vector3(0, 0, 45));
        for (int e = 0; e < 2; e++)
        {
            var eye = c + new Vector3((e == 0 ? -0.19f : 0.19f) * s, -0.05f * s, -0.42f * s);
            k.Ball("Cuenca", eye, new Vector3(0.24f * s, 0.22f * s, 0.12f * s), DarkColor, 0f);
            if (e < k.Runes) k.Ball("Ojo", eye + Vector3.back * 0.05f * s, new Vector3(0.13f, 0.13f, 0.06f) * s, k.EffectColorOf(e), 0f, k.EffectColorOf(e) * 2.2f);
        }
        k.Disc("Diadema", c + new Vector3(0, 0.28f * s, 0.05f * s), Vector3.up, 0.5f * s, 0.06f * s, k.Metal, 0.85f);
        var horn = HornColor(k);
        for (int side = -1; side <= 1; side += 2)
        {
            if (w.HeadShape == 1)
            {
                var curl = new List<Vector3>();
                for (int i = 0; i <= 14; i++)
                {
                    float a = i / 14f * Mathf.PI * 1.7f, rr = 0.38f * s * (1 - 0.45f * i / 14f);
                    curl.Add(c + new Vector3(side * (0.42f * s + rr * Mathf.Sin(a)), 0.18f * s + rr * Mathf.Cos(a) - 0.38f * s, 0.05f * s + 0.12f * s * i / 14f));
                }
                k.Mesh("Cuerno", Tube(curl, 0.11f * s, 0.035f * s, 7), Vector3.zero, horn, 0.2f);
            }
            else if (w.HeadShape == 2)
                k.Mesh("Cuerno", Lathe(new[] { new Vector2(0.09f * s, 0), new Vector2(0.06f * s, 0.45f * s), new Vector2(0, 0.95f * s) }, 7), c + new Vector3(side * 0.3f * s, 0.32f * s, 0.05f * s), horn, 0.2f,
                    new Vector3(0, 0, -side * 28));
        }
        var crown = c + new Vector3(0, 0.55f * s, 0.05f * s);
        if (w.Detail == 0)
        {
            k.Rod("Vela", crown, crown + Vector3.up * 0.32f * s, 0.06f * s, new Color(0.85f, 0.8f, 0.65f), 0f);
            var flame = k.Runes > 0 ? k.EffectColorOf(0) : new Color(1f, 0.6f, 0.2f);
            k.Ball("Llama", crown + Vector3.up * 0.4f * s, new Vector3(0.09f * s, 0.16f * s, 0.09f * s), flame, 0f, flame * 2.2f);
        }
        else if (w.Detail == 1)
            for (int i = 0; i < 4; i++)
            {
                float side = i < 2 ? -1 : 1, a = (i % 2 == 0 ? 15 : 35) * side;
                k.Box("Pluma", c + new Vector3(side * (0.45f + 0.1f * (i % 2)) * s, -0.55f * s, 0.05f * s), new Vector3(0.08f * s, 0.6f * s, 0.01f), i % 2 == 0 ? DarkColor : new Color(0.45f, 0.06f, 0.06f), 0f, new Vector3(0, 0, a));
            }
        else
            for (int i = 0; i < 5; i++)
                k.Ball("Cuenta", c + new Vector3(0.36f * s + 0.03f * s * i, -0.55f * s - 0.13f * s * i, -0.05f * s), Vector3.one * 0.1f * s, i % 2 == 0 ? BoneColor : k.Metal, 0.3f);
        for (int i = 2; i < k.Runes; i++)
            k.Rune(i, c + new Vector3((i - 3) * 0.17f * s, 0.32f * s, -0.47f * s), 0.11f * s, new Vector3(-30, 0, 0));
    }

    // A skull: on a short bone handle (Calavera) or atop a dark gnarled totem (Tótem).
    static void DarkFocus(Kit k)
    {
        var w = k.W;
        float s = w.HeadSize * 1.6f;
        bool totem = w.Type == WeaponType.Totem;
        float bottom = totem ? -w.Length * 0.6f : -w.Length * 0.75f, top = totem ? w.Length * 0.4f : w.Length * 0.25f;
        if (totem)
        {
            var shaft = TotemShaft(w);
            var path = GnarledPath(shaft.bottom, shaft.top, shaft.sway, shaft.phase);
            k.Mesh("Asta", Tube(path, Knotted(path.Count, w.Width, 1.1f, 0.85f), 7), Vector3.zero, Color.Lerp(k.Wood, DarkColor, 0.55f), 0f);
            k.Disc("Atadura", new Vector3(path[8].x, path[8].y, path[8].z), Vector3.up, w.Width * 1.3f, 0.03f, new Color(0.4f, 0.08f, 0.08f), 0f);
        }
        else
            k.Mesh("Hueso", Lathe(new[] { new Vector2(0, bottom - 0.01f), new Vector2(w.Width * 1.6f, bottom + 0.008f), new Vector2(w.Width * 0.9f, bottom + 0.035f),
                new Vector2(w.Width * 0.8f, (bottom + top) / 2), new Vector2(w.Width * 0.9f, top - 0.02f), new Vector2(w.Width * 1.5f, top) }, 8), Vector3.zero, BoneColor, 0f);
        var foot = new Vector3(0, bottom, 0);
        if (w.PommelShape == 0)
            for (int i = 0; i < 3; i++)
                k.Mesh("Garra", Lathe(new[] { new Vector2(w.Width * 0.5f, 0), new Vector2(0, 0.05f) }, 6), foot, HornColor(k), 0.2f, new Vector3(0, 120 * i, 150));
        else k.Mesh("Punta", Lathe(new[] { new Vector2(0, -0.06f), new Vector2(w.Width * 1.2f, 0.01f) }, 7), foot, k.Trim, 0.6f);
        Skull(k, new Vector3(0, top + s * 0.55f, 0), s);
    }

    static Color HornColor(Kit k) => Color.Lerp(DarkColor, k.Metal, 0.25f);

    // A sun, a ringed cross or a winged star, on a sceptre or a short reliquary handle.
    static void HolySymbol(Kit k)
    {
        var w = k.W;
        bool sceptre = w.Type == WeaponType.Sceptre;
        float bottom = sceptre ? -w.Length * 0.55f : -w.Length * 0.7f, top = bottom + w.Length, r = w.HeadSize;
        var gold = Color.Lerp(k.Metal, new Color(1f, 0.82f, 0.4f), 0.35f);
        k.Mesh("Vara", Lathe(new[] { new Vector2(w.Width * 0.9f, bottom), new Vector2(w.Width, bottom + 0.02f), new Vector2(w.Width * 0.85f, top - 0.03f), new Vector2(w.Width * 1.6f, top) }, 10),
            Vector3.zero, k.Metal, 0.85f);
        k.Mesh("Agarre", Lathe(new[] { new Vector2(w.Width * 1.15f, -0.06f), new Vector2(w.Width * 1.15f, 0.05f) }, 10), Vector3.zero, sceptre ? LeatherColor : new Color(0.55f, 0.1f, 0.12f), 0f);
        k.Ball("Nudo", new Vector3(0, top - 0.04f, 0), new Vector3(w.Width * 3.2f, w.Width * 2.4f, w.Width * 3.2f), gold, 0.85f);
        if (w.PommelShape == 0) k.Ball("Pomo", new Vector3(0, bottom, 0), Vector3.one * w.Width * 3f, gold, 0.85f);
        else k.Mesh("Pomo", Lathe(new[] { new Vector2(0, -0.04f), new Vector2(w.Width * 1.5f, 0.01f) }, 8), new Vector3(0, bottom, 0), gold, 0.85f);
        var c = new Vector3(0, top + r * 0.75f, 0);
        if (w.HeadShape == 0)
        {
            // A sunburst: flat rays alternating long and short behind a disc and a ring, all facing the viewer.
            var ray = Extrude(new[] { new Vector2(-r * 0.16f, 0), new Vector2(r * 0.16f, 0), new Vector2(0, r * 0.5f) }, 0.004f);
            int rays = w.Detail * 2;
            for (int i = 0; i < rays; i++)
            {
                float a = 360f * i / rays;
                k.Piece("Rayo", ray, c + Quaternion.Euler(0, 0, a) * Vector3.up * r * 0.5f + Vector3.forward * 0.004f, Quaternion.Euler(0, 0, a), Vector3.one * (i % 2 == 0 ? 1 : 0.6f), gold, 0.85f);
            }
            k.Disc("Sol", c, Vector3.forward, r * 0.55f, 0.016f, gold, 0.85f);
            k.Mesh("Aro", Ring(r * 0.56f, 0.007f), c + Vector3.back * 0.006f, k.Metal, 0.85f);
        }
        else if (w.HeadShape == 1)
        {
            k.Box("Cruz", c + Vector3.up * r * 0.1f, new Vector3(r * 0.2f, r * 1.5f, 0.022f), gold, 0.85f);
            k.Box("Cruz", c + Vector3.up * r * 0.3f, new Vector3(r * 1.05f, r * 0.2f, 0.022f), gold, 0.85f);
            k.Mesh("Aro", Ring(r * 0.42f, 0.008f), c + Vector3.up * r * 0.3f, k.Metal, 0.85f);
        }
        else
        {
            var star = new List<Vector2>();
            for (int i = 0; i < 8; i++)
            {
                float a = Mathf.PI / 2 + i * Mathf.PI / 4, rr = i % 2 == 0 ? r * 0.6f : r * 0.22f;
                star.Add(new Vector2(Mathf.Cos(a) * rr, Mathf.Sin(a) * rr));
            }
            k.Mesh("Estrella", Extrude(star, 0.01f), c, gold, 0.85f);
            var wing = new List<Vector2> { new Vector2(0.2f, 0.05f), new Vector2(0.55f, 0.38f), new Vector2(0.95f, 0.55f), new Vector2(0.88f, 0.3f), new Vector2(1.0f, 0.22f),
                new Vector2(0.86f, 0.05f), new Vector2(0.93f, -0.05f), new Vector2(0.72f, -0.15f), new Vector2(0.7f, -0.28f), new Vector2(0.4f, -0.15f) };
            var right = wing.ConvertAll(p => p * r);
            k.Mesh("Ala", Extrude(right, 0.005f), c, k.Metal, 0.85f);
            k.Mesh("Ala", Extrude(right.ConvertAll(p => new Vector2(-p.x, p.y)), 0.005f), c, k.Metal, 0.85f);
        }
        float gemZ = w.HeadShape == 0 ? -0.012f : -0.016f;
        k.Ball("Gema", c + Vector3.up * (w.HeadShape == 1 ? r * 0.3f : 0) + Vector3.forward * gemZ, new Vector3(r * 0.28f, r * 0.28f, r * 0.16f), k.GemColor, 0.3f, k.GemGlow);
        for (int i = 1; i < k.Runes; i++)
            k.Piece("Runa", cylinder, new Vector3(0, top - 0.08f - 0.035f * i, 0), Quaternion.identity, new Vector3(w.Width * 2.6f, 0.005f, w.Width * 2.6f), k.EffectColorOf(i), 0, k.EffectColorOf(i) * RuneGlow);
    }

    // ---------- Off-hand and fists ----------

    static readonly Color[] Paint =
    {
        new Color(0.55f, 0.08f, 0.08f), new Color(0.1f, 0.18f, 0.5f), new Color(0.1f, 0.35f, 0.16f),
        new Color(0.12f, 0.11f, 0.12f), new Color(0.85f, 0.82f, 0.74f), new Color(0.7f, 0.5f, 0.15f),
    };

    static List<Vector2> ShieldOutline(int shape, float width, float height)
    {
        var p = new List<Vector2>();
        if (shape == 0)
            for (int i = 0; i < 24; i++)
            {
                float a = 2 * Mathf.PI * i / 24;
                p.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * height / 2);
            }
        else if (shape == 1)
        {
            // Heater: flat top, straight upper sides, curving into a point at the bottom.
            p.Add(new Vector2(-width / 2, 0.45f * height));
            p.Add(new Vector2(width / 2, 0.45f * height));
            for (int i = 0; i <= 8; i++)
            {
                float u = i / 8f * Mathf.PI / 2;
                p.Add(new Vector2(width / 2 * Mathf.Cos(u), 0.1f * height - 0.65f * height * Mathf.Sin(u)));
            }
            for (int i = 7; i >= 0; i--)
            {
                float u = i / 8f * Mathf.PI / 2;
                p.Add(new Vector2(-width / 2 * Mathf.Cos(u), 0.1f * height - 0.65f * height * Mathf.Sin(u)));
            }
        }
        else
        {
            // Tower: tall rectangle with an arched top.
            p.Add(new Vector2(-width / 2, -height / 2));
            p.Add(new Vector2(width / 2, -height / 2));
            for (int i = 0; i <= 6; i++)
            {
                float u = i / 6f;
                p.Add(new Vector2(width / 2 - u * width, height / 2 - 0.06f * height + 0.06f * height * Mathf.Sin(u * Mathf.PI)));
            }
        }
        return p;
    }

    // Faces -z, toward the viewer: painted face with an emblem, boss, rim, and a grip on the back.
    static void Shield(Kit k)
    {
        var w = k.W;
        var c = new Vector3(0, Mathf.Max(0, w.Length / 2 - 0.55f), 0);
        var outline = ShieldOutline(w.HeadShape, w.Width, w.Length);
        int paint = (int)(w.Tip * Paint.Length) % Paint.Length;
        var face = Paint[paint];
        var emblem = w.Material >= 3 ? k.Metal : Paint[(paint + 4) % Paint.Length];
        k.Mesh("Cara", Extrude(outline, 0.012f), c, face, 0.1f);
        if (w.PommelShape == 0) k.Mesh("Canto", Extrude(outline.ConvertAll(p => p * 1.04f), 0.011f), c + Vector3.forward * 0.004f, Dim(k.Wood, 0.8f), 0f);
        else k.Mesh("Borde", Extrude(outline.ConvertAll(p => p * 1.06f), 0.012f), c + Vector3.forward * 0.004f, k.Metal, 0.85f);
        if (w.PommelShape == 2)
            for (int i = 0; i < outline.Count; i += w.HeadShape == 0 ? 2 : 1)
                k.Ball("Tachón", c + (Vector3)(outline[i] * 0.92f) + Vector3.back * 0.014f, Vector3.one * 0.02f, k.Metal, 0.85f);
        float W = w.Width, H = w.Length, z = -0.014f;
        if (w.Detail == 1)
        {
            k.Box("Emblema", c + new Vector3(0, w.HeadShape == 1 ? 0.03f * H : 0, z), new Vector3(0.13f * W, 0.8f * H, 0.004f), emblem, 0.3f);
            k.Box("Emblema", c + new Vector3(0, w.HeadShape == 1 ? 0.18f * H : 0.05f * H, z), new Vector3(0.78f * W, 0.13f * H, 0.004f), emblem, 0.3f);
        }
        else if (w.Detail == 2) k.Box("Emblema", c + new Vector3(0, w.HeadShape == 1 ? 0.05f * H : 0, z), new Vector3(0.28f * W, (w.HeadShape == 0 ? 0.85f : 0.8f) * H, 0.004f), emblem, 0.3f);
        else if (w.Detail == 3)
            for (int side = -1; side <= 1; side += 2)
                k.Box("Emblema", c + new Vector3(side * 0.16f * W, -0.02f * H, z), new Vector3(0.48f * W, 0.11f * H, 0.004f), emblem, 0.3f, new Vector3(0, 0, -side * 35));
        k.Mesh("Umbo", Lathe(new[] { new Vector2(w.HeadSize, 0), new Vector2(w.HeadSize * 0.8f, w.Curve * 0.4f + 0.01f), new Vector2(w.HeadSize * 0.35f, w.Curve * 0.8f + 0.02f), new Vector2(0, w.Curve * 0.85f + 0.022f) }, 14),
            c + Vector3.back * 0.012f, k.Metal, 0.85f, new Vector3(-90, 0, 0));
        k.Rod("Asa", c + new Vector3(-0.06f, 0, 0.03f), c + new Vector3(0.06f, 0, 0.03f), 0.01f, LeatherColor, 0f);
        for (int i = 0; i < k.Runes; i++)
        {
            float a = Mathf.PI / 2 + 2 * Mathf.PI * i / k.Runes, rr = w.HeadSize * 1.7f;
            k.Rune(i, c + new Vector3(Mathf.Cos(a) * rr, Mathf.Sin(a) * rr, z - 0.002f), 0.024f);
        }
    }

    // A pair of raised fists, knuckles up and fingers toward the viewer: knuckle-dusters, plated gauntlets or claws.
    static void Gauntlets(Kit k)
    {
        for (int side = -1; side <= 1; side += 2) Fist(k, new Vector3(side * 0.11f, -0.04f, 0), side);
        for (int i = 0; i < k.Runes; i++)
        {
            float x = (i % 2 == 0 ? -1 : 1) * 0.11f + (i / 2 - 0.5f) * 0.025f;
            k.Rune(i, new Vector3(x, -0.04f - k.W.Length * 0.5f, -0.04f), 0.018f);
        }
    }

    static void Fist(Kit k, Vector3 c, int side)
    {
        var w = k.W;
        float s = w.Width;
        bool plated = w.HeadShape == 1;
        var hand = plated ? Dim(k.Metal, 0.85f) : LeatherColor;
        float hm = plated ? 0.8f : 0f;
        float elbow = plated ? 0.56f : 0.42f;
        k.Mesh("Puño", Lathe(new[] { new Vector2(s * elbow, -w.Length - 0.01f), new Vector2(s * (elbow + 0.02f), -w.Length + 0.01f), new Vector2(s * 0.33f, -0.01f), new Vector2(s * 0.3f, 0.02f) }, 12), c, hand, hm);
        if (plated)
            for (int i = 0; i < w.Detail + 1; i++)
            {
                float y = 0.02f + w.Length * (i + 1) / (w.Detail + 2);
                k.Disc("Lama", c + Vector3.down * y, Vector3.up, s * Mathf.Lerp(0.36f, elbow + 0.03f, y / w.Length), 0.012f, k.Trim, 0.8f);
            }
        k.Box("Mano", c + new Vector3(0, s * 0.45f, 0.01f), new Vector3(s, s * 0.9f, s * 0.72f), hand, hm);
        k.Ball("Muñeca", c + new Vector3(0, s * 0.05f, 0.01f), new Vector3(s * 0.85f, s * 0.35f, s * 0.68f), hand, hm);
        for (int f = 0; f < 4; f++)
            k.Box("Dedo", c + new Vector3((f - 1.5f) * s * 0.245f, s * 0.82f, -s * 0.27f), new Vector3(s * 0.22f, s * 0.32f, s * 0.42f), hand, hm, new Vector3(-12, 0, 0));
        k.Box("Pulgar", c + new Vector3(-side * s * 0.12f, s * 0.52f, -s * 0.45f), new Vector3(s * 0.55f, s * 0.2f, s * 0.22f), hand, hm, new Vector3(0, 0, side * 10));
        float knuckle = s * 1.0f;
        if (w.HeadShape == 2)
        {
            k.Box("Placa", c + new Vector3(0, s * 0.55f, s * 0.4f), new Vector3(s * 0.9f, s * 0.7f, 0.01f), k.Metal, 0.85f);
            for (int f = 0; f < 3; f++)
            {
                float lean = (f - 1) * 6 * side;
                k.Mesh("Garra", Blade(w.Tip, t => 0.018f * (1 - t * 0.9f), t => -0.02f * t * t * side, 0.004f, 6), c + new Vector3((f - 1) * s * 0.3f, knuckle, -s * 0.1f), k.Metal, 0.9f, new Vector3(0, 0, lean));
            }
        }
        else if (w.PommelShape == 0)
            k.Box("Nudillera", c + new Vector3(0, knuckle, -s * 0.18f), new Vector3(s * 1.05f, s * 0.16f, s * 0.5f), k.Metal, 0.85f);
        else if (w.PommelShape == 1)
            for (int f = 0; f < 4; f++)
                k.Mesh("Púa", Lathe(new[] { new Vector2(s * 0.07f, 0), new Vector2(0, w.Tip + 0.015f) }, 6), c + new Vector3((f - 1.5f) * s * 0.245f, knuckle - 0.01f, -s * 0.25f), k.Metal, 0.85f);
        else
            for (int f = 0; f < 4; f++)
                k.Ball("Tachón", c + new Vector3((f - 1.5f) * s * 0.245f, knuckle - 0.005f, -s * 0.3f), Vector3.one * s * 0.16f, k.Metal, 0.85f);
    }

    // ---------- Repeating crossbow, grimoire and orb ----------

    // Stood on its butt like the crossbow: a short stock, a tall magazine box over the rail (the rail side faces -z) holding the
    // bolts, a lever yoke on both sides from the magazine's front down past the grip, and a short prod across the front.
    static void RepeatingCrossbow(Kit k)
    {
        var w = k.W;
        const float rail = 0.022f;
        float bottom = -0.42f, front = w.Length + bottom, span = w.HeadSize / 2, prodY = front - 0.03f;
        float magTop = front - 0.035f, magBottom = magTop - w.GripLength, side = w.Width * 0.85f;
        // Outline x is depth: rotated about y it points to -z, like the crossbow's stock.
        Vector3 At(float depth, float y, float x = 0) => new Vector3(x, y, -depth);
        float Depth(float y) => rail + w.Tip * Mathf.Lerp(0.7f, 1, Mathf.Clamp01((y - magBottom) / (magTop - 0.04f - magBottom)));
        var turn = new Vector3(0, 90, 0);

        var stock = new List<Vector2> { new Vector2(rail, bottom + 0.04f), new Vector2(rail, front), new Vector2(-0.024f, front), new Vector2(-0.024f, -0.02f),
            new Vector2(-0.058f, -0.16f), new Vector2(-0.07f, bottom) };
        k.Mesh("Caja", Extrude(stock, w.Width / 2), Vector3.zero, k.Wood, 0f, turn);

        var box = Color.Lerp(k.Wood, DarkColor, 0.35f);
        if (w.Detail == 2) box = Dim(k.Metal, 0.7f);
        var magazine = new List<Vector2> { new Vector2(rail - 0.002f, magBottom), new Vector2(rail + w.Tip * 0.7f, magBottom), new Vector2(rail + w.Tip, magTop - 0.04f),
            new Vector2(rail + w.Tip, magTop), new Vector2(rail - 0.002f, magTop) };
        k.Mesh("Cargador", Extrude(magazine, side), Vector3.zero, box, w.Detail == 2 ? 0.7f : 0f, turn);
        if (w.Detail >= 1)
            foreach (float u in new[] { 0.18f, 0.82f })
            {
                float y = Mathf.Lerp(magBottom, magTop, u), d = Depth(y);
                k.Box("Fleje", At((rail + d) / 2, y), new Vector3(side * 2 + 0.006f, 0.014f, d - rail + 0.008f), k.Trim, 0.8f);
                if (w.Detail == 2)
                    for (int s = -1; s <= 1; s += 2)
                        for (int r = 0; r < 3; r++)
                            k.Ball("Remache", At(rail + (d - rail) * (0.2f + 0.3f * r), y + 0.02f, s * (side + 0.002f)), Vector3.one * 0.008f, k.Trim, 0.8f);
            }
        k.Box("Tapa", At(rail + w.Tip + 0.002f, magTop - 0.02f), new Vector3(side * 2 + 0.006f, 0.044f, 0.006f), k.Trim, 0.8f);
        // The fletchings of the stacked bolts stick out of the top, at the back; the next bolt's head shows at the front.
        for (int i = -1; i <= 1; i++)
            k.Box("Pluma", At(Depth(magBottom + 0.04f) + 0.012f, magBottom + 0.04f, i * 0.009f), new Vector3(0.003f, 0.035f, 0.026f), i == 0 ? StringColor : new Color(0.7f, 0.15f, 0.12f), 0f);
        k.Mesh("Punta", Lathe(new[] { new Vector2(0.007f, 0), new Vector2(0, 0.03f) }, 6), At(rail + 0.012f, magTop), k.Trim, 0.8f);

        // The lever: a yoke whose arms run from the magazine's front down past the stock to a handle under the grip.
        var leverColor = w.PommelShape == 0 ? k.Trim : Color.Lerp(k.Wood, DarkColor, 0.15f);
        var handle = new Vector3(0, bottom + 0.12f, 0.085f);
        for (int s = -1; s <= 1; s += 2)
        {
            float x = s * (side + 0.008f);
            var from = At(rail + w.Tip - 0.012f, magTop - 0.012f, x);
            var to = new Vector3(x, handle.y, handle.z);
            if (w.PommelShape == 0) k.Rod("Palanca", from, to, 0.006f, leverColor, 0.8f);
            else
            {
                var bend = Vector3.Lerp(from, to, 0.45f) + new Vector3(0, 0.03f, 0.05f);
                k.Mesh("Palanca", Tube(new List<Vector3> { from, Vector3.Lerp(from, bend, 0.6f), bend, Vector3.Lerp(bend, to, 0.5f), to }, 0.008f, 0.006f, 6), Vector3.zero, leverColor, 0f);
            }
            k.Disc("Pasador", from, Vector3.right, 0.009f, 0.006f, k.Trim, 0.8f);
            k.Disc("Pasador", new Vector3(x, front - 0.12f, 0.004f), Vector3.right, 0.008f, 0.006f, k.Trim, 0.8f); // where it pivots on the stock
            k.Rod("Biela", new Vector3(x, front - 0.12f, 0.004f), Vector3.Lerp(from, to, 0.2f), 0.004f, k.Trim, 0.8f);
        }
        k.Rod("Asidero", new Vector3(-side - 0.012f, handle.y, handle.z), new Vector3(side + 0.012f, handle.y, handle.z), 0.008f, k.Trim, 0.8f);
        k.Rod("Asidero", new Vector3(-side * 0.8f, handle.y, handle.z), new Vector3(side * 0.8f, handle.y, handle.z), 0.012f, LeatherColor, 0f);
        if (w.PommelShape == 1)
            for (int s = -1; s <= 1; s += 2) k.Ball("Remate", new Vector3(s * (side + 0.016f), handle.y, handle.z), Vector3.one * 0.02f, k.Trim, 0.8f);

        // A short prod under the magazine's nose, its string running back into the magazine.
        var prod = new List<Vector3>();
        var radius = new List<float>();
        for (int i = 0; i <= 12; i++)
        {
            float u = i / 6f - 1, a = Mathf.Abs(u), recurve = w.HeadShape == 1 ? Mathf.Pow(Mathf.Max(0, (a - 0.75f) / 0.25f), 2) * w.Curve * 0.9f : 0;
            prod.Add(new Vector3(u * span, prodY - w.Curve * u * u + recurve, 0.006f));
            radius.Add(Mathf.Lerp(0.015f, 0.007f, a));
        }
        k.Mesh("Arco", Tube(prod, radius, 7), Vector3.zero, k.Metal, 0.8f);
        k.Box("Abrazadera", new Vector3(0, prodY, 0.006f), new Vector3(w.Width * 1.3f, 0.045f, 0.045f), k.Trim, 0.8f);
        var nut = At(rail + 0.004f, magTop - 0.05f);
        k.Rod("Cuerda", prod[0], nut, 0.003f, StringColor, 0f);
        k.Rod("Cuerda", prod[prod.Count - 1], nut, 0.003f, StringColor, 0f);

        for (int i = 0; i < k.Runes; i++)
        {
            float y = Mathf.Lerp(magBottom, magTop, (i + 1f) / (k.Runes + 1)), size = Mathf.Min(0.026f, w.Tip * 0.3f);
            for (int s = -1; s <= 1; s += 2) k.Rune(i, At(rail + (Depth(y) - rail) * 0.5f, y, s * side), size, turn);
        }
    }

    static readonly Color[] CoverColor =
    {
        new Color(0.36f, 0.2f, 0.1f), new Color(0.42f, 0.07f, 0.08f), new Color(0.1f, 0.09f, 0.1f),
        new Color(0.1f, 0.13f, 0.3f), new Color(0.13f, 0.25f, 0.14f), new Color(0.28f, 0.12f, 0.36f),
    };
    static readonly Color[] RibbonColor = { new Color(0.7f, 0.08f, 0.1f), new Color(0.85f, 0.65f, 0.2f), new Color(0.15f, 0.3f, 0.7f) };

    // A thick book standing up, held by its spine (at x = 0, the origin a third up it), the front cover facing -z: leather boards,
    // corner fittings, a strap and clasp across the fore-edge, an emblem with a gem, runes round it, and ribbons hanging below.
    const float CoverRuneDepth = 0.006f; // m: a rune set in a book's cover; a blade's thick one stood 1.6 cm off it, floating from the side

    static void Grimoire(Kit k)
    {
        var w = k.W;
        float H = w.Length, W = w.Width, T = w.HeadSize, bottom = -H * GrimoireBelow, top = bottom + H, mid = (bottom + top) / 2;
        const float board = 0.008f;
        var cover = CoverColor[(int)(w.Tip * CoverColor.Length) % CoverColor.Length];
        k.Box("Páginas", new Vector3(W / 2 + 0.003f, mid, 0), new Vector3(W - 0.012f, H - 0.016f, T - 2 * board), new Color(0.86f, 0.8f, 0.64f), 0f);
        foreach (float face in new[] { -1f, 1f }) k.Box(face < 0 ? "Tapa" : "Contratapa", new Vector3(W / 2, mid, face * (T / 2 - board / 2)), new Vector3(W, H, board), cover, 0f);
        k.Piece("Lomo", cylinder, new Vector3(0, mid, 0), Quaternion.identity, new Vector3(T * 0.6f, H / 2, T), cover, 0f);
        var rib = Dim(cover, 0.6f);
        for (int i = 1; i <= 4; i++) k.Box("Nervio", new Vector3(-T * 0.27f, bottom + H * i / 5, 0), new Vector3(0.01f, 0.01f, T * 0.85f), rib, 0f);

        // Corner fittings on both covers.
        float c = Mathf.Min(W, H) * 0.2f;
        var plate = Extrude(new[] { Vector2.zero, new Vector2(-c, 0), new Vector2(0, -c) }, 0.0025f);
        var corners = new[] { (new Vector2(W, top), 0f), (new Vector2(0.004f, top), 90f), (new Vector2(0.004f, bottom), 180f), (new Vector2(W, bottom), 270f) };
        foreach (float face in new[] { -1f, 1f })
        {
            float z = face * (T / 2 + 0.001f);
            foreach (var (at, angle) in corners)
            {
                var p = new Vector3(at.x, at.y, z);
                var inward = Quaternion.Euler(0, 0, angle) * new Vector3(-1, -1, 0);
                if (w.PommelShape == 0) k.Mesh("Cantonera", plate, p, k.Metal, 0.85f, new Vector3(0, 0, angle));
                else if (w.PommelShape == 1) k.Ball("Bollón", p + inward * c * 0.35f, new Vector3(0.02f, 0.02f, 0.012f), k.Metal, 0.85f);
                else
                {
                    var along = Quaternion.Euler(0, 0, angle) * Vector3.left;
                    var down = Quaternion.Euler(0, 0, angle) * Vector3.down;
                    k.Box("Escuadra", p + along * c * 0.5f + down * 0.006f, Abs(along * c + down * 0.012f) + Vector3.forward * 0.004f, k.Metal, 0.85f);
                    k.Box("Escuadra", p + down * c * 0.5f + along * 0.006f, Abs(down * c + along * 0.012f) + Vector3.forward * 0.004f, k.Metal, 0.85f);
                }
            }
        }

        // Strap round the fore-edge and its clasp on the front cover.
        k.Box("Correa", new Vector3(W + 0.003f, mid, 0), new Vector3(0.006f, 0.032f, T + 0.006f), LeatherColor, 0f);
        k.Box("Correa", new Vector3(W - 0.02f, mid, -T / 2 - 0.002f), new Vector3(0.046f, 0.032f, 0.004f), LeatherColor, 0f);
        k.Box("Broche", new Vector3(W - 0.042f, mid, -T / 2 - 0.004f), new Vector3(0.02f, 0.04f, 0.007f), k.Metal, 0.85f);

        // The emblem in the middle of the front cover, with the runes round it.
        float r = Mathf.Min(W, H) * 0.14f, face0 = -T / 2 - 0.002f;
        var e = new Vector3(W * 0.48f, mid + H * 0.05f, face0);
        if (w.HeadShape == 0)
        {
            k.Box("Engaste", e, new Vector3(r * 1.9f, r * 1.9f, 0.004f), k.Trim, 0.85f, new Vector3(0, 0, 45));
            k.Mesh("Aro", Ring(r * 0.95f, 0.006f), e + Vector3.back * 0.003f, k.Metal, 0.85f);
            k.Ball("Gema", e + Vector3.back * 0.004f, new Vector3(r * 1.25f, r * 1.25f, r * 0.7f), k.GemColor, 0.3f, k.GemGlow);
        }
        else if (w.HeadShape == 1)
        {
            k.Ball("Ojo", e, new Vector3(r * 2.6f, r * 1.25f, 0.012f), BoneColor, 0f);
            k.Ball("Iris", e + Vector3.back * 0.004f, new Vector3(r * 1.1f, r * 1.1f, 0.012f), k.GemColor, 0.3f, k.GemGlow);
            k.Ball("Pupila", e + Vector3.back * 0.008f, new Vector3(r * 0.3f, r * 0.7f, 0.006f), DarkColor, 0f);
            foreach (float s in new[] { -1f, 1f })
                k.Box("Párpado", e + new Vector3(0, s * r * 0.55f, -0.002f), new Vector3(r * 2.4f, 0.005f, 0.006f), k.Metal, 0.85f);
        }
        else
        {
            var star = new List<Vector2>();
            for (int i = 0; i < 10; i++)
            {
                float a = Mathf.PI / 2 + i * Mathf.PI / 5, rr = i % 2 == 0 ? r * 1.6f : r * 0.65f;
                star.Add(new Vector2(Mathf.Cos(a) * rr, Mathf.Sin(a) * rr));
            }
            k.Mesh("Estrella", Extrude(star, 0.003f), e, k.Metal, 0.85f);
            k.Mesh("Aro", Ring(r * 1.7f, 0.004f), e, k.Trim, 0.85f);
            k.Ball("Gema", e + Vector3.back * 0.004f, new Vector3(r * 0.7f, r * 0.7f, r * 0.45f), k.GemColor, 0.3f, k.GemGlow);
        }
        for (int i = 0; i < k.Runes; i++)
        {
            float a = Mathf.PI / 2 + Mathf.PI * 2 * (i + 0.5f) / Mathf.Max(5, k.Runes);
            k.Rune(i, new Vector3(e.x + Mathf.Cos(a) * r * 2.3f, e.y + Mathf.Sin(a) * r * 2.3f, face0), 0.014f, default, CoverRuneDepth);
        }

        // Ribbons hanging out below the pages.
        for (int i = 0; i < w.Detail; i++)
        {
            float len = H * (0.22f + 0.07f * i);
            k.Box("Cinta", new Vector3(W * (0.3f + 0.2f * i), bottom - len / 2 + 0.006f, 0), new Vector3(0.012f, len, 0.002f), RibbonColor[i], 0f, new Vector3(0, 0, 6 - 6 * i));
        }
    }

    static Vector3 Abs(Vector3 v) => new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));

    // A crystal ball over a knob held in the palm (the origin): in a claw, on a little stand, or ringed like an armillary.
    // The glass is clear and tinted, its core glows with the effects (a heart, or a swirl of one strand per effect).
    static void Orb(Kit k)
    {
        var w = k.W;
        float r = w.HeadSize, h = w.Length;
        var center = new Vector3(0, h + r * 0.8f, 0);
        var holder = w.HeadShape == 0 ? Color.Lerp(DarkColor, k.Metal, 0.45f) : k.Trim;
        k.Mesh("Pomo", Lathe(new[] { new Vector2(0, -0.035f), new Vector2(0.016f, -0.03f), new Vector2(0.012f, -0.005f), new Vector2(0.02f, 0.004f), new Vector2(0.012f, 0.014f), new Vector2(0, 0.016f) }, 10),
            Vector3.zero, holder, 0.8f);
        k.Rod("Vástago", new Vector3(0, 0.01f, 0), center + Vector3.down * r * 0.85f, w.Width * 1.1f, holder, 0.8f);
        k.Disc("Collar", center + Vector3.down * r * 0.86f, Vector3.up, r * 0.42f, 0.01f, k.Trim, 0.85f);
        if (w.HeadShape == 0)
            for (int i = 0; i < w.Detail; i++)
            {
                var turn = Quaternion.Euler(0, 360f * i / w.Detail + 20, 0);
                var claw = new List<Vector3>();
                foreach (var q in new[] { new Vector3(r * 0.35f, -r * 0.86f, 0), new Vector3(r * 0.85f, -r * 0.55f, 0), new Vector3(r * 1.05f, 0, 0), new Vector3(r * 0.9f, r * 0.45f, 0), new Vector3(r * 0.6f, r * 0.68f, 0) })
                    claw.Add(center + turn * q);
                k.Mesh("Garra", Tube(claw, w.Width * 1.2f, w.Width * 0.35f, 6), Vector3.zero, holder, 0.6f);
            }
        else if (w.HeadShape == 1)
        {
            k.Mesh("Cuna", Lathe(new[] { new Vector2(r * 0.42f, -r * 0.88f), new Vector2(r * 0.7f, -r * 0.7f), new Vector2(r * 0.84f, -r * 0.45f), new Vector2(r * 0.8f, -r * 0.4f) }, 16),
                center, k.Metal, 0.85f, twoSided: true);
            for (int i = 0; i < w.Detail; i++)
            {
                float a = Mathf.PI * 2 * i / w.Detail;
                k.Ball("Perla", center + new Vector3(Mathf.Cos(a) * r * 0.84f, -r * 0.4f, Mathf.Sin(a) * r * 0.84f), Vector3.one * r * 0.18f, k.Trim, 0.85f);
                k.Mesh("Pata", Tube(new List<Vector3> { new Vector3(Mathf.Cos(a) * 0.012f, 0.012f, Mathf.Sin(a) * 0.012f), new Vector3(Mathf.Cos(a) * r * 0.5f, h * 0.55f, Mathf.Sin(a) * r * 0.5f),
                    center + new Vector3(Mathf.Cos(a) * r * 0.6f, -r * 0.75f, Mathf.Sin(a) * r * 0.6f) }, w.Width * 0.8f, w.Width * 0.6f, 6), Vector3.zero, k.Trim, 0.85f);
            }
        }
        else
            for (int i = 0; i < w.Detail - 2; i++)
                k.Mesh("Anillo", Ring(r * (1.16f + 0.08f * i), w.Width * 0.6f, 28), center, i == 1 ? k.Metal : k.Trim, 0.85f, new Vector3(i == 1 ? 90 : 0, 35 + 55 * i, i == 2 ? 50 : 0));

        // The glass: clear, tinted by the first effect; a pale smoky ball with no effect.
        var tint = k.Runes > 0 ? k.GemColor : new Color(0.75f, 0.8f, 0.9f);
        var glass = k.Ball("Cristal", center, Vector3.one * r * 2, tint, 0.2f);
        glass.GetComponent<MeshRenderer>().sharedMaterial = CombatFx.Transparent(new Color(tint.r, tint.g, tint.b, 0.3f), Dim(tint, 0.15f));
        if (w.PommelShape == 0 || k.Runes == 0)
        {
            // A heart: soft, so pale effect colours keep their hue.
            k.Ball("Núcleo", center, Vector3.one * r * 0.75f, tint, 0f, k.Runes > 0 ? tint * 1.1f : (Color?)null);
            for (int i = 1; i < k.Runes; i++)
            {
                float a = w.Tip * 6.3f + Mathf.PI * 2 * i / k.Runes;
                k.Ball("Chispa", center + new Vector3(Mathf.Cos(a) * r * 0.55f, (i % 2 == 0 ? 0.2f : -0.25f) * r, Mathf.Sin(a) * r * 0.55f), Vector3.one * r * 0.22f, k.EffectColorOf(i), 0f, k.EffectColorOf(i) * 1.1f);
            }
        }
        else
            for (int i = 0; i < k.Runes; i++)
            {
                var strand = new List<Vector3>();
                for (int j = 0; j <= 20; j++)
                {
                    float t = j / 20f, a = (w.Tip + t * w.Curve) * Mathf.PI * 2 + Mathf.PI * 2 * i / k.Runes, rr = r * (0.12f + 0.55f * Mathf.Sin(t * Mathf.PI));
                    strand.Add(center + new Vector3(Mathf.Cos(a) * rr, (t - 0.5f) * r * 1.3f, Mathf.Sin(a) * rr));
                }
                k.Mesh("Remolino", Tube(strand, r * 0.09f, r * 0.04f, 6), Vector3.zero, k.EffectColorOf(i), 0f, glow: k.EffectColorOf(i) * 1.1f);
            }
        // Every effect is also a rune round the collar.
        for (int i = 0; i < k.Runes; i++)
        {
            float a = Mathf.PI * 2 * i / k.Runes - Mathf.PI / 2;
            k.Rune(i, center + new Vector3(Mathf.Cos(a) * r * 0.42f, -r * 0.86f, Mathf.Sin(a) * r * 0.42f), 0.012f, new Vector3(0, -a * Mathf.Rad2Deg - 90, 0));
        }
    }
}
