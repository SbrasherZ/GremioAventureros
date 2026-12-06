using System;
using System.Collections.Generic;
using UnityEngine;

// Civil gloves, arm warmers and detached sleeves: a layer painted by AnimeToon on the arm skin (paint.z is the arm
// position: 0 shoulder, 1 wrist, more on the hand; UV5.x the finger weight), plus a skinned mesh per arm with the
// band on the top edge and the parts (finger loop, metal hoops, straps and buckles, ruffle, wings, studs), each
// vertex anchored on the skin vertex under it like the stockings' parts.
public sealed partial class HumanBody
{
    const float GloveBandFlag = 10f; // UV5.w: glove band ring (_ArmWearBandColor); AnimeToon: 10 and up are gloves
    const float GloveMetalFlag = 11f; // hoops, buckles, studs (_ArmWearMetalColor)
    const float GloveTrimFlag = 12f; // ruffle, wings (_ArmWearTrimColor)
    const float GloveLeatherFlag = 13f; // straps (_ArmWearLeatherColor)
    const float GloveFingersAll = 10f; // shape.y past any arm position: the glove runs on over the hand
    public const float GlovePointHalfWidth = 0.05f; // back-of-hand point: half width at the wrist (m; 3.5 cm left the wrist bare on the little finger side)
    const int GloveSectionBins = 48; // samples round the arm for the hoops
    const float GloveSectionSlab = 0.012f; // skin within this of a hoop's plane shapes it (m)
    const float GloveSectionSlabMax = 0.05f;
    const float GloveFingerSlab = 0.008f; // the hand has few vertices
    const float GloveOutlierShare = 1.35f; // a sample may stand at most this share of the median radius...
    const float GloveOutlierSlack = 0.004f; // ...plus this (m), or it is dropped (armpit, chest)
    const float GloveGap = 0.0005f; // hoops start this far off the skin (m)
    const float GloveBandWidth = 0.012f; // band ring on the top edge (m)
    const float GloveBandThickness = 0.0015f;
    const float GloveLoopAt = 0.4f; // finger loop: share of the middle finger's first phalanx
    const float GloveLoopWidth = 0.003f;
    const float GloveLoopThickness = 0.0012f;
    const float GloveRingWidth = 0.005f; // metal hoops (m)
    const float GloveRingThickness = 0.003f;
    const float GloveRingSpacing = 0.025f;
    const float GloveStrapWidth = 0.022f; // leather straps (m; the stockings' buckle is 3 cm tall)
    const float GloveStrapThickness = 0.0025f;
    const float GloveStrapFirst = 0.93f; // first strap at this arm position, the next ones up the forearm
    const float GloveStrapSpacing = 0.05f; // (m)
    const float GloveStudAt = 0.97f; // studs round the wrist (arm position)
    const int GloveStuds = 8;
    const float GloveStudRadius = 0.003f;
    const float GloveWingAt = 0.95f; // wings on the outside of the wrist (arm position)
    const float GloveWingLength = 0.06f; // sweeps back towards the elbow (m)
    const float GloveWingHeight = 0.04f; // stands out from the wrist (m)
    const float GloveWingThickness = 0.0008f;
    static readonly Color GloveGold = new Color(0.95f, 0.75f, 0.30f, 1f);
    static readonly Color GloveBrown = new Color(0.30f, 0.18f, 0.10f, 1f);

    // An angel wing from its root on the wrist: x back along the arm, y out from the skin (feathered lower edge).
    static readonly Vector2[] AngelWingOutline =
    {
        new Vector2(0.00f, 0.10f), new Vector2(0.10f, 0.55f), new Vector2(0.30f, 0.90f), new Vector2(0.55f, 1.00f),
        new Vector2(0.85f, 0.92f), new Vector2(1.00f, 0.75f), new Vector2(0.80f, 0.62f), new Vector2(0.88f, 0.48f),
        new Vector2(0.65f, 0.40f), new Vector2(0.70f, 0.25f), new Vector2(0.45f, 0.20f), new Vector2(0.45f, 0.05f),
        new Vector2(0.15f, 0.00f),
    };

