using System;
using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;

// The mage's hat (herramientas/blender/sombrero_mago.py), the cloth head piece: its colours and ornaments by rarity and seed, and
// the hair gathered under it (sombrero_mago.tuck_hair).
public sealed partial class HeavyArmour
{
    public const string HatPiece = "sombrero_mago";
    public const string StrawHatPiece = "sombrero_paja", KnitCapPiece = "sombrero_gorro"; // civil hats, in the mage hat's frame
    const string HatOrnaments = "sombrero_adornos"; // the metal: its own mesh in the hat's file
    public static bool IsCivilHat(string renderer) => renderer.StartsWith(StrawHatPiece, StringComparison.Ordinal) || renderer.StartsWith(KnitCapPiece, StringComparison.Ordinal);
    public static bool IsHat(string renderer) => renderer.StartsWith(HatPiece, StringComparison.Ordinal) || renderer.StartsWith(HatOrnaments, StringComparison.Ordinal);

    // ---------- Colours ----------

    // sombrero_mago.py's palettes (sRGB). The base maps are grey: a tint is the colour over that grey (the seam's: over its cloth's).
    static readonly Color[] HatFelts = { new Color(0.155f, 0.105f, 0.235f), new Color(0.215f, 0.085f, 0.125f), new Color(0.085f, 0.165f, 0.150f),
        new Color(0.135f, 0.125f, 0.145f), new Color(0.255f, 0.135f, 0.205f), new Color(0.205f, 0.145f, 0.095f) }; // plum, wine, forest, charcoal, berry, tobacco
    static readonly Color[] HatLinings = { new Color(0.70f, 0.20f, 0.38f), new Color(0.74f, 0.50f, 0.17f), new Color(0.16f, 0.45f, 0.45f), new Color(0.45f, 0.22f, 0.58f), new Color(0.60f, 0.14f, 0.14f) };
    static readonly Color[] HatRibbons = { new Color(0.66f, 0.50f, 0.27f), new Color(0.45f, 0.14f, 0.24f), new Color(0.62f, 0.62f, 0.66f), new Color(0.28f, 0.20f, 0.36f) };
    static readonly Color HatNight = new Color(0.085f, 0.110f, 0.270f), HatGoldRibbon = new Color(0.72f, 0.56f, 0.30f); // the archmage's
    static readonly Color HatWorn = new Color(0.36f, 0.32f, 0.27f); // what plain hats fade to
    const float HatFadeCommon = 0.55f, HatFadeUncommon = 0.25f;
    const float HatMapGrey = 0.62f, HatSeamGrey = 0.473f; // the base maps' grey (the seam's cloth: 0.62 x 0.55^(1/2.2))
    static readonly Color HatSilver = Color.white, HatOldGold = new Color(0.947f, 0.718f, 0.366f), HatGold = new Color(1f, 0.74f, 0.32f); // over the silver map
    const int HatSeedMix = 0x1E3779B1; // neighbouring seeds drew the same colours
    const int HatOldGoldOneIn = 3; // a Rare one's ornaments are old gold once in this many

    public readonly struct HatLook
    {
        public readonly Color Felt, Lining, Ribbon, Metal;
        public readonly bool Ornaments;

        public HatLook(Color felt, Color lining, Color ribbon, Color metal, bool ornaments)
        {
            Felt = felt;
            Lining = lining;
            Ribbon = ribbon;
            Metal = metal;
            Ornaments = ornaments;
        }
    }

    // shortcut: one model for every rarity (the Rare one); Common and Uncommon go plain and faded until theirs are made, Epic and
    // up in night blue and gold.
    public static HatLook HatLookOf(Rarity rarity, int seed)
    {
        var r = new System.Random(unchecked(seed * HatSeedMix));
        Color felt = HatFelts[r.Next(HatFelts.Length)], lining = HatLinings[r.Next(HatLinings.Length)], ribbon = HatRibbons[r.Next(HatRibbons.Length)];
        if (rarity >= Rarity.Epic) return new HatLook(HatNight, lining, HatGoldRibbon, HatGold, true);
        var metal = r.Next(HatOldGoldOneIn) == 0 ? HatOldGold : HatSilver;
        float fade = rarity == Rarity.Common ? HatFadeCommon : rarity == Rarity.Uncommon ? HatFadeUncommon : 0f;
        Color Fade(Color c) => Color.Lerp(c, HatWorn, fade);
        return new HatLook(Fade(felt), Fade(lining), Fade(ribbon), metal, rarity >= Rarity.Rare);
    }

