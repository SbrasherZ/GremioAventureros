using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;
using static ProceduralMesh;

// One builder per weapon family. What each Weapon shape field means per family is listed on Weapon in Core.
public static partial class WeaponModel
{
    // Swords, katanas, rapiers, daggers and shields: WeaponModel.Pieces.cs.
    static readonly Color[] WrapColor = { new Color(0.07f, 0.07f, 0.08f), new Color(0.1f, 0.13f, 0.32f), new Color(0.5f, 0.06f, 0.08f), new Color(0.38f, 0.24f, 0.1f) };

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
        public readonly bool Stout;   // a bow's riser: uses PalmPad + StoutThumbAim
        public readonly bool PalmFit; // a cylindrical weapon handle: rests on the palm pad with fingers and thumb wrapped round it
        public Grip(Vector3 centre, float radius, GripKind kind = GripKind.Handle, bool stout = false, bool palmFit = false)
        {
            Centre = centre; Radius = radius; Kind = kind; Stout = stout; PalmFit = palmFit;
        }
    }

    public const float TwoHandSpacing = 0.13f;      // m between the two fists on a two-handed sword/katana hilt
    public const float TwoHandHaftSpacing = 0.13f;  // m between the two fists on a two-handed axe, hammer/mace or polearm haft
    public static float TwoHandSpacingOf(Weapon w) =>
        w != null && w.Family is WeaponFamily.Axe or WeaponFamily.Mace or WeaponFamily.Spear ? TwoHandHaftSpacing : TwoHandSpacing;

    const float FistHalfWidth = 0.056f;          // m: half a fist + thumb clearance below a crossguard (UnderGuard is 9.5 mm)
    const float MinHalfGrip = 0.048f;            // m: minimum grip half-length on short dagger/wand hilts
    const float OneHandChokeMax = 0.068f;        // m: a one-handed blade is gripped near the upper hilt below the guard, not down by the pommel
    const float SwordGripRadius = 0.015f, DaggerGripRadius = 0.012f, RapierGripRadius = 0.013f, KatanaGripRadius = 0.0145f;
    const float WandGripRadius = 0.0115f, OrbStemRadius = 0.016f, StrapGripRadius = 0.015f;
    const float StockGripRadius = 0.0225f;       // m: half the depth of a crossbow's stock at the trigger
    const float HaftGripSwell = 1.15f;           // the leather wrap is this much thicker than the haft (Haft, HolySymbol)

    // upright: carried like a walking staff (a great axe, a great hammer): the hand at the haft's balance, y 0, not on the leather.
    public static Grip GripOf(Weapon w, bool upright = false)
    {
        // Below a guard at y 0: one-handed blades choke up cleanly under the crossguard; two-handed blades centre the pair on the hilt.
        bool twoHanded = w.Hands == Handedness.TwoHanded;
        float halfGrip = Mathf.Max(MinHalfGrip, w.GripLength * 0.5f);
        float hilt = twoHanded
            ? Mathf.Min(-FistHalfWidth, -halfGrip + TwoHandSpacing * 0.5f)
            : Mathf.Clamp(-halfGrip, -OneHandChokeMax, -FistHalfWidth);
        switch (w.Family)
        {
            case WeaponFamily.Sword: return new Grip(new Vector3(0, hilt, 0), SwordGripRadius, palmFit: true);
            case WeaponFamily.Katana: return new Grip(new Vector3(0, hilt, 0), KatanaGripRadius, palmFit: true);
            case WeaponFamily.Rapier: return new Grip(new Vector3(0, hilt, 0), RapierGripRadius, palmFit: true);
            case WeaponFamily.Dagger: return new Grip(new Vector3(0, hilt, 0), DaggerGripRadius, palmFit: true);
            case WeaponFamily.Wand: return new Grip(new Vector3(0, hilt, 0), WandGripRadius, palmFit: true);
            case WeaponFamily.Axe:
            case WeaponFamily.Mace:
                if (upright) return new Grip(Vector3.zero, w.Width, palmFit: true);
                float baseHold = HaftBottom(w) + HaftGripFromButt + w.GripLength * 0.5f;
                float haftHold = twoHanded ? Mathf.Max(0.14f, baseHold + TwoHandHaftSpacing) : baseHold;
                return new Grip(new Vector3(0, haftHold, 0), w.Width * HaftGripSwell, palmFit: true);
            case WeaponFamily.Spear: return new Grip(Vector3.zero, w.Width, palmFit: true);
            case WeaponFamily.Staff: return new Grip(GnarledAt(StaffShaft(w), 0f), w.Width, palmFit: true);
            case WeaponFamily.DarkFocus:
                return w.Type == WeaponType.Totem ? new Grip(GnarledAt(TotemShaft(w), 0f), w.Width, palmFit: true) : new Grip(Vector3.zero, w.Width * 0.8f, palmFit: true);
            case WeaponFamily.HolySymbol: return new Grip(new Vector3(0, -0.005f, 0), w.Width * HaftGripSwell, palmFit: true); // the middle of its wrap
            case WeaponFamily.Crossbow:
            case WeaponFamily.RepeatingCrossbow: return new Grip(Vector3.zero, Mathf.Max(StockGripRadius, w.Width * 0.5f));
            case WeaponFamily.Bow: return new Grip(Vector3.up * BowLift(w), BowHandle(w), stout: true); // a long bow's grip is over its origin; the handle's own thickness
            // A book rests by its bottom edge, near the spine (the hand beside the cover's emblem), in the hooked fingers; Radius is half its thickness.
            case WeaponFamily.Grimoire: return new Grip(new Vector3(w.Width * GrimoireHoldAcross, -w.Length * GrimoireBelow, 0), w.HeadSize * 0.5f, GripKind.Book);
            case WeaponFamily.Orb: return new Grip(Vector3.zero, OrbStemRadius, GripKind.Palm);
            case WeaponFamily.Shield: return new Grip(ShieldHand(w, false) + Vector3.forward * ShieldBar(w), StrapGripRadius);
            default: return new Grip(Vector3.zero, StrapGripRadius); // gauntlets place themselves
        }
    }

    const float GrimoireBelow = 0.3f; // of a book's height hangs below its origin
    const float GrimoireHoldAcross = 0.3f; // of its width from the spine: where the hand takes its bottom edge
    const float GrimoireSpineOut = 0.3f;   // of its thickness: how far the round spine stands out behind the covers
    const float GrimoireRibOut = 0.27f, GrimoireRibHalf = 0.005f; // the raised bands across the spine: their middle and half their depth

    // m from the line where the covers meet the spine (x = 0) back to the outside of the spine, its bands included.
    public static float GrimoireBack(Weapon w) => Mathf.Max(w.HeadSize * GrimoireSpineOut, w.HeadSize * GrimoireRibOut + GrimoireRibHalf);

    // A grimoire's two halves, to open it in the hand (FirstPersonRig): each cover with what is on it and half the pages, hung
    // on a hinge on the spine's line (x = 0, z = 0, along y); the spine, its bands and the ribbons stay. Turned about y, the
    // front half (-z) by +angle and the back one by -angle, they fall open to the sides. strap: the band round the fore-edge,
    // which a book only has closed. spine: the round back, which open sinks under the pages. ribbons: each bookmark on a pivot where it leaves the pages, its length down the pivot's -y,
    // to be hung straight down whichever way the book is held.
    public static (Transform front, Transform back, Transform strap, Transform spine, List<Transform> ribbons) GrimoireLeaves(GameObject model)
    {
        var root = model.transform;
        var parts = new List<Transform>();
        foreach (Transform part in root) parts.Add(part);
        Transform Hinge(string name) { var h = new GameObject(name).transform; h.SetParent(root, false); return h; }
        Transform front = Hinge("Mitad delantera"), back = Hinge("Mitad trasera"), strap = null, spine = null;
        var ribbons = new List<Transform>();
        const float onSpine = 0.001f; // m: a part this near z = 0 sits across both halves
        const float WrittenPageLift = 0.0005f, WrittenPageMargin = 0.012f; // m: the written face off the pages, and its margin
        foreach (var part in parts)
        {
            if (part.name == "Páginas")
            {
                var size = part.localScale;
                size.z *= 0.5f;
                part.localScale = size;
                var other = Object.Instantiate(part.gameObject, back, false).transform;
                other.name = part.name;
                other.localPosition = part.localPosition + Vector3.forward * size.z * 0.5f;
                // The written faces, where the halves meet: shown when it is open (a quad faces its -z).
                foreach (var (leaf, way) in new[] { (front, 1f), (back, -1f) })
                {
                    var page = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    Object.Destroy(page.GetComponent<Collider>());
                    page.name = "Hoja escrita";
                    page.GetComponent<Renderer>().sharedMaterial = GrimoireBook.PageMaterial();
                    page.transform.SetParent(leaf, false);
                    page.transform.localPosition = new Vector3(part.localPosition.x, part.localPosition.y, way * WrittenPageLift);
                    page.transform.localRotation = Quaternion.Euler(0, way > 0 ? 180f : 0f, 0);
                    page.transform.localScale = new Vector3(size.x - WrittenPageMargin, size.y - WrittenPageMargin, 1f);
                }
                part.localPosition -= Vector3.forward * size.z * 0.5f;
                part.SetParent(front, false);
            }
            else if (part.localPosition.z < -onSpine) part.SetParent(front, false);
            else if (part.localPosition.z > onSpine) part.SetParent(back, false);
            else if (part.name == "Correa") strap = part;
            else if (part.name == "Lomo") spine = part;
            else if (part.name == "Cinta")
            {
                var pivot = Hinge("Cinta colgada"); // from the foot of the spine, below the book, not across its pages
                pivot.localPosition = new Vector3(0f, part.localPosition.y + part.localScale.y * 0.5f, 0f);
                part.SetParent(pivot, false);
                part.localPosition = Vector3.down * part.localScale.y * 0.5f;
                ribbons.Add(pivot);
            }
        }
        return (front, back, strap, spine, ribbons);
    }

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
        float wrapLen = k.W.Hands == Handedness.TwoHanded && k.W.Family is WeaponFamily.Axe or WeaponFamily.Mace
            ? Mathf.Max(grip + TwoHandHaftSpacing, -bottom + 0.20f - HaftGripFromButt)
            : grip;
        k.Mesh("Asta", Lathe(new[] { new Vector2(radius * 1.35f, bottom), new Vector2(radius * 1.4f, bottom + 0.02f), new Vector2(radius * 1.05f, bottom + 0.04f),
            new Vector2(radius, (bottom + top) / 2), new Vector2(radius * 0.92f, top) }, 10), Vector3.zero, wood, 0f);
        k.Mesh("Empuñadura", Lathe(new[] { new Vector2(radius * 1.15f, bottom + HaftGripFromButt), new Vector2(radius * 1.15f, bottom + HaftGripFromButt + wrapLen) }, 10), Vector3.zero, LeatherColor, 0f);
        for (int i = 0; i < rings; i++)
            k.Disc("Anilla", new Vector3(0, bottom + 0.08f + wrapLen + (top - bottom - wrapLen - 0.25f) * (i + 1) / (rings + 1), 0), Vector3.up, radius * 1.2f, 0.014f, k.Trim, 0.8f);
    }

    // ---------- Forged heads: axes, halberds, hammers and maces (docs/borradores/referencias_armas_cabezas.md) ----------
    // A dark forged body, a bright bevel of its own down to the edge, a faceted eye; rivets from Uncommon, collars in the rarity's
    // trim from Rare, a line inlaid along the bevel from Epic. On the scanned metal of the blades (WeaponModel.Surfaces.cs).
    const float ForgedShade = 0.62f;     // the body under its metal's colour: darker than a blade's flats (FlatShade), so the bevel reads
    const float ForgedUvMetres = 1f;     // m one UV unit spans on a forged part (the metal's MetalTiling repeats it)
    const float BevelHalf = 0.0035f;     // m: half thickness where the body ends and the bevel starts
    const float EdgeHalf = 0.0006f;      // m: half thickness of the edge itself
    const float BevelRamp = 2.5f;        // how soon, from the horns, the bevel reaches its full width (1: only at the middle)
    const float AxeBevelShare = 0.14f;   // of an axe blade's height: the bevel's width (exaggerated, as games do, to catch the light)
    const float FlangeBevelShare = 0.2f; // of a mace head's radius: a flange's bevel
    const float InlayRadius = 0.0012f;   // m: the Epic line along the bevel, on both faces
    const int InlaySides = 4;
    const float RivetRadius = 0.0045f;   // m
    const float RivetHeight = 0.45f;     // of the eye's half height: where its rivets sit, over and under the middle
    const float CollarThick = 0.008f;    // m: the rings round the ends of the eye (Rare and up)
    const float CollarSwell = 1.04f;     // a collar's radius over the eye's lip
    const int EyeSides = 8;              // a faceted, forged eye
    const float EyeSpin = 180f / EyeSides; // deg: turns the eye so that flats, not corners, face ±x and ±z
    const float EyeFlare = 1.15f;        // the ears' radius over the eye's waist
    const float EyeEar = 0.7f;           // of the eye's half height: where the ears are widest
    const float EyeLip = 0.97f;          // the ends' radius over the waist
    const float AxeEyeRadius = 1.5f;     // of the haft's radius (the old box was 3.2 wide)
    const float AxeEyeShare = 0.55f;     // of the blade's height: the eye's
    const float AxeBladeRoot = 1.2f;     // of the haft's radius: where the cheeks start, inside the eye so that no seam shows
    const int SquareSides = 4;           // forged spikes and picks: square in section
    const float PollRadius = 0.02f, PollNeck = 0.013f, PollReach = 0.045f; // m: an axe's hammer poll, behind the eye
    const float PollNeckAt = 0.45f, PollHeadAt = 0.8f; // of the poll's reach: where the neck and the head are
    const float HammerNeck = 0.7f;       // of a hammer arm's radius: the neck between the eye and the head
    const float HammerHead = 0.9f;       // of an arm's radius: how long the striking block is
    const float HammerChamfer = 0.85f;   // the face's rim over the arm's radius
    const float HammerCrown = 0.012f;    // m: how far the polished face domes out
    const float HammerFace = 0.6f;       // the crown's top over the arm's radius
    const float HammerEyeTall = 1.3f;    // of the head's thickness: the eye's height
    const float HammerBand = 0.006f;     // m: the Epic band round each neck
    const float LangetRivetSpacing = 0.1f; // m between a langet's two rivets, about its middle
    const float LangetThick = 0.004f;    // m
    const float HalberdBlade = 0.26f;    // m: a halberd's axe blade, top to bottom

    static Material Forged(Kit k) => MetalSurface(Dim(k.Metal, ForgedShade), FlatGloss, k.W.Material == LunarMetal);
    static Material ForgedEdge(Kit k) => MetalSurface(Color.Lerp(k.Metal, Color.white, EdgeLight), EdgeGloss, k.W.Material == LunarMetal);
    // Collars, rivets and inlays: the rarity's first trim (grey iron at Common, gold or silver apart from the metal higher up).
    static Material Fitting(Kit k) => TrimSurface(TrimColors[Mathf.Clamp((int)k.W.Rarity, 0, TrimColors.Length - 1)][0]);

    static Transform Dress(Transform t, Material m)
    {
        t.GetComponent<MeshRenderer>().sharedMaterial = m;
        return t;
    }

    static Mesh Uvs(Mesh m)
    {
        Furniture.BoxProjectUvs(m, ForgedUvMetres);
        return m;
    }

    // One face of four corners, wound so that it looks along outward (the diagonals' cross stays right when two corners meet).
    static void Face(MeshBuilder m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward)
    {
        if (Vector3.Dot(Vector3.Cross(c - a, d - b), outward) < 0) (b, d) = (d, b);
        Tri(m, a, b, c);
        Tri(m, a, c, d);
    }

    const float MinSliver = 1e-14f; // m^4: squared twice-area under which a triangle is a sliver
    // Leaves out the slivers where two corners meet (a bevel's ends at the horns), which would get no normal.
    static void Tri(MeshBuilder m, Vector3 a, Vector3 b, Vector3 c)
    {
        if (Vector3.Cross(b - a, c - a).sqrMagnitude > MinSliver) m.Tri(m.Add(a), m.Add(b), m.Add(c));
    }

    // A forged blade from an outline (round the head's origin, at the haft) whose points first..last are the edge: the body, thinning
    // to where the bevel starts; the bevel, a wedge of its own pulled in towards the origin and narrowing to nothing at the horns;
    // from Epic up, an inlaid line along the seam on both faces.
    static List<(Mesh mesh, Material material)> ForgedParts(Kit k, List<Vector2> outline, IList<float> half, int first, int last, float bevel)
    {
        var body = new List<Vector2>(outline);
        var bodyHalf = new List<float>(half);
        var band = new MeshBuilder();
        int n = last - first;
        var p = new Vector2[n + 1];
        var q = new Vector2[n + 1];
        var qh = new float[n + 1];
        for (int i = 0; i <= n; i++)
        {
            float ramp = Mathf.Clamp01(Mathf.Sin(i / (float)n * Mathf.PI) * BevelRamp);
            p[i] = outline[first + i];
            q[i] = p[i] - p[i].normalized * bevel * ramp;
            qh[i] = Mathf.Lerp(EdgeHalf, BevelHalf, ramp);
            body[first + i] = q[i];
            bodyHalf[first + i] = qh[i];
        }
        Vector3 V(Vector2 xy, float z) => new Vector3(xy.x, xy.y, z);
        for (int i = 0; i < n; i++)
        {
            for (int side = -1; side <= 1; side += 2)
                Face(band, V(q[i], qh[i] * side), V(p[i], EdgeHalf * side), V(p[i + 1], EdgeHalf * side), V(q[i + 1], qh[i + 1] * side), Vector3.forward * side);
            Face(band, V(p[i], -EdgeHalf), V(p[i + 1], -EdgeHalf), V(p[i + 1], EdgeHalf), V(p[i], EdgeHalf), V(p[i] + p[i + 1] - q[i] - q[i + 1], 0));
        }
        var parts = new List<(Mesh, Material)> { (Uvs(Extrude(body, bodyHalf)), Forged(k)), (Uvs(band.Build("Bisel", true)), ForgedEdge(k)) };
        if (k.W.Rarity >= Rarity.Epic && n > 2)
            for (int side = -1; side <= 1; side += 2)
            {
                var seam = new List<Vector3>();
                for (int i = 1; i < n; i++) seam.Add(V(q[i], qh[i] * side));
                parts.Add((Uvs(Tube(seam, InlayRadius, InlayRadius, InlaySides)), Fitting(k)));
            }
        return parts;
    }

    static void Place(Kit k, string name, List<(Mesh mesh, Material material)> parts, Vector3 at, Vector3 euler = default)
    {
        foreach (var (mesh, material) in parts) Dress(k.Mesh(name, mesh, at, Color.white, 0f, euler), material);
    }

    // The eye round a haft along y: faceted, flared at both ends (the ears that hold a head on), flats towards ±x and ±z; radius is
    // a corner's. Rivets on its ±z flats from Uncommon (rivets: false where runes sit there), collars at its ends from Rare.
    static void Eye(Kit k, Vector3 at, float radius, float height, bool rivets = true)
    {
        float e = height / 2;
        var mesh = Lathe(new[] { new Vector2(radius * EyeLip, -e), new Vector2(radius * EyeFlare, -e * EyeEar), new Vector2(radius, 0),
            new Vector2(radius * EyeFlare, e * EyeEar), new Vector2(radius * EyeLip, e) }, EyeSides, true);
        Dress(k.Mesh("Ojo", Uvs(mesh), at, Color.white, 0f, new Vector3(0, EyeSpin, 0)), Forged(k));
        if (rivets && k.W.Rarity >= Rarity.Uncommon)
        {
            float flat = radius * (1 + (EyeFlare - 1) * RivetHeight / EyeEar) * Mathf.Cos(Mathf.PI / EyeSides);
            for (int i = 0; i < 4; i++)
                Dress(k.Ball("Remache", at + new Vector3(0, (i < 2 ? 1 : -1) * e * RivetHeight, (i % 2 == 0 ? 1 : -1) * flat), Vector3.one * RivetRadius * 2, Color.white, 0f), Fitting(k));
        }
        if (k.W.Rarity >= Rarity.Rare)
            for (int end = -1; end <= 1; end += 2)
                Dress(k.Disc("Collar", at + Vector3.up * end * (e - CollarThick / 2), Vector3.up, radius * EyeLip * CollarSwell, CollarThick, Color.white, 0f), Fitting(k));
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
        var heel = new Vector2((crescent ? 0.3f : 0.4f) * d, (crescent ? -0.14f : -0.18f) * h + (bottom + 0.5f * h) * 0.5f);
        if (!symmetric)
        {
            // The beard's throat curves up into the blade (a hooked skegg), more the longer it hangs.
            var tip = outline[outline.Count - 1];
            outline.Add((tip + heel) / 2 + Vector2.up * beard * BeardHook * h);
            half.Add(0.011f);
        }
        outline.Add(heel);
        outline.Add(new Vector2(haft, crescent ? -0.12f * h : -0.2f * h));
        half.AddRange(new[] { 0.011f, 0.014f });
        return (outline, half);
    }

    const int FlangeEdgeLast = 4;  // a flange's outline: points 0..4 are its outer edge, 5 lies against the core
    const float BeardHook = 0.12f; // of the blade's height per unit of beard: how far its throat curves up
    const int AxeEdgeFirst = 2, AxeEdgeLast = 10; // AxeBlade's edge points, between the two cheek points at each end

    static void Axe(Kit k)
    {
        var w = k.W;
        float bottom = HaftBottom(w), top = w.Length + bottom, h = w.HeadSize;
        Haft(k, bottom, top, w.Width, w.GripLength, w.Detail, k.Wood);
        float y = top - h * 0.55f, root = w.Width * AxeBladeRoot;
        var at = new Vector3(0, y, 0);
        Eye(k, at, w.Width * AxeEyeRadius, h * AxeEyeShare);
        bool crescent = w.HeadShape == 1, twin = w.HeadShape == 2;
        var (outline, half) = AxeBlade(h, root, w.Curve, w.Tip, crescent, twin);
        Place(k, "Hoja", ForgedParts(k, outline, half, AxeEdgeFirst, AxeEdgeLast, h * AxeBevelShare), at);
        if (twin)
            Place(k, "Hoja", ForgedParts(k, outline.ConvertAll(p => new Vector2(-p.x, p.y)), half, AxeEdgeFirst, AxeEdgeLast, h * AxeBevelShare), at);
        else if (w.PommelShape == 1)
            Dress(k.Mesh("Pico", Uvs(Lathe(new[] { new Vector2(0.016f, 0), new Vector2(0, h * 0.6f) }, SquareSides, true)), new Vector3(-root, y, 0), Color.white, 0f, new Vector3(0, 0, 90)), Forged(k));
        else if (w.PommelShape == 2)
        {
            float reach = PollReach + w.Width * 0.2f;
            var poll = Lathe(new[] { new Vector2(PollNeck, 0), new Vector2(PollNeck, reach * PollNeckAt), new Vector2(PollRadius, reach * PollHeadAt), new Vector2(PollRadius * HammerChamfer, reach) }, EyeSides, true);
            Dress(k.Mesh("Martillo", Uvs(poll), new Vector3(-root, y, 0), Color.white, 0f, new Vector3(0, 0, 90)), Forged(k));
        }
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
        Dress(k.Disc("Collar", new Vector3(0, y - r * 1.05f, 0), Vector3.up, w.Width * 1.8f, 0.02f, Color.white, 0f), Fitting(k));
        if (w.HeadShape == 0)
        {
            var core = Lathe(new[] { new Vector2(w.Width * 1.5f, -r), new Vector2(r * 0.45f, -r * 0.5f), new Vector2(r * 0.5f, r * 0.3f), new Vector2(r * 0.2f, r * 0.95f), new Vector2(0, r * 1.05f) }, 10, true);
            Dress(k.Mesh("Nucleo", Uvs(core), center, Color.white, 0f), Fitting(k));
            int flanges = 5 + w.Detail;
            var flange = ForgedParts(k, new List<Vector2> { new Vector2(0.2f * r, -0.95f * r), new Vector2(0.75f * r, -0.5f * r), new Vector2(1f * r, 0.1f * r), new Vector2(0.85f * r, 0.65f * r), new Vector2(0.25f * r, 1f * r), new Vector2(0.15f * r, 0) },
                new[] { 0.006f, 0.003f, 0.003f, 0.003f, 0.006f, 0.008f }, 0, FlangeEdgeLast, r * FlangeBevelShare);
            for (int i = 0; i < flanges; i++) Place(k, "Pestaña", flange, center, new Vector3(0, 360f * i / flanges + 15, 0));
        }
        else if (w.HeadShape == 1)
        {
            Dress(k.Ball("Bola", center, Vector3.one * r * 1.6f, Color.white, 0f), Forged(k));
            var spike = Uvs(Lathe(new[] { new Vector2(r * 0.17f, 0), new Vector2(0, r * 0.6f) }, 6, true));
            int spikes = 10 + 2 * w.Detail;
            for (int i = 0; i < spikes; i++)
            {
                // Spread over the sphere (golden-angle spiral).
                float yN = 1 - 2 * (i + 0.5f) / spikes, ring = Mathf.Sqrt(1 - yN * yN), a = i * 2.39996f;
                var dir = new Vector3(ring * Mathf.Cos(a), yN, ring * Mathf.Sin(a));
                Dress(k.Piece("Púa", spike, center + dir * r * 0.72f, Quaternion.FromToRotation(Vector3.up, dir), Vector3.one, Color.white, 0f), ForgedEdge(k));
            }
        }
        else
        {
            // A forged hammer: a faceted eye, octagonal arms necked behind square-ish heads, polished crowned faces; or one arm and a pick.
            float span = r * (great ? 2.8f : 2.2f), thick = r * (great ? 1.4f : 1.1f);
            bool pick = !great && w.PommelShape == 1;
            float corner = thick / 2 / Mathf.Cos(Mathf.PI / EyeSides); // flats at the old box's faces, where the runes sit
            Eye(k, center, corner, thick * HammerEyeTall, false);
            float arm = pick ? span * 0.5f : span / 2;
            var body = Uvs(Lathe(new[] { new Vector2(corner * HammerNeck, 0), new Vector2(corner * HammerNeck, arm * 0.45f), new Vector2(corner, arm - corner * HammerHead),
                new Vector2(corner, arm - HammerCrown), new Vector2(corner * HammerChamfer, arm) }, EyeSides, true));
            var face = Uvs(Lathe(new[] { new Vector2(corner * HammerChamfer, arm), new Vector2(corner * HammerFace, arm + HammerCrown) }, EyeSides, true));
            var spin = Quaternion.Euler(0, EyeSpin, 0);
            for (int side = pick ? 1 : -1; side <= 1; side += 2)
            {
                var turn = Quaternion.Euler(0, 0, -90 * side) * spin; // the lathe's +y out along side * x
                Dress(k.Piece("Cabeza", body, center, turn, Vector3.one, Color.white, 0f), Forged(k));
                Dress(k.Piece("Cara", face, center, turn, Vector3.one, Color.white, 0f), ForgedEdge(k));
                if (k.W.Rarity >= Rarity.Epic)
                    Dress(k.Disc("Banda", center + Vector3.right * side * arm * 0.45f, Vector3.right, corner * HammerNeck * CollarSwell, HammerBand, Color.white, 0f), Fitting(k));
            }
            if (pick)
                Dress(k.Mesh("Pico", Uvs(Lathe(new[] { new Vector2(thick * 0.4f, 0), new Vector2(0, span * 0.6f) }, SquareSides, true)), center + Vector3.left * span * 0.1f, Color.white, 0f, new Vector3(0, 0, 90)), Forged(k));
        }
        if (w.Tip > 0.5f && w.HeadShape != 1)
            Dress(k.Mesh("Punta", Uvs(Lathe(new[] { new Vector2(r * 0.18f, 0), new Vector2(0, r * 0.9f) }, SquareSides, true)), center + Vector3.up * r * (w.HeadShape == 2 ? 0.5f : 0.95f), Color.white, 0f), ForgedEdge(k));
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
            var (outline, half) = AxeBlade(HalberdBlade, w.Width * 1.2f, 0.4f, 0, true, true);
            Place(k, "Hacha", ForgedParts(k, outline, half, AxeEdgeFirst, AxeEdgeLast, HalberdBlade * AxeBevelShare), new Vector3(0, headY + 0.02f, 0));
            Dress(k.Mesh("Gancho", Uvs(Extrude(new[] { new Vector2(-w.Width, 0.03f), new Vector2(-0.07f, 0.05f), new Vector2(-0.14f, 0.12f), new Vector2(-0.09f, 0.02f), new Vector2(-w.Width, -0.02f) },
                new[] { 0.01f, 0.006f, 0.002f, 0.006f, 0.01f })), new Vector3(0, headY + 0.02f, 0), Color.white, 0f), Forged(k));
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
        // Langets: by the spear's detail, and always on a halberd (they keep its head from being cut off), riveted through the haft.
        if (w.Detail == 2 || w.HeadShape == 2)
            for (int side = -1; side <= 1; side += 2)
            {
                Dress(k.Box("Langet", new Vector3(0, top - 0.2f, side * w.Width), new Vector3(0.012f, 0.32f, LangetThick), Color.white, 0f), Forged(k));
                for (int i = -1; i <= 1; i += 2)
                    Dress(k.Ball("Remache", new Vector3(0, top - 0.2f + i * LangetRivetSpacing, side * (w.Width + LangetThick / 2)), Vector3.one * RivetRadius * 2, Color.white, 0f), Fitting(k));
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
    const float BowBrace = 0.115f; // of the bow's length: grip to string at rest
    static void Bow(Kit k)
    {
        var w = k.W;
        float half = w.Length / 2, g = w.GripLength;
        // The limbs come back to the string and no further: the string stands clear of the grip (BowBrace of the length), and a
        // recurve only straightens at its tips. Curled past it, they crossed the string and it ran through the fist (2026-12-28).
        float turn = w.HeadShape == 0 ? 0f : w.HeadShape == 2 ? 0.34f : 0.2f;
        float depth = Mathf.Max(w.Curve * 0.55f, BowBrace) * w.Length / (1f - turn), curl = turn * depth;
        float lift = BowLift(w);
        // The string is always on +x: the archer's side; every hold counts on it.
        var limb = new List<Vector3>();
        var radius = new List<float>();
        for (int i = 0; i <= 12; i++)
        {
            float s = i / 12f, end = Mathf.Max(0, (s - 0.68f) / 0.32f);
            limb.Add(new Vector3(depth * Mathf.Pow(s, 1.6f) - curl * end * end, g / 2 + s * (half - g / 2), 0));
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

    // ---------- Fists ----------

    // A pair of sculpted Brawler weapons (knuckle-dusters, plated gauntlets or claws) loaded from Blender FBX
    // (herramientas/blender/armas_luchador.py) with procedural material/rarity/effect tinting and code fallback.
    static void Gauntlets(Kit k)
    {
        var w = k.W;
        string baseName = w.Type switch
        {
            WeaponType.Claws => "garras",
            WeaponType.Gauntlets => "guantelete",
            _ => "nudillos",
        };
        int tier = w.Rarity >= Rarity.Epic ? 2 : w.Rarity >= Rarity.Uncommon ? 1 : 0;
        var prefab = Resources.Load<GameObject>($"Modelos/Armas/Luchador/{baseName}_v{tier}");
        if (prefab != null)
        {
            float sizeScale = Mathf.Clamp(w.Width / 0.11f, 0.85f, 1.25f);
            float lenScale = Mathf.Clamp(1f + (w.Length - 0.18f) * 0.6f, 0.88f, 1.22f);
            for (int side = -1; side <= 1; side += 2)
            {
                var inst = Object.Instantiate(prefab, k.Root, false);
                inst.name = side < 0 ? "LuchadorIzq" : "LuchadorDer";
                inst.transform.localPosition = new Vector3(side * 0.115f, -0.02f, 0f);
                inst.transform.localRotation = Quaternion.Euler(-90f, 0f, side * 6f);
                inst.transform.localScale = new Vector3(side * sizeScale, sizeScale, sizeScale * lenScale);
                TintBrawlerInstance(inst, k);
            }
            for (int i = 0; i < k.Runes; i++)
            {
                float x = (i % 2 == 0 ? -1 : 1) * 0.115f + (i / 2 - 0.5f) * 0.025f;
                k.Rune(i, new Vector3(x, 0.04f, -0.035f), 0.015f);
            }
            return;
        }
        // Fallback procedural code geometry if FBX is missing.
        for (int side = -1; side <= 1; side += 2) Fist(k, new Vector3(side * 0.11f, -0.04f, 0), side);
        for (int i = 0; i < k.Runes; i++)
        {
            float x = (i % 2 == 0 ? -1 : 1) * 0.11f + (i / 2 - 0.5f) * 0.025f;
            k.Rune(i, new Vector3(x, -0.04f - k.W.Length * 0.5f, -0.04f), 0.018f);
        }
    }

    static void TintBrawlerInstance(GameObject root, Kit k)
    {
        var trims = TrimColors[Mathf.Clamp((int)k.W.Rarity, 0, TrimColors.Length - 1)];
        var trim = trims[Mathf.Abs(k.W.BlueprintSeed) % trims.Length];
        var gem = k.GemColor;
        var gemGlow = k.GemGlow ?? Color.black;
        var renderers = root.GetComponentsInChildren<Renderer>(true);
        for (int r = 0; r < renderers.Length; r++)
        {
            var rend = renderers[r];
            var mats = rend.sharedMaterials;
            var outMats = new Material[mats.Length];
            for (int i = 0; i < mats.Length; i++)
            {
                string key = mats[i] ? mats[i].name : "";
                int inst = key.IndexOf(" (Instance)");
                if (inst >= 0) key = key.Substring(0, inst);
                outMats[i] = key switch
                {
                    "metal" => MetalSurface(Dim(k.Metal, FlatShade), FlatGloss, k.W.Material == LunarMetal),
                    "filo" => MetalSurface(Color.Lerp(k.Metal, Color.white, EdgeLight), EdgeGloss, k.W.Material == LunarMetal),
                    "adorno" => TrimSurface(trim),
                    "cuero" => LeatherSurface(LeatherColors[Mathf.Abs(k.W.BlueprintSeed / 7) % LeatherColors.Length]),
                    "gema" => MaterialFor(gem, 0.1f, gemGlow, false),
                    _ => MaterialFor(k.Metal, 0.85f, Color.black, false),
                };
            }
            rend.sharedMaterials = outMats;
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
        k.Piece("Lomo", cylinder, new Vector3(0, mid, 0), Quaternion.identity, new Vector3(T * GrimoireSpineOut * 2, H / 2, T), cover, 0f);
        var rib = Dim(cover, 0.6f);
        for (int i = 1; i <= 4; i++) k.Box("Nervio", new Vector3(-T * GrimoireRibOut, bottom + H * i / 5, 0), new Vector3(GrimoireRibHalf * 2, 0.01f, T * 0.85f), rib, 0f);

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