    static readonly Dictionary<bool, ArmMetrics> SharedArmMetrics = new Dictionary<bool, ArmMetrics>();
    static readonly Dictionary<string, Mesh> SharedGloveMeshes = new Dictionary<string, Mesh>();
    static readonly int ArmWearAxisLId = Shader.PropertyToID("_ArmWearAxisL");
    static readonly int ArmWearAxisRId = Shader.PropertyToID("_ArmWearAxisR");
    static readonly int ArmWearDirLId = Shader.PropertyToID("_ArmWearDirL");
    static readonly int ArmWearDirRId = Shader.PropertyToID("_ArmWearDirR");
    static readonly GloveSideIds[] GloveSideProps = { new GloveSideIds(""), new GloveSideIds("R") };

    GloveLook gloveLeft;
    GloveLook gloveRight;
    readonly StockingRingSlot[] gloveParts = { new StockingRingSlot(), new StockingRingSlot() }; // left arm, right arm
    readonly string[] gloveKeys = new string[2];

    public GloveLook GloveLeft => gloveLeft;
    public GloveLook GloveRight => gloveRight;
    public SkinnedMeshRenderer GlovePartsRenderer(int side) => gloveParts[side].Renderer; // 0 left, 1 right

    sealed class GloveSideIds
    {
        public readonly int Color, Color2, CuffColor, BandColor, TrimColor, MetalColor, LeatherColor, Shape, Hand, Net, Fabric;

        public GloveSideIds(string suffix)
        {
            int Id(string name) => Shader.PropertyToID("_ArmWear" + name + suffix);
            Color = Id("Color"); Color2 = Id("Color2"); CuffColor = Id("CuffColor"); BandColor = Id("BandColor");
            TrimColor = Id("TrimColor"); MetalColor = Id("MetalColor"); LeatherColor = Id("LeatherColor");
            Shape = Id("Shape"); Hand = Id("Hand"); Net = Id("Net"); Fabric = Id("Fabric");
        }
    }

    // Bind-pose arm axes per side (0 left, 1 right), the middle knuckle and the middle finger's first phalanx.
    readonly struct ArmMetrics
    {
        public readonly Vector3 Up, Forward;
        public readonly Vector3[] Origin, Dir, FingerBase, FingerDir;
        public readonly float[] Length, Knuckle, MiddleForward, FingerLength;
        public readonly List<int>[] MiddleFinger; // skin vertices led by the MiddleProximal bone

        public ArmMetrics(Func<string, Vector3> bone, Vector3 up, Vector3 forward, List<int>[] middleFinger)
        {
            Up = up;
            Forward = forward;
            MiddleFinger = middleFinger;
            Origin = new Vector3[2]; Dir = new Vector3[2]; FingerBase = new Vector3[2]; FingerDir = new Vector3[2];
            Length = new float[2]; Knuckle = new float[2]; MiddleForward = new float[2]; FingerLength = new float[2];
            for (int s = 0; s < 2; s++)
            {
                string side = s == 0 ? "Left" : "Right";
                Vector3 shoulder = bone(side + "UpperArm"), wrist = bone(side + "Hand");
                Vector3 knuckle = bone(side + "MiddleProximal"), joint = bone(side + "MiddleIntermediate");
                Origin[s] = shoulder;
                Length[s] = Mathf.Max(1e-5f, (wrist - shoulder).magnitude);
                Dir[s] = (wrist - shoulder) / Length[s];
                Knuckle[s] = Vector3.Dot(knuckle - shoulder, Dir[s]) / Length[s];
                MiddleForward[s] = Vector3.Dot(knuckle, forward);
                FingerBase[s] = knuckle;
                FingerLength[s] = Mathf.Max(1e-5f, (joint - knuckle).magnitude);
                FingerDir[s] = (joint - knuckle) / FingerLength[s];
            }
        }
    }

    // Share of a vertex's skinning on the fingers past the knuckles (the thumb from its first joint).
    static float FingerWeight(BoneWeight bw, string[] names)
    {
        bool Finger(int i)
        {
            if (i < 0 || i >= names.Length) return false;
            string n = names[i];
            bool segment = n.EndsWith("Proximal", StringComparison.Ordinal) || n.EndsWith("Intermediate", StringComparison.Ordinal)
                || n.EndsWith("Distal", StringComparison.Ordinal);
            return segment && !(n.Contains("Thumb") && n.EndsWith("Proximal", StringComparison.Ordinal));
        }
        return (Finger(bw.boneIndex0) ? bw.weight0 : 0f) + (Finger(bw.boneIndex1) ? bw.weight1 : 0f)
            + (Finger(bw.boneIndex2) ? bw.weight2 : 0f) + (Finger(bw.boneIndex3) ? bw.weight3 : 0f);
    }

