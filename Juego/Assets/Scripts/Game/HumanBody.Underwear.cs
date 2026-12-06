using System;
using System.Collections.Generic;
using UnityEngine;

// Painted underwear drawn on the body skin mesh by Gremio/AnimeToon.
// Measures bind-pose body landmarks once per sex and caches them, then packs UnderwearLook into _Under* shader uniforms.
public sealed partial class HumanBody
{
    public const float UnderwearHeldSupport = 0.7f; // bust support threshold at which Jiggle holds the bust zone

    const float CrotchMidlineHalfWidth = 0.05f; // lateral search band between the legs for the crotch vertex (m)
    const float HipMeasureHeight = 0.08f; // height above crotch where HipHalfWidth and HipCentreForward are measured (m)
    const float HipMeasureSlab = 0.03f; // vertical slab half-thickness around HipMeasureHeight (m)
    const float NippleTorsoMin = 0.45f; // torsoPos lower bound for the chest forward-most vertex search
    const float NippleTorsoMax = 0.85f; // torsoPos upper bound for the chest forward-most vertex search
    const float NippleMinSide = 0.03f; // minimum |s| off midline for each nipple / pectoral point (m)
    const float DefaultTrimLighten = 0.14f; // TrimColor alpha 0: blend main Color this much toward white
    const float DefaultHipHalfWidth = 0.16f;
    const float DefaultNeckHeight = 0.56f;
    const float DefaultNippleSide = 0.085f;
    const float DefaultNippleHeight = 0.40f;
    const float DefaultNippleForward = 0.12f;

    static readonly int UnderOnId = Shader.PropertyToID("_UnderOn");
    static readonly int UnderColorId = Shader.PropertyToID("_UnderColor");
    static readonly int UnderColor2Id = Shader.PropertyToID("_UnderColor2");
    static readonly int UnderTrimColorId = Shader.PropertyToID("_UnderTrimColor");
    static readonly int UnderOverlayColorId = Shader.PropertyToID("_UnderOverlayColor");
    static readonly int UnderMetrics0Id = Shader.PropertyToID("_UnderMetrics0");
    static readonly int UnderMetrics1Id = Shader.PropertyToID("_UnderMetrics1");
    static readonly int UnderStyleId = Shader.PropertyToID("_UnderStyle");
    static readonly int UnderBottom0Id = Shader.PropertyToID("_UnderBottom0");
    static readonly int UnderBottom1Id = Shader.PropertyToID("_UnderBottom1");
    static readonly int UnderBottom2Id = Shader.PropertyToID("_UnderBottom2");
    static readonly int UnderTop0Id = Shader.PropertyToID("_UnderTop0");
    static readonly int UnderTop1Id = Shader.PropertyToID("_UnderTop1");
    static readonly int UnderTop2Id = Shader.PropertyToID("_UnderTop2");
    static readonly int UnderTop3Id = Shader.PropertyToID("_UnderTop3");
    static readonly int UnderOverlayId = Shader.PropertyToID("_UnderOverlay");

    static readonly Dictionary<bool, UnderwearMetrics> SharedUnderwearMetrics = new Dictionary<bool, UnderwearMetrics>();

    // Bind-pose body landmarks in mesh space (metres, along LegMetrics Up / Forward / Side = cross(Up, Forward)).
    public readonly struct UnderwearMetrics
    {
        public readonly float CrotchHeight;     // dot(crotch, up)
        public readonly float HipCentreForward; // dot(hipCentre, forward)
        public readonly float HipHalfWidth;     // half body width at h = 0.08 m
        public readonly float NeckHeight;       // dot(neck, up) - CrotchHeight
        public readonly float NippleSide;       // average |s| of left and right nipple / pectoral points
        public readonly float NippleHeight;     // average h = dot(nipple, up) - CrotchHeight
        public readonly float NippleForward;    // average dot(nipple, forward)
        public readonly float NippleForwardRel; // NippleForward - HipCentreForward

        public UnderwearMetrics(
            float crotchHeight,
            float hipCentreForward,
            float hipHalfWidth,
            float neckHeight,
            float nippleSide,
            float nippleHeight,
            float nippleForward)
        {
            CrotchHeight = crotchHeight;
            HipCentreForward = hipCentreForward;
            HipHalfWidth = hipHalfWidth;
            NeckHeight = neckHeight;
            NippleSide = nippleSide;
            NippleHeight = nippleHeight;
            NippleForward = nippleForward;
            NippleForwardRel = nippleForward - hipCentreForward;
        }
    }