    // The worn hat in its piece's colours; on the plain rarities the ornaments go. After Equip.
    public void DyeHat(GearItem hat)
    {
        var look = HatLookOf(hat.Rarity, hat.Seed);
        var block = new MaterialPropertyBlock();
        foreach (var smr in renderers.FindAll(r => r != null && IsHat(r.name)))
        {
            if (!look.Ornaments && smr.name.StartsWith(HatOrnaments, StringComparison.Ordinal))
            {
                renderers.Remove(smr);
                DestroyNow(smr.gameObject);
                continue;
            }
            var mats = smr.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                string part = mats[i] != null ? mats[i].name : "";
                block.SetColor(BaseColorId, part.Contains("metal") ? look.Metal : part.Contains("forro") ? Over(look.Lining, HatMapGrey)
                    : part.Contains("cinta") ? Over(look.Ribbon, HatMapGrey) : Over(look.Felt, part.Contains("costura") ? HatSeamGrey : HatMapGrey));
                smr.SetPropertyBlock(block, i);
            }
        }
    }

    // ---------- Hair under the hat ----------

    // The hat's frame (sombrero_mago.Head): the middle of the band over the Head joint (x, back, up, m) by sex, tilted back.
    static readonly Vector3 HatBandFemale = new Vector3(0f, 0.006f, 0.1333f), HatBandMale = new Vector3(0f, 0.005f, 0.1384f);
    const float HatTilt = 5f; // deg
    // sombrero_mago.py HAIR and the hat's sizes (m).
    const float HatThick = 0.0034f, HatFacingTop = 0.088f; // felt and lining; the facing goes up to here inside, over it the felt is one sheet
    const float HatHairMargin = 0.0055f, HatHairFlare = 1.1f, HatHairFlareFrom = 0.004f, HatHairPress = 0.009f, HatHairPressShare = 0.75f;
    const float HatHairSkin = 0.0008f, HatHairLeast = 0.0015f; // off the skin, and at least this much room
    const float HatHairNear = 0.030f, HatHairFarther = 0.060f; // past the band: nearer hair goes into the crown, further hair under the brim
    const float HatHairRoot = 0.004f, HatHairTail = 0.030f, HatHairDrop = 0.11f, HatHairHigh = 0.125f, HatHairHighSoft = 0.02f;
    const float HatGrazeShare = 0.12f, HatRootShare = 0.2f;
    const float HatRuleDepth = 0.10f, HatBrimReach = 0.02f;
    const int HatHairSmooth = 8, HatHairPulls = 40, HatHairPullsDown = 14;
    const float HatPullIn = 0.97f, HatPullUnder = 0.003f, HatPullDown = 0.002f;
    const int BunLocks = 8;
    const float BunOut = 0.015f, BunTop = 0.080f, BunSpan = 0.8f, BunRoot = 0.012f;
    const int HatBearings = 72, HatRows = 15, HatFloorRows = 20, HatBrimSteps = 24;
    const float HatRowStep = 0.01f, HatFirstRow = 0.004f, HatFloorFrom = -0.09f, HatFloorTo = 0.10f, HatBrimStep = 0.008f, HatRay = 0.4f;
    const float HatPinFrom = -0.02f; // hair joints over this height stay at rest

    // What the hat and the head leave the hair, by bearing.
    sealed class HatSpace
    {
        public readonly float[,] Inner = new float[HatBearings, HatRows], Floor = new float[HatBearings, HatFloorRows], Under = new float[HatBearings, HatBrimSteps];
        public readonly float[] Width = new float[HatBearings];

        static float At(float[,] t, float bearing, float row)
        {
            float x = Mathf.Repeat(bearing / (2f * Mathf.PI), 1f) * HatBearings;
            int i = (int)x % HatBearings, k = (i + 1) % HatBearings;
            float y = Mathf.Clamp(row, 0f, t.GetLength(1) - 1.001f), u = x - (int)x;
            int j = (int)y;
            return Mathf.Lerp(Mathf.Lerp(t[i, j], t[k, j], u), Mathf.Lerp(t[i, j + 1], t[k, j + 1], u), y - j);
        }

        public float Crown(float a, float h) => At(Inner, a, h / HatRowStep);
        public float Band(float a) => At(Inner, a, 0f) + HatThick;
        public float Skin(float a, float h) => At(Floor, a, (h - HatFloorFrom) / (HatFloorTo - HatFloorFrom) * (HatFloorRows - 1));
        public float Brim(float a, float r) => At(Under, a, (r - Band(a)) / HatBrimStep);

        public float BrimWidth(float a)
        {
            float x = Mathf.Repeat(a / (2f * Mathf.PI), 1f) * HatBearings;
            return Mathf.Lerp(Width[(int)x % HatBearings], Width[((int)x + 1) % HatBearings], x - (int)x);
        }
    }

    static float HatBearing(Vector3 p) => Mathf.Atan2(p.x, -p.y);
    static float FlatRadius(Vector3 p) => Mathf.Sqrt(p.x * p.x + p.y * p.y);

    static HatSpace MeasureHat(Collider shell, Collider skull)
    {
        var s = new HatSpace();
        float skinRow = (HatFloorTo - HatFloorFrom) / (HatFloorRows - 1);
        for (int i = 0; i < HatBearings; i++)
        {
            float a = 2f * Mathf.PI * i / HatBearings;
            var d = new Vector3(Mathf.Sin(a), -Mathf.Cos(a), 0f);
            for (int j = 0; j < HatRows; j++)
            {
                float h = Mathf.Max(j * HatRowStep, HatFirstRow);
                bool hit = shell.Raycast(new Ray(new Vector3(0f, 0f, h), d), out var at, HatRay);
                s.Inner[i, j] = hit ? at.distance - (h > HatFacingTop ? HatThick : 0f) : s.Inner[i, Mathf.Max(j - 1, 0)];
            }
            for (int j = 0; j < HatFloorRows; j++)
                s.Floor[i, j] = skull.Raycast(new Ray(new Vector3(0f, 0f, HatFloorFrom + j * skinRow) + d * HatRay, -d), out var at, HatRay) ? HatRay - at.distance : 0f;
            float band = s.Inner[i, 0] + HatThick;
            for (int j = 0; j < HatBrimSteps; j++)
            {
                float r = Mathf.Max(j * HatBrimStep, HatFirstRow);
                if (shell.Raycast(new Ray(d * (band + r) - Vector3.forward * HatRay, Vector3.forward), out var at, 2f * HatRay))
                {
                    s.Under[i, j] = at.distance - HatRay;
                    s.Width[i] = r;
                }
                else s.Under[i, j] = s.Under[i, Mathf.Max(j - 1, 0)]; // past its edge: the edge's
            }
        }
        return s;
    }

    // Where the hat lets a point of hair be: radii pressed between the skin and the cloth, not cut, and nothing over the brim's
    // underside.
    static Vector3 HatRule(Vector3 p, HatSpace s)
    {
        float a = HatBearing(p), r = FlatRadius(p), band = s.Band(a), r2 = r;
        float cap = p.z >= 0f ? s.Crown(a, p.z) - HatHairMargin : band - HatThick - HatHairMargin + HatHairFlare * Mathf.Max(-p.z - HatHairFlareFrom, 0f);
        float low = Mathf.Min(s.Skin(a, p.z) + HatHairSkin, cap - HatHairLeast);
        float k = Mathf.Min(HatHairPress, (cap - low) * HatHairPressShare); // the outer part of the gap takes everything past it
        float x = r - (cap - k);
        if (x > 0f && p.z > -HatRuleDepth) r2 = Mathf.Lerp(r, cap - k * Mathf.Exp(-x / k), Ramp(HatHairFarther, HatHairNear, r - band));
        float f = r2 / Mathf.Max(r, 1e-9f);
        p.x *= f;
        p.y *= f;
        float top = s.Brim(a, r2) - HatHairMargin;
        if (r2 > band - HatThick - HatHairMargin && p.z > top && r2 < band + s.BrimWidth(a) + HatBrimReach) p.z = top;
        if (p.z > HatHairHigh && FlatRadius(p) < band) p.z = HatHairHigh + HatHairHighSoft * (1f - Mathf.Exp(-(p.z - HatHairHigh) / HatHairHighSoft));
        return p;
    }

    // Hair under the hat, once when it goes on, on the hair's bind pose in the hat's frame (sombrero_mago.tuck_hair): a bun comes
    // down whole under the brim, and so does a lock that stands out over it; the rest goes into the crown or under the brim, evened
    // along the strands; what still crosses the cloth is pulled in.
    // shortcut: a later SetHair shows the hair untucked (equip again), as TuckHair.
    // The tucked places are kept by hairstyle, hat and head shape (TuckKey): solving them takes 16-132 ms.
    // band, tilt: another head piece's frame (the archer's cap); null: the mage hat's.
    void TuckHairUnderHat(SkinnedMeshRenderer hat, Vector3? band = null, float tilt = HatTilt)
    {
        var clock = System.Diagnostics.Stopwatch.StartNew();
        var hair = body.HairRenderer;
        var skin = body.SkinRenderer;
        var headBone = body.Bone("Head");
        if (hair == null || hair.sharedMesh == null || headBone == null) return;
        if (!TryBlenderFrame(out var toBlender, out _, out _) || !TryBind(skin, "Head", out var skinToHead)
            || !TryBind(hair, "Head", out var hairToHead) || !TryBind(hat, "Head", out var hatToHead))
        {
            Debug.LogWarning("HeavyArmour: no Head bind pose to tuck the hair under the hat.");
            return;
        }
        Vector3 centre = BlenderHead + (band ?? (body.Female ? HatBandFemale : HatBandMale));
        var headToHat = Matrix4x4.Rotate(Quaternion.AngleAxis(tilt,Vector3.right)) * Matrix4x4.Translate(-centre) * toBlender * skinToHead.inverse;
        var hairToHat = headToHat * hairToHead;
        string key = TuckKey(hair.sharedMesh, hat.sharedMesh, skin);
        if (!HatTucks.TryGetValue(key, out var tuck))
        {
            if (HatTucks.Count >= HatTucksKept) HatTucks.Clear();
            HatTucks[key] = tuck = SolveHatTuck(hat, hair, skin, headBone, headToHat, hatToHead, skinToHead, hairToHat);
            HatTucksSolved++;
        }
        HatCrossings = tuck.crossings;
        var mesh = Instantiate(hair.sharedMesh);
        mesh.name = hair.sharedMesh.name + " (tucked)";
        mesh.vertices = tuck.verts;
        mesh.RecalculateBounds();
        var spring = hair.GetComponent<HairSpring>();
        if (spring != null) spring.PinJoints(p => headToHat.MultiplyPoint3x4(headBone.InverseTransformPoint(p)).z > HatPinFrom);
        hoodedHair = hair;
        untuckedHair = hair.sharedMesh;
        hair.sharedMesh = tuckedHair = mesh;
        HoodTuckMs = (float)clock.Elapsed.TotalMilliseconds;
    }

    const int HatTucksKept = 64; // each about 100 KB; all dropped past this many
    const float HatTuckShapeStep = 20f; // blend shape percent: head shapes closer than this share their hair
    // shortcut: the shapes that reach the hat's band (the skull under it); another that did would need adding here.
    static readonly string[] HatTuckShapes = { "Face_", "Cheeks_", "Ears_", "Brows_", "Eyes_" };
    static readonly Dictionary<string, (Vector3[] verts, int crossings)> HatTucks = new Dictionary<string, (Vector3[], int)>();
    public static int HatTucksSolved { get; private set; }

    static string TuckKey(Mesh hair, Mesh hat, SkinnedMeshRenderer skin)
    {
        var key = new System.Text.StringBuilder($"{hair.name.Replace(HumanBody.TonedHairSuffix, "")}|{hair.vertexCount}|{hat.name}");
        var mesh = skin.sharedMesh;
        for (int i = 0; i < mesh.blendShapeCount; i++)
        {
            float w = skin.GetBlendShapeWeight(i);
            if (Mathf.Abs(w) < 1f) continue;
            string shape = mesh.GetBlendShapeName(i);
            if (Array.Exists(HatTuckShapes, p => shape.StartsWith(p, StringComparison.Ordinal))) key.Append('|').Append(shape).Append(Mathf.RoundToInt(w / HatTuckShapeStep));
        }
        return key.ToString();
    }

    (Vector3[] verts, int crossings) SolveHatTuck(SkinnedMeshRenderer hat, SkinnedMeshRenderer hair, SkinnedMeshRenderer skin, Transform headBone,
        Matrix4x4 headToHat, Matrix4x4 hatToHead, Matrix4x4 skinToHead, Matrix4x4 hairToHat)
    {
        bool backfaces = Physics.queriesHitBackfaces;
        Physics.queriesHitBackfaces = true;
        MeshCollider shell = null, skull = null;
        try
        {
            shell = RestCollider(0, Mapped(hat.sharedMesh.vertices, headToHat * hatToHead), new List<int>(hat.sharedMesh.triangles));
            var weights = skin.sharedMesh.boneWeights;
            int head = Array.IndexOf(skin.bones, headBone);
            var tris = skin.sharedMesh.triangles;
            var onHead = new List<int>();
            for (int t = 0; t < tris.Length; t += 3)
                if (weights[tris[t]].boneIndex0 == head && weights[tris[t + 1]].boneIndex0 == head && weights[tris[t + 2]].boneIndex0 == head)
                    for (int e = 0; e < 3; e++) onHead.Add(tris[t + e]);
            skull = RestCollider(1, Mapped(ShapedVertices(skin), headToHat * skinToHead), onHead);
            Physics.SyncTransforms();
            var space = MeasureHat(shell, skull);

            var strands = new Strands(hair.sharedMesh, hairToHat);
            var rest = strands.Rest;
            int n = rest.Count;
            var q = LowerUnderBrim(strands, hair.sharedMesh, space);
            var d = new Vector3[n];
            var moved = new bool[n];
            for (int i = 0; i < n; i++)
            {
                d[i] = HatRule(q[i], space) - rest[i];
                moved[i] = d[i].sqrMagnitude > 1e-10f;
            }
            strands.Even(d, moved, HatHairSmooth);
            for (int i = 0; i < n; i++) q[i] = HatRule(rest[i] + d[i], space);

            var check = new List<(int a, int b)>(strands.Edges);
            for (int r = 0; r < HatHairPulls && check.Count > 0; r++)
            {
                var bad = new HashSet<int>();
                foreach (var (a, b) in check)
                    if (Crosses(shell, q[a], q[b])) { bad.Add(a); bad.Add(b); }
                foreach (int i in bad)
                {
                    float bearing = HatBearing(q[i]), radius = FlatRadius(q[i]);
                    if (radius < space.Band(bearing) + HatBrimReach)
                    {
                        float f = Mathf.Max(radius * HatPullIn, Mathf.Min(space.Skin(bearing, q[i].z) + HatHairSkin, radius)) / Mathf.Max(radius, 1e-9f);
                        q[i].x *= f;
                        q[i].y *= f;
                    }
                    else q[i].z -= HatPullUnder;
                    if (r > HatHairPullsDown) q[i].z -= HatPullDown; // long triangles over the band's edge
                }
                check = check.FindAll(e => bad.Contains(e.a) || bad.Contains(e.b));
            }
            int crossings = 0;
            foreach (var (a, b) in strands.Edges) if (Crosses(shell, q[a], q[b])) crossings++;

            var back = hairToHat.inverse;
            var verts = new Vector3[strands.Of.Length];
            for (int i = 0; i < verts.Length; i++) verts[i] = back.MultiplyPoint3x4(q[strands.Of[i]]);
            return (verts, crossings);
        }
        finally
        {
            Physics.queriesHitBackfaces = backfaces;
            if (shell != null) FreeShell(shell);
            if (skull != null) FreeShell(skull);
        }
    }

    public int HatCrossings { get; private set; } // hair edges still through the hat's cloth when it was put on

    static List<Vector3> Mapped(Vector3[] v, Matrix4x4 m)
    {
        var l = new List<Vector3>(v.Length);
        foreach (var p in v) l.Add(m.MultiplyPoint3x4(p));
        return l;
    }

    // Buns, and locks standing out over the brim, brought down under it whole.
    static Vector3[] LowerUnderBrim(Strands strands, Mesh hair, HatSpace s)
    {
        var rest = strands.Rest;
        var q = rest.ToArray();
        var locks = strands.Locks();
        float Out(int i) => FlatRadius(rest[i]) - s.Band(HatBearing(rest[i])); // past the band
        float OverBrim(int i) => rest[i].z - (s.Brim(HatBearing(rest[i]), FlatRadius(rest[i])) - HatHairMargin);

        // A bun: many narrow locks from one root low on the head, each standing out of it (welded, the root makes them one).
        var bun = new HashSet<int>();
        var roots = new List<(Vector3 root, List<List<int>> locks)>();
        foreach (var l in strands.Pieces(hair))
        {
            int high = l[0];
            float from = float.PositiveInfinity, to = float.NegativeInfinity, a0 = HatBearing(rest[l[0]]);
            foreach (int i in l)
            {
                if (rest[i].z > rest[high].z) high = i;
                float x = Mathf.Repeat(HatBearing(rest[i]) - a0 + Mathf.PI, 2f * Mathf.PI);
                from = Mathf.Min(from, x);
                to = Mathf.Max(to, x);
            }
            if (rest[high].z > BunTop || to - from > BunSpan || Quantile(l.ConvertAll(Out), 0.5f) < BunOut) continue;
            int same = roots.FindIndex(g => (g.root - rest[high]).magnitude < BunRoot);
            if (same >= 0) roots[same].locks.Add(l);
            else roots.Add((rest[high], new List<List<int>> { l }));
        }
        foreach (var (_, group) in roots)
        {
            if (group.Count < BunLocks) continue;
            float down = 0f;
            foreach (var l in group)
                foreach (int i in l)
                    if (Out(i) > 0f) down = Mathf.Max(down, OverBrim(i));
            down = Mathf.Min(down, HatHairDrop);
            foreach (var l in group)
                foreach (int i in l)
                {
                    q[i].z -= down;
                    bun.Add(i);
                }
        }
        foreach (var l in locks)
        {
            if (l.Exists(bun.Contains)) continue;
            float most = 0f;
            int over = 0;
            foreach (int i in l)
            {
                float x = Out(i), e;
                if (x <= HatHairTail || x > s.BrimWidth(HatBearing(rest[i])) + HatBrimReach || (e = OverBrim(i)) <= 0f) continue;
                over++;
                most = Mathf.Max(most, e);
            }
            // A lock that grazes the brim, or a spike rooted on the head, is the cap of hair itself (lowered, it bared the nape).
            if (over == 0 || over < HatGrazeShare * l.Count || Quantile(l.ConvertAll(Out), HatRootShare) < HatHairRoot) continue;
            foreach (int i in l) q[i].z -= Mathf.Min(most, HatHairDrop);
        }
        return q;
    }

    static float Quantile(List<float> v, float share)
    {
        v.Sort();
        float x = share * (v.Count - 1);
        int i = (int)x;
        return Mathf.Lerp(v[i], v[Mathf.Min(i + 1, v.Count - 1)], x - i);
    }
}