    public void SetGloves(GloveLook look) =>
        SetGloves(look.Sides == StockingSides.RightOnly ? GloveLook.None : look, look.Sides == StockingSides.LeftOnly ? GloveLook.None : look);

    // A different glove on each arm (GloveLook.None leaves that arm bare; Sides is ignored).
    public void SetGloves(GloveLook left, GloveLook right)
    {
        if (Creature) return; // the goblin model has none of it (HumanBody.Creature)
        bool On(GloveLook g) => g.Color.a > StockingOnAlphaThreshold;
        gloveLeft = On(left) ? left : GloveLook.None;
        gloveRight = On(right) ? right : GloveLook.None;
        if (!SharedArmMetrics.TryGetValue(Female, out var arms) || !SharedLegMetrics.TryGetValue(Female, out var legs)) return;
        EnsureStockingTextures();
        foreach (var mat in skinMaterials)
        {
            if (mat == null) continue;
            mat.SetVector(ArmWearAxisLId, new Vector4(arms.Origin[0].x, arms.Origin[0].y, arms.Origin[0].z, arms.Length[0]));
            mat.SetVector(ArmWearAxisRId, new Vector4(arms.Origin[1].x, arms.Origin[1].y, arms.Origin[1].z, arms.Length[1]));
            mat.SetVector(ArmWearDirLId, arms.Dir[0]);
            mat.SetVector(ArmWearDirRId, arms.Dir[1]);
            mat.SetVector(StockingUpId, legs.Up);
            mat.SetVector(StockingForwardId, legs.Forward);
            if (sharedStockingJerseyMap != null) mat.SetTexture(StockingJerseyMapId, sharedStockingJerseyMap);
            if (sharedStockingLaceMap != null) mat.SetTexture(StockingLaceMapId, sharedStockingLaceMap);
            SetGloveSide(mat, GloveSideProps[0], gloveLeft, arms, 0);
            SetGloveSide(mat, GloveSideProps[1], gloveRight, arms, 1);
        }
        for (int s = 0; s < 2; s++)
        {
            var g = s == 0 ? gloveLeft : gloveRight;
            if (!On(g)) { ClearStockingRing(gloveParts[s]); gloveKeys[s] = null; continue; }
            string key = $"{(Female ? "F" : "M")}|{s}|{GloveGeometryKey(g)}";
            if (gloveParts[s].Renderer != null && gloveKeys[s] == key) continue;
            ClearStockingRing(gloveParts[s]);
            gloveKeys[s] = null;
            if (skinnedRenderer == null || skinnedRenderer.sharedMesh == null) continue;
            if (!SharedGloveMeshes.TryGetValue(key, out var mesh) || mesh == null)
            {
                mesh = BuildGloveMesh(skinnedRenderer.sharedMesh, arms, s, g);
                if (mesh == null) continue;
                SharedGloveMeshes[key] = mesh;
            }
            AttachRingRenderer(gloveParts[s], mesh, legs, s == 0 ? "GloveLeft" : "GloveRight");
            gloveKeys[s] = key;
        }
        SyncStockingRingBlendShapes();
    }

    static string GloveGeometryKey(GloveLook g) =>
        $"{Mathf.RoundToInt(g.From * 1000f)}|{(g.Hand == GloveHand.None ? Mathf.RoundToInt(g.To * 1000f) : 0)}|{(int)g.Hand}|{g.FingerLoop}|{g.Rings}|"
        + $"{Mathf.RoundToInt(g.RingsAt * 1000f)}|{g.Straps}|{g.Ruffle}|{g.Wings}|{g.Studs}";

    static Color Or(Color c, Color fallback) => c.a > StockingOnAlphaThreshold ? c : fallback;