    public UnderwearLook Underwear { get; private set; }
    public float UnderwearBustSupport;
    public UnderwearMetrics MeasuredUnderwearMetrics => GetOrMeasureUnderwearMetrics();

    static readonly int UnderDetailMapId = Shader.PropertyToID("_UnderDetailMap");
    static readonly int UnderNormalMapId = Shader.PropertyToID("_UnderNormalMap");

    // 2K maps of each fabric (herramientas/ropa_interior_texturas.py); the lace threads and the tulle net use the knit's.
    static (Texture2D Detail, Texture2D Normal) Weave(UnderFabric fabric)
    {
        var (detail, normal) = fabric switch
        {
            UnderFabric.Satin => ("ropa_interior/raso_detalle", "ropa_interior/raso_normal"),
            UnderFabric.Linen => ("ropa_interior/lino_detalle", "ropa_interior/lino_normal"),
            UnderFabric.Nylon => ("ropa_interior/nylon_detalle", "medias/medias_acanalado_normal"),
            _ => ("ropa_interior/punto_detalle", "medias/medias_punto_normal"),
        };
        return (Resources.Load<Texture2D>("Personajes/" + detail), Resources.Load<Texture2D>("Personajes/" + normal));
    }

    bool underStrapsHidden;

    // Hides the painted shoulder straps under a 3D top whose neck would show them; kept over a later SetUnderwear.
    public void SetUnderStrapsHidden(bool hidden)
    {
        if (underStrapsHidden == hidden) return;
        underStrapsHidden = hidden;
        foreach (var mat in skinMaterials)
        {
            if (mat == null || Mathf.Abs(mat.GetFloat(SkinPartId) - SkinPartBody) >= 0.1f) continue;
            Vector4 top = mat.GetVector(UnderTop1Id);
            top.z = StrapWidthShown(Underwear);
            mat.SetVector(UnderTop1Id, top);
        }
    }

    float StrapWidthShown(UnderwearLook look) => underStrapsHidden || look == null ? 0f : look.StrapWidth;

    bool underTopHidden;
    Color outfitShirt; // the painted shirt SetOutfit gave

    // Hides the painted underwear top and the painted shirt under a garment that covers the bust but is cut lower or wider
    // than them (the arming bodice's neck and armholes showed them); kept over a later SetUnderwear or SetOutfit.
    public void SetUnderTopHidden(bool hidden)
    {
        if (underTopHidden == hidden) return;
        underTopHidden = hidden;
        foreach (var mat in skinMaterials)
        {
            if (mat == null || Mathf.Abs(mat.GetFloat(SkinPartId) - SkinPartBody) >= 0.1f) continue;
            Vector4 top = mat.GetVector(UnderTop0Id);
            top.x = (float)TopStyleShown(Underwear);
            mat.SetVector(UnderTop0Id, top);
            mat.SetColor(ShirtColorId, hidden ? Color.clear : outfitShirt);
        }
    }

    // Men never draw a top.
    UnderTop TopStyleShown(UnderwearLook look) => !Female || underTopHidden || look == null ? UnderTop.None : look.TopStyle;