    static void SetGloveSide(Material mat, GloveSideIds ids, GloveLook g, ArmMetrics arms, int s)
    {
        mat.SetColor(ids.Color, g.Color);
        if (g.Color.a <= StockingOnAlphaThreshold) return;
        mat.SetColor(ids.Color2, g.Color2);
        mat.SetColor(ids.CuffColor, Or(g.CuffColor, g.Color));
        mat.SetColor(ids.BandColor, Or(g.BandColor, Or(g.CuffColor, g.Color)));
        mat.SetColor(ids.TrimColor, Or(g.TrimColor, g.Color));
        mat.SetColor(ids.MetalColor, Or(g.MetalColor, GloveGold));
        mat.SetColor(ids.LeatherColor, Or(g.LeatherColor, GloveBrown));
        mat.SetVector(ids.Shape, new Vector4(g.From, g.Hand == GloveHand.None ? g.To : GloveFingersAll, g.Cuff, (float)g.Pattern));
        mat.SetVector(ids.Hand, new Vector4((float)g.Hand, arms.Knuckle[s], arms.MiddleForward[s], GlovePointHalfWidth));
        mat.SetVector(ids.Net, new Vector4(GloveCatalog.NetCell, GloveCatalog.NetThread, StockingNetFineFar, GloveCatalog.StripePitch));
        mat.SetVector(ids.Fabric, new Vector4(g.Trim, g.Sheer > 0f ? g.Sheer : 1f, arms.Length[s], 0f));
    }

    // A cross-section of a limb round an axis: the outer skin radius and the skin vertex under it at each angle.
    sealed class LimbSection
    {
        public Vector3 Centre, Dir, E1, E2;
        public readonly float[] Radius = new float[GloveSectionBins];
        public readonly int[] Anchor = new int[GloveSectionBins];

        public static float Angle(int k) => -Mathf.PI + (k + 0.5f) * 2f * Mathf.PI / GloveSectionBins;
        public Vector3 Radial(int k) => E1 * Mathf.Cos(Angle(k)) + E2 * Mathf.Sin(Angle(k));
        public Vector3 Point(int k, float along, float outward) => Centre + Dir * along + Radial(k) * (Radius[k] + outward);

        // The bin whose radial direction best faces dir.
        public int Facing(Vector3 dir)
        {
            int best = 0;
            for (int k = 1; k < GloveSectionBins; k++)
                if (Vector3.Dot(Radial(k), dir) > Vector3.Dot(Radial(best), dir)) best = k;
            return best;
        }
    }

    // The section at centre (on the axis dir) from the candidate skin vertices within slab of its plane; null when too few.
    static LimbSection Section(Vector3[] verts, IEnumerable<int> candidates, Vector3 centre, Vector3 dir, Vector3 upHint, float slab)
    {
        var sec = new LimbSection { Centre = centre, Dir = dir };
        sec.E1 = Vector3.ProjectOnPlane(upHint, dir).normalized; // the angle's branch cut falls on the underside
        sec.E2 = Vector3.Cross(dir, sec.E1);
        int n = GloveSectionBins;
        for (int k = 0; k < n; k++) { sec.Radius[k] = -1f; sec.Anchor[k] = -1; }
        foreach (int i in candidates)
        {
            Vector3 d = verts[i] - centre;
            float along = Vector3.Dot(d, dir);
            if (Mathf.Abs(along) > slab) continue;
            Vector3 perp = d - dir * along;
            float a = Mathf.Atan2(Vector3.Dot(perp, sec.E2), Vector3.Dot(perp, sec.E1));
            int k = Mathf.Clamp(Mathf.FloorToInt((a + Mathf.PI) / (2f * Mathf.PI) * n), 0, n - 1);
            float r = perp.magnitude;
            if (r > sec.Radius[k]) { sec.Radius[k] = r; sec.Anchor[k] = i; }
        }
        var known = new List<float>();
        foreach (float r in sec.Radius) if (r > 0f) known.Add(r);
        if (known.Count < n / 8) return null;
        known.Sort();
        float cap = known[known.Count / 2] * GloveOutlierShare + GloveOutlierSlack;
        for (int k = 0; k < n; k++)
            if (sec.Radius[k] > cap) { sec.Radius[k] = -1f; sec.Anchor[k] = -1; }
        // Empty bins copy the nearest filled one round the circle, then the outline is eased outward (never inward).
        var radius = (float[])sec.Radius.Clone();
        var anchor = (int[])sec.Anchor.Clone();
        for (int k = 0; k < n; k++)
        {
            if (radius[k] > 0f) continue;
            for (int step = 1; step < n; step++)
            {
                int j = radius[(k + step) % n] > 0f ? (k + step) % n : radius[(k - step + n) % n] > 0f ? (k - step + n) % n : -1;
                if (j < 0) continue;
                sec.Radius[k] = radius[j];
                sec.Anchor[k] = anchor[j];
                break;
            }
        }
        for (int pass = 0; pass < 2; pass++)
        {
            var r0 = (float[])sec.Radius.Clone();
            for (int k = 0; k < n; k++) sec.Radius[k] = Mathf.Max(r0[k], 0.5f * (r0[(k + n - 1) % n] + r0[(k + 1) % n]));
        }
        return sec;
    }