    UnderwearMetrics GetOrMeasureUnderwearMetrics()
    {
        if (SharedUnderwearMetrics.TryGetValue(Female, out var cached))
            return cached;

        if (!SharedLegMetrics.TryGetValue(Female, out var legs) || skinnedRenderer == null || skinnedRenderer.sharedMesh == null)
            return new UnderwearMetrics(0f, 0f, DefaultHipHalfWidth, DefaultNeckHeight, DefaultNippleSide, DefaultNippleHeight, DefaultNippleForward);

        var metrics = MeasureUnderwearMetrics(skinnedRenderer, legs);
        SharedUnderwearMetrics[Female] = metrics;
        return metrics;
    }

    static UnderwearMetrics MeasureUnderwearMetrics(SkinnedMeshRenderer smr, LegMetrics legs)
    {
        Mesh mesh = smr.sharedMesh;
        var verts = mesh.vertices;
        int vCount = verts.Length;
        var uv3 = new List<Vector4>(vCount);
        mesh.GetUVs(3, uv3);

        Vector3 up = legs.Up.sqrMagnitude > 1e-6f ? legs.Up.normalized : Vector3.up;
        Vector3 fwd = legs.Forward.sqrMagnitude > 1e-6f ? legs.Forward.normalized : Vector3.forward;
        Vector3 side = Vector3.Cross(up, fwd);

        // 1. CrotchHeight: lowest torso vertex between the legs (fallback: lowest torso vertex anywhere).
        float crotchMid = float.PositiveInfinity;
        float crotchAny = float.PositiveInfinity;
        float maxTorsoUp = float.NegativeInfinity;
        for (int i = 0; i < vCount && i < uv3.Count; i++)
        {
            if (Mathf.RoundToInt(uv3[i].x) != 1) continue;
            float u = Vector3.Dot(verts[i], up);
            float s = Vector3.Dot(verts[i], side);
            if (u < crotchAny) crotchAny = u;
            if (u > maxTorsoUp) maxTorsoUp = u;
            if (Mathf.Abs(s) <= CrotchMidlineHalfWidth && u < crotchMid) crotchMid = u;
        }
        float crotchHeight = !float.IsPositiveInfinity(crotchMid) ? crotchMid
            : !float.IsPositiveInfinity(crotchAny) ? crotchAny : legs.Floor + 0.8f;

        // 2. HipHalfWidth and HipCentreForward at h = HipMeasureHeight (torso and leg zones only, excluding arms).
        float minS = float.PositiveInfinity, maxS = float.NegativeInfinity;
        float minF = float.PositiveInfinity, maxF = float.NegativeInfinity;
        for (int i = 0; i < vCount && i < uv3.Count; i++)
        {
            int zone = Mathf.RoundToInt(uv3[i].x);
            if (zone != 1 && zone != 3) continue;
            float h = Vector3.Dot(verts[i], up) - crotchHeight;
            if (Mathf.Abs(h - HipMeasureHeight) > HipMeasureSlab) continue;
            float s = Vector3.Dot(verts[i], side);
            float f = Vector3.Dot(verts[i], fwd);
            if (s < minS) minS = s;
            if (s > maxS) maxS = s;
            if (f < minF) minF = f;
            if (f > maxF) maxF = f;
        }
        float hipHalfWidth = maxS > minS ? 0.5f * (maxS - minS) : DefaultHipHalfWidth;
        float hipCentreForward = maxF >= minF ? 0.5f * (minF + maxF) : 0f;

        // 3. Nipple (female) or pectoral (male) points: most forward torso vertex per side with torsoPos in [0.45, 0.85] and |s| > 0.03.
        float bestFL = float.NegativeInfinity, bestFR = float.NegativeInfinity;
        Vector3 nipL = Vector3.zero, nipR = Vector3.zero;
        for (int i = 0; i < vCount && i < uv3.Count; i++)
        {
            if (Mathf.RoundToInt(uv3[i].x) != 1) continue;
            float torsoPos = uv3[i].y;
            if (torsoPos < NippleTorsoMin || torsoPos > NippleTorsoMax) continue;
            float s = Vector3.Dot(verts[i], side);
            if (Mathf.Abs(s) <= NippleMinSide) continue;
            float f = Vector3.Dot(verts[i], fwd);
            if (s < 0f)
            {
                if (f > bestFL) { bestFL = f; nipL = verts[i]; }
            }
            else
            {
                if (f > bestFR) { bestFR = f; nipR = verts[i]; }
            }
        }
        bool hasL = !float.IsNegativeInfinity(bestFL);
        bool hasR = !float.IsNegativeInfinity(bestFR);
        float nipS, nipH, nipF;
        if (hasL && hasR)
        {
            nipS = 0.5f * (Mathf.Abs(Vector3.Dot(nipL, side)) + Mathf.Abs(Vector3.Dot(nipR, side)));
            nipH = 0.5f * (Vector3.Dot(nipL, up) + Vector3.Dot(nipR, up)) - crotchHeight;
            nipF = 0.5f * (bestFL + bestFR);
        }
        else if (hasL || hasR)
        {
            Vector3 p = hasL ? nipL : nipR;
            nipS = Mathf.Abs(Vector3.Dot(p, side));
            nipH = Vector3.Dot(p, up) - crotchHeight;
            nipF = hasL ? bestFL : bestFR;
        }
        else
        {
            nipS = DefaultNippleSide;
            nipH = DefaultNippleHeight;
            nipF = hipCentreForward + DefaultNippleForward;
        }

        // 4. Neck height relative to crotch (from the Neck bone bind pose, fallback to top of torso vertices).
        float neckHeight = float.NaN;
        var boneTrs = smr.bones;
        var bindposes = mesh.bindposes;
        for (int i = 0; i < boneTrs.Length && i < bindposes.Length; i++)
        {
            if (boneTrs[i] != null && string.Equals(boneTrs[i].name, "Neck", StringComparison.Ordinal))
            {
                Vector3 neckBind = bindposes[i].inverse.MultiplyPoint3x4(Vector3.zero);
                neckHeight = Vector3.Dot(neckBind, up) - crotchHeight;
                break;
            }
        }
        if (float.IsNaN(neckHeight))
            neckHeight = !float.IsNegativeInfinity(maxTorsoUp) ? maxTorsoUp - crotchHeight : DefaultNeckHeight;

        return new UnderwearMetrics(crotchHeight, hipCentreForward, hipHalfWidth, neckHeight, nipS, nipH, nipF);
    }