    // A hoop round a section: a rectangular (or rounded) profile width along the axis and thickness outward.
    static void AppendHoop(PartMesh pm, LimbSection sec, float width, float thickness, bool rounded)
    {
        var profile = new List<Vector2>(); // (along, out), closed
        if (rounded)
            for (int i = 0; i <= 8; i++)
            {
                float phi = -Mathf.PI * 0.5f - 2f * Mathf.PI * i / 8f;
                profile.Add(new Vector2(0.5f * width * Mathf.Cos(phi), 0.5f * thickness * (1f + Mathf.Sin(phi))));
            }
        else
        {
            float h = 0.5f * width;
            profile.Add(new Vector2(-h, 0f)); profile.Add(new Vector2(-h, thickness));
            profile.Add(new Vector2(h, thickness)); profile.Add(new Vector2(h, 0f)); profile.Add(new Vector2(-h, 0f));
        }
        int rows = profile.Count - 1;
        Vector3 Hint(int c, int r)
        {
            Vector2 mid = 0.5f * (profile[r] + profile[r + 1]) - new Vector2(0f, 0.5f * thickness);
            return sec.Dir * mid.x + sec.Radial(c) * mid.y;
        }
        pm.Grid(GloveSectionBins, rows, true, (c, r) => sec.Point(c, profile[r].x, GloveGap + profile[r].y), Hint, false, (c, r) => sec.Anchor[c]);
    }