    public void SetUnderwear(UnderwearLook look)
    {
        if (Creature) return; // the goblin model has none of it (HumanBody.Creature)
        var src = look ?? UnderwearCatalog.DefaultFor(Female);
        Underwear = src;

        // Men never draw a top; a Suit keeps only the bottom with a waist at WaistFront of the default.
        UnderTop topStyle = TopStyleShown(src);
        float waistFront = src.WaistFront;
        float waistBack = src.WaistBack;
        if (!Female && src.TopStyle == UnderTop.Suit)
        {
            waistFront = UnderwearCatalog.Default.WaistFront;
            waistBack = UnderwearCatalog.Default.WaistBack;
        }
        Color overlayColor = Female ? src.OverlayColor : Color.clear;

        UnderwearBustSupport = Female ? Mathf.Clamp01(src.BustSupport) : 0f;
        if (Jiggle != null)
            // shortcut: armour equip resets the held zone (HeavyArmour.Equip), fine until underwear and armour both decide the bust.
            Jiggle.SetZoneHeld(JiggleZone.Bust, UnderwearBustSupport >= UnderwearHeldSupport);

        EnsureStockingTextures();
        bool hasLegs = SharedLegMetrics.TryGetValue(Female, out var legs);
        var metrics = GetOrMeasureUnderwearMetrics();

        Color trimColor = src.TrimColor.a > 0.01f
            ? src.TrimColor
            : Color.Lerp(src.Color, Color.white, DefaultTrimLighten);
        trimColor.a = 1f;

        Vector4 metrics0 = new Vector4(metrics.CrotchHeight, metrics.HipCentreForward, metrics.HipHalfWidth, metrics.NeckHeight);
        Vector4 metrics1 = new Vector4(metrics.NippleSide, metrics.NippleHeight, metrics.NippleForwardRel, 0f);
        Vector4 style = new Vector4((float)src.Fabric, (float)src.Pattern, (float)src.Trim, src.BandWidth);
        Vector4 bottom0 = new Vector4(waistFront, waistBack, src.SideHeight, src.LegDrop);
        Vector4 bottom1 = new Vector4(src.GussetFront, src.GussetBack, src.TaperFront, src.TaperBack);
        Vector4 bottom2 = new Vector4(src.CurveFront, src.CurveBack, src.HasBottom ? 1f : 0f, 0f);
        Vector4 top0 = new Vector4((float)topStyle, src.CupRadius, src.CupLower, src.CupUpper);
        Vector4 top1 = new Vector4(src.CupDepth, src.TopBandWidth, StrapWidthShown(src), src.StrapOffset);
        Vector4 top2 = new Vector4(src.Halter ? 1f : 0f, src.NeckFront, src.NeckBack, src.ArmholeU);
        Vector4 top3 = new Vector4(src.NameTag ? 1f : 0f, src.FrontFlap ? 1f : 0f, src.FlapHeight, src.CorsetLow);
        Vector4 overlay = new Vector4((float)src.OverlayFabric, src.OverlayHem, src.OverlaySplit, 0f);

        var weave = Weave(src.Fabric);
        SetNippleShow(garmentNipple); // the painted top underneath changed

        for (int i = 0; i < skinMaterials.Count; i++)
        {
            var mat = skinMaterials[i];
            if (mat == null) continue;
            if (Mathf.Abs(mat.GetFloat(SkinPartId) - SkinPartBody) >= 0.1f) continue;

            mat.SetFloat(UnderOnId, 1f);
            mat.SetColor(UnderColorId, src.Color);
            mat.SetColor(UnderColor2Id, src.Color2);
            mat.SetColor(UnderTrimColorId, trimColor);
            mat.SetColor(UnderOverlayColorId, overlayColor);
            mat.SetVector(UnderMetrics0Id, metrics0);
            mat.SetVector(UnderMetrics1Id, metrics1);
            mat.SetVector(UnderStyleId, style);
            mat.SetVector(UnderBottom0Id, bottom0);
            mat.SetVector(UnderBottom1Id, bottom1);
            mat.SetVector(UnderBottom2Id, bottom2);
            mat.SetVector(UnderTop0Id, top0);
            mat.SetVector(UnderTop1Id, top1);
            mat.SetVector(UnderTop2Id, top2);
            mat.SetVector(UnderTop3Id, top3);
            mat.SetVector(UnderOverlayId, overlay);

            if (hasLegs)
            {
                mat.SetVector(StockingUpId, legs.Up);
                mat.SetVector(StockingForwardId, legs.Forward);
            }
            if (sharedStockingLaceMap != null) mat.SetTexture(StockingLaceMapId, sharedStockingLaceMap);
            if (sharedStockingKnitNormal != null) mat.SetTexture(StockingKnitNormalId, sharedStockingKnitNormal);
            if (sharedStockingJerseyNormal != null) mat.SetTexture(StockingJerseyNormalId, sharedStockingJerseyNormal);
            if (sharedUnderLaceMap != null) mat.SetTexture(UnderLaceMapId, sharedUnderLaceMap);
            mat.SetTexture(UnderDetailMapId, weave.Detail);
            mat.SetTexture(UnderNormalMapId, weave.Normal);
        }
    }
}