    // The glove's mesh for one arm: band, finger loop, hoops, straps with buckles, ruffle, wings, studs.
    static Mesh BuildGloveMesh(Mesh src, ArmMetrics am, int s, GloveLook g)
    {
        var verts = src.vertices;
        var uv3 = new List<Vector4>(verts.Length);
        src.GetUVs(3, uv3);
        if (uv3.Count != verts.Length) return null;
        var arm = new List<int>();
        for (int i = 0; i < verts.Length; i++)
            if (Mathf.RoundToInt(uv3[i].x) == 2 && (verts[i].x > 0f) == (s == 1)) arm.Add(i);
        Vector3 dir = am.Dir[s], up = am.Up.normalized;
        float len = am.Length[s];
        LimbSection At(float armPos)
        {
            // the forearm has sparse vertex rings: widen the slab until enough of the round is found
            LimbSection sec = null;
            for (float slab = GloveSectionSlab; sec == null && slab <= GloveSectionSlabMax; slab *= 2f)
                sec = Section(verts, arm, am.Origin[s] + dir * (armPos * len), dir, up, slab);
            return sec;
        }

        var band = new PartMesh();
        var metal = new PartMesh();
        var trim = new PartMesh();
        var leather = new PartMesh();
        float bandHalf = 0.5f * GloveBandWidth / len;
        var top = At(g.From + bandHalf);
        if (top != null) AppendHoop(band, top, GloveBandWidth, GloveBandThickness, false);
        if (g.Hand == GloveHand.None)
        {
            var bottom = At(g.To - bandHalf);
            if (bottom != null) AppendHoop(band, bottom, GloveBandWidth, GloveBandThickness, false);
        }
        if (g.FingerLoop && am.MiddleFinger[s].Count > 0)
        {
            var loop = Section(verts, am.MiddleFinger[s], am.FingerBase[s] + am.FingerDir[s] * (GloveLoopAt * am.FingerLength[s]),
                am.FingerDir[s], up, GloveFingerSlab);
            if (loop != null) AppendHoop(metal, loop, GloveLoopWidth, GloveLoopThickness, true);
        }
        for (int i = 0; i < g.Rings; i++)
        {
            var ring = At(g.RingsAt + i * GloveRingSpacing / len);
            if (ring != null) AppendHoop(metal, ring, GloveRingWidth, GloveRingThickness, true);
        }
        for (int i = 0; i < g.Straps; i++)
        {
            var strap = At(GloveStrapFirst - i * GloveStrapSpacing / len);
            if (strap == null) continue;
            AppendHoop(leather, strap, GloveStrapWidth, GloveStrapThickness, false);
            // the buckle on the back of the forearm (up in the bind pose), its anchor the strap's skin vertex there
            int k = strap.Facing(up);
            var fake = new LegMetrics(0f, 1f, -dir, Vector4.zero, Vector4.zero, -1, 1f, am.Forward);
            int first = metal.Pos.Count;
            AppendBuckle(metal, 0, new List<Vector3> { strap.Point(k, -0.5f * GloveStrapWidth, GloveGap + GloveStrapThickness) },
                new List<Vector3> { strap.Radial(k) }, fake, GloveStrapWidth);
            for (int v = first; v < metal.Anchor.Count; v++) metal.Anchor[v] = strap.Anchor[k];
        }
        if (g.Ruffle && top != null)
        {
            Vector3 RufflePoint(int c, int r, float inset)
            {
                float h = (float)r / RuffleRows;
                float outward = GloveGap + GloveBandThickness + RuffleFlare * Mathf.Pow(h, 1.5f)
                    + RuffleWave * h * Mathf.Sin(RuffleWaves * LimbSection.Angle(c)) - inset;
                return top.Point(c, -(h * (RuffleHeight + RuffleOverlap) - RuffleOverlap), outward);
            }
            trim.Grid(GloveSectionBins, RuffleRows, true, (c, r) => RufflePoint(c, r, 0f), (c, r) => top.Radial(c), false, (c, r) => top.Anchor[c]);
            trim.Grid(GloveSectionBins, RuffleRows, true, (c, r) => RufflePoint(c, r, RuffleSheet), (c, r) => top.Radial(c), true, (c, r) => top.Anchor[c]);
        }
        if (g.Studs)
        {
            var wrist = At(GloveStudAt);
            if (wrist != null)
                for (int i = 0; i < GloveStuds; i++)
                {
                    int k = i * GloveSectionBins / GloveStuds;
                    Vector3 centre = wrist.Point(k, 0f, GloveGap), radial = wrist.Radial(k), tx = Vector3.Cross(dir, radial);
                    Vector3 Stud(int c, int r)
                    {
                        float lam = 2f * Mathf.PI * c / BellSegments, phi = 0.5f * Mathf.PI * r / BellRings; // a dome
                        return centre + (radial * Mathf.Cos(phi) + (tx * Mathf.Cos(lam) + dir * Mathf.Sin(lam)) * Mathf.Sin(phi)) * GloveStudRadius;
                    }
                    metal.Grid(BellSegments, BellRings, true, Stud, (c, r) => Stud(c, r) - centre, false, (c, r) => wrist.Anchor[k]);
                }
        }
        if (g.Wings)
        {
            var wrist = At(GloveWingAt);
            if (wrist != null)
            {
                int k = wrist.Facing(up);
                Vector3 n = wrist.Radial(k), side = Vector3.Cross(dir, n).normalized;
                Vector3 root = wrist.Point(k, 0f, GloveGap);
                Vector3 Place(Vector2 q, float z) => root - dir * q.x + n * q.y + side * z;
                var outline = new List<Vector2>(AngelWingOutline.Length);
                foreach (var q in AngelWingOutline) outline.Add(new Vector2(q.x * GloveWingLength, q.y * GloveWingHeight));
                trim.FlatFan(outline, Place, side, 0.5f * GloveWingThickness, -0.5f * GloveWingThickness, wrist.Anchor[k], false);
            }
        }
        return SkinPartsMesh(src, s == 0 ? "GloveLeft" : "GloveRight", 2f,
            (band, GloveBandFlag), (metal, GloveMetalFlag), (trim, GloveTrimFlag), (leather, GloveLeatherFlag));
    }
}
