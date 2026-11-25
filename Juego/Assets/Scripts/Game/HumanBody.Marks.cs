using System;
using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;

// Procedural skin marks (scars and tattoos) projected in bind space by Gremio/AnimeToon across face and body skin.
// Zone centres are derived once per sex from bone bind-pose positions (inverse bindposes), never hard-coded per sex.
public sealed partial class HumanBody
{
    public const int MarkSlotCount = 3;
    public const int MarkShapeMax = 9; // 0 none, 1 scar, 2 claw, 3 stitched, 4 star, 5 heart, 6 moon, 7 rune, 8 tribal band, 9 bruise
    public const int MarkPlaceCount = 14;

    public const string Mark1ShapeLookId = "mark1_shape";
    public const string Mark1PlaceLookId = "mark1_place";
    public const string Mark1SizeLookId = "mark1_size";
    public const string Mark1RotLookId = "mark1_rot";
    public const string Mark1ColorLookId = "mark1_color";
    public const string Mark1MirrorLookId = "mark1_mirror";

    public const string Mark2ShapeLookId = "mark2_shape";
    public const string Mark2PlaceLookId = "mark2_place";
    public const string Mark2SizeLookId = "mark2_size";
    public const string Mark2RotLookId = "mark2_rot";
    public const string Mark2ColorLookId = "mark2_color";
    public const string Mark2MirrorLookId = "mark2_mirror";

    public const string Mark3ShapeLookId = "mark3_shape";
    public const string Mark3PlaceLookId = "mark3_place";
    public const string Mark3SizeLookId = "mark3_size";
    public const string Mark3RotLookId = "mark3_rot";
    public const string Mark3ColorLookId = "mark3_color";
    public const string Mark3MirrorLookId = "mark3_mirror";

    static readonly string[] MarkShapeLookIds = { Mark1ShapeLookId, Mark2ShapeLookId, Mark3ShapeLookId };
    static readonly string[] MarkPlaceLookIds = { Mark1PlaceLookId, Mark2PlaceLookId, Mark3PlaceLookId };
    static readonly string[] MarkSizeLookIds = { Mark1SizeLookId, Mark2SizeLookId, Mark3SizeLookId };
    static readonly string[] MarkRotLookIds = { Mark1RotLookId, Mark2RotLookId, Mark3RotLookId };
    static readonly string[] MarkColorLookIds = { Mark1ColorLookId, Mark2ColorLookId, Mark3ColorLookId };
    static readonly string[] MarkMirrorLookIds = { Mark1MirrorLookId, Mark2MirrorLookId, Mark3MirrorLookId };

    // Projection axis ids read by AnimeToon.shader (mesh space: +x right, +y forward, z down).
    const float MarkAxisFront = 0f;
    const float MarkAxisBack = 1f;
    const float MarkAxisRightArm = 2f;
    const float MarkAxisLeftArm = 3f;

    // Slider range mapping: size scales the zone's base radius, rotation maps 0..100 to -90..+90 degrees.
    const float MarkMinScale = 0.45f;
    const float MarkMaxScale = 1.85f;
    const float MarkMaxRotationDegrees = 90f;

    // Index 0 scar tone: darker, slightly pink derivation from the character's actual skin colour.
    const float MarkScarRedScale = 0.76f;
    const float MarkScarRedAdd = 0.08f;
    const float MarkScarGreenScale = 0.54f;
    const float MarkScarBlueScale = 0.56f;

    // Index 0 bruise tone (shape 9, Moretón): muted purple tinted by the character's skin colour.
    public static readonly Color MarkBruiseColor = new Color(0.44f, 0.24f, 0.48f, 1f);
    const float MarkBruiseSkinMix = 0.55f;

    // Bone-relative surface offsets in mesh-space metres (+x right, +y forward, z down) and base radii per zone.
    const float MarkCheekOffsetX = 0.008f;
    const float MarkCheekOffsetY = 0.025f;
    const float MarkCheekOffsetZ = 0.032f;
    const float MarkForeheadOffsetY = 0.030f;
    const float MarkForeheadOffsetZ = -0.068f;
    const float MarkEyeOffsetY = 0.025f;
    const float MarkEyeOffsetZ = 0.004f;
    const float MarkNeckHeadLerp = 0.35f;
    const float MarkNeckOffsetY = 0.050f;
    const float MarkChestLerp = 0.82f; // from the chest toward the upper chest: inner top of the bust beside the cleavage line (author 2026-11-25, marked on a capture)
    const float MarkChestSideShare = 0.24f; // just beside the cleavage line (0.17 sank into it with a big bust)
    const float MarkChestOffsetY = 0.07f;
    const float MarkBackLerp = 0.50f;
    const float MarkBackOffsetY = -0.095f;
    const float MarkShoulderArmLerp = 0.10f;
    const float MarkShoulderSurfaceZ = -0.045f;
    const float MarkUpperArmLerp = 0.46f;
    const float MarkUpperArmSurfaceZ = -0.038f;
    const float MarkThighLerp = 0.42f;
    const float MarkThighOffsetY = 0.068f;

    const float MarkSizeCheek = 0.022f;
    const float MarkSizeForehead = 0.026f;
    const float MarkSizeEye = 0.044f;
    const float MarkSizeNeck = 0.028f;
    const float MarkSizeChest = 0.026f; // small, so the bust curve does not warp it
    const float MarkChestBustOutX = 0.014f; // m outward at the biggest bust
    const int MarkPlaceChestRight = 5, MarkPlaceChestLeft = 6;
    const float MarkSizeBack = 0.115f;
    const float MarkSizeShoulder = 0.052f;
    const float MarkSizeArm = 0.050f;
    const float MarkSizeThigh = 0.060f;

    // 8-colour palette; index 0 is the scar-tone swatch (derived dynamically from skin colour at apply time).
    public static readonly Color[] MarkColorPalette =
    {
        new Color(0.74f, 0.44f, 0.42f, 1f), // 0: scar tone (darker, slightly pink skin)
        new Color(0.10f, 0.10f, 0.13f, 1f), // 1: black ink
        new Color(0.13f, 0.22f, 0.36f, 1f), // 2: dark ink blue
        new Color(0.58f, 0.12f, 0.14f, 1f), // 3: crimson red
        new Color(0.14f, 0.36f, 0.22f, 1f), // 4: forest green
        new Color(0.36f, 0.16f, 0.48f, 1f), // 5: arcane violet
        new Color(0.76f, 0.56f, 0.18f, 1f), // 6: gold ink
        new Color(0.88f, 0.86f, 0.82f, 1f), // 7: pale ash / white ink
    };

    static readonly int[] MarkPosIds =
    {
        Shader.PropertyToID("_Mark0Pos"),
        Shader.PropertyToID("_Mark1Pos"),
        Shader.PropertyToID("_Mark2Pos"),
    };

    static readonly int[] MarkParamsIds =
    {
        Shader.PropertyToID("_Mark0Params"),
        Shader.PropertyToID("_Mark1Params"),
        Shader.PropertyToID("_Mark2Params"),
    };

    static readonly int[] MarkColorIds =
    {
        Shader.PropertyToID("_Mark0Color"),
        Shader.PropertyToID("_Mark1Color"),
        Shader.PropertyToID("_Mark2Color"),
    };

    readonly struct MarkZone
    {
        public readonly Vector3 Centre;
        public readonly float AxisId;
        public readonly float BaseSize;

        public MarkZone(Vector3 centre, float axisId, float baseSize)
        {
            Centre = centre;
            AxisId = axisId;
            BaseSize = baseSize;
        }
    }

    static readonly Dictionary<bool, MarkZone[]> SharedMarkZones = new Dictionary<bool, MarkZone[]>();

    public static bool IsMarkShapeLookId(string id) =>
        id == Mark1ShapeLookId || id == Mark2ShapeLookId || id == Mark3ShapeLookId;

    // Returns the owning slot's shape look id for mark place/size/rot/color/mirror controls, or null otherwise.
    public static string MarkSlotShapeIdFor(string id)
    {
        if (string.IsNullOrEmpty(id) || !id.StartsWith("mark", StringComparison.Ordinal)) return null;
        for (int s = 0; s < MarkSlotCount; s++)
        {
            if (id == MarkPlaceLookIds[s] || id == MarkSizeLookIds[s] || id == MarkRotLookIds[s]
                || id == MarkColorLookIds[s] || id == MarkMirrorLookIds[s])
                return MarkShapeLookIds[s];
        }
        return null;
    }

    static void CacheMarkZones(bool female, Func<string, Vector3?> tryBone)
    {
        Vector3 fallbackEyeR = female
            ? new Vector3(FemaleEyeX, FemaleEyeY, FemaleEyeZ)
            : new Vector3(MaleEyeX, MaleEyeY, MaleEyeZ);
        Vector3 fallbackEyeL = new Vector3(-fallbackEyeR.x, fallbackEyeR.y, fallbackEyeR.z);

        Vector3 rEye = tryBone("RightEye") ?? fallbackEyeR;
        Vector3 lEye = tryBone("LeftEye") ?? fallbackEyeL;
        if (rEye.x < 0f && lEye.x > 0f)
        {
            // Keep right at +x in case a model inverted eye bone naming.
            (rEye, lEye) = (lEye, rEye);
        }

        Vector3 hips = tryBone("Hips") ?? new Vector3(0f, 0f, -0.92f);
        Vector3 neck = tryBone("Neck") ?? new Vector3(0f, 0f, rEye.z + 0.15f);
        Vector3 head = tryBone("Head") ?? new Vector3(0f, 0f, rEye.z + 0.08f);
        Vector3 chest = tryBone("Chest") ?? Vector3.Lerp(hips, neck, 0.50f);
        Vector3 upperChest = tryBone("UpperChest") ?? Vector3.Lerp(hips, neck, 0.72f);
        Vector3 rUpperArm = tryBone("RightUpperArm") ?? new Vector3(0.16f, 0f, upperChest.z - 0.05f);
        Vector3 lUpperArm = tryBone("LeftUpperArm") ?? new Vector3(-0.16f, 0f, upperChest.z - 0.05f);
        Vector3 rLowerArm = tryBone("RightLowerArm") ?? (rUpperArm + new Vector3(0.24f, 0f, 0f));
        Vector3 lLowerArm = tryBone("LeftLowerArm") ?? (lUpperArm + new Vector3(-0.24f, 0f, 0f));
        Vector3 rUpperLeg = tryBone("RightUpperLeg") ?? (hips + new Vector3(0.09f, 0f, 0.04f));
        Vector3 lUpperLeg = tryBone("LeftUpperLeg") ?? (hips + new Vector3(-0.09f, 0f, 0.04f));
        Vector3 rLowerLeg = tryBone("RightLowerLeg") ?? (rUpperLeg + new Vector3(0f, 0f, 0.40f));
        Vector3 lLowerLeg = tryBone("LeftLowerLeg") ?? (lUpperLeg + new Vector3(0f, 0f, 0.40f));

        Vector3 eyeMid = 0.5f * (rEye + lEye);
        float shoulderHalf = Mathf.Max(0.10f, Mathf.Abs(rUpperArm.x - lUpperArm.x) * 0.5f);
        Vector3 chestMid = Vector3.Lerp(chest, upperChest, MarkChestLerp);
        Vector3 backMid = Vector3.Lerp(chest, upperChest, MarkBackLerp);
        Vector3 neckMid = Vector3.Lerp(neck, head, MarkNeckHeadLerp);

        var zones = new MarkZone[MarkPlaceCount];
        // 0: Mejilla derecha
        zones[0] = new MarkZone(new Vector3(rEye.x + MarkCheekOffsetX, rEye.y + MarkCheekOffsetY, rEye.z + MarkCheekOffsetZ), MarkAxisFront, MarkSizeCheek);
        // 1: Mejilla izquierda
        zones[1] = new MarkZone(new Vector3(lEye.x - MarkCheekOffsetX, lEye.y + MarkCheekOffsetY, lEye.z + MarkCheekOffsetZ), MarkAxisFront, MarkSizeCheek);
        // 2: Frente
        zones[2] = new MarkZone(new Vector3(0f, eyeMid.y + MarkForeheadOffsetY, eyeMid.z + MarkForeheadOffsetZ), MarkAxisFront, MarkSizeForehead);
        // 3: Ojo derecho (vertical, crossing the eye area)
        zones[3] = new MarkZone(new Vector3(rEye.x, rEye.y + MarkEyeOffsetY, rEye.z + MarkEyeOffsetZ), MarkAxisFront, MarkSizeEye);
        // 4: Cuello
        zones[4] = new MarkZone(new Vector3(0f, neckMid.y + MarkNeckOffsetY, neckMid.z), MarkAxisFront, MarkSizeNeck);
        // 5: Pecho derecho
        zones[5] = new MarkZone(new Vector3(shoulderHalf * MarkChestSideShare, chestMid.y + MarkChestOffsetY, chestMid.z), MarkAxisFront, MarkSizeChest);
        // 6: Pecho izquierdo
        zones[6] = new MarkZone(new Vector3(-shoulderHalf * MarkChestSideShare, chestMid.y + MarkChestOffsetY, chestMid.z), MarkAxisFront, MarkSizeChest);
        // 7: Espalda
        zones[7] = new MarkZone(new Vector3(0f, backMid.y + MarkBackOffsetY, backMid.z), MarkAxisBack, MarkSizeBack);
        // 8: Hombro derecho (outer deltoid; -z surface in T-pose becomes +x outward when arms lower)
        zones[8] = new MarkZone(Vector3.Lerp(rUpperArm, rLowerArm, MarkShoulderArmLerp) + new Vector3(0f, 0f, MarkShoulderSurfaceZ), MarkAxisRightArm, MarkSizeShoulder);
        // 9: Hombro izquierdo
        zones[9] = new MarkZone(Vector3.Lerp(lUpperArm, lLowerArm, MarkShoulderArmLerp) + new Vector3(0f, 0f, MarkShoulderSurfaceZ), MarkAxisLeftArm, MarkSizeShoulder);
        // 10: Brazo derecho (outer upper arm)
        zones[10] = new MarkZone(Vector3.Lerp(rUpperArm, rLowerArm, MarkUpperArmLerp) + new Vector3(0f, 0f, MarkUpperArmSurfaceZ), MarkAxisRightArm, MarkSizeArm);
        // 11: Brazo izquierdo
        zones[11] = new MarkZone(Vector3.Lerp(lUpperArm, lLowerArm, MarkUpperArmLerp) + new Vector3(0f, 0f, MarkUpperArmSurfaceZ), MarkAxisLeftArm, MarkSizeArm);
        // 12: Muslo derecho
        zones[12] = new MarkZone(Vector3.Lerp(rUpperLeg, rLowerLeg, MarkThighLerp) + new Vector3(0f, MarkThighOffsetY, 0f), MarkAxisFront, MarkSizeThigh);
        // 13: Muslo izquierdo
        zones[13] = new MarkZone(Vector3.Lerp(lUpperLeg, lLowerLeg, MarkThighLerp) + new Vector3(0f, MarkThighOffsetY, 0f), MarkAxisFront, MarkSizeThigh);

        SharedMarkZones[female] = zones;
    }

    Color appliedSkinColor = BaseSkinTone;

    static Color ResolveMarkColor(int colorVal, Color skinColor, int shape)
    {
        if (ColorCode.IsFree(colorVal))
        {
            var (r, g, b) = ColorCode.Unpack(ColorCode.RgbOfFree(colorVal));
            return new Color(r, g, b, 1f);
        }
        int idx = Mathf.Clamp(colorVal, 0, MarkColorPalette.Length - 1);
        if (idx == 0)
        {
            if (shape == ScarRules.ShapeBruise)
            {
                var tinted = new Color(
                    MarkBruiseColor.r * skinColor.r,
                    MarkBruiseColor.g * skinColor.g,
                    MarkBruiseColor.b * skinColor.b,
                    1f);
                return Color.Lerp(MarkBruiseColor, tinted, MarkBruiseSkinMix);
            }
            return new Color(
                Mathf.Clamp01(skinColor.r * MarkScarRedScale + MarkScarRedAdd),
                Mathf.Clamp01(skinColor.g * MarkScarGreenScale),
                Mathf.Clamp01(skinColor.b * MarkScarBlueScale),
                1f);
        }
        return MarkColorPalette[idx];
    }

    // Re-applies only the skin marks onto the existing skin materials (e.g. a new battle scar or Temple cure).
    public void RefreshMarks(CharacterLook look) => ApplyMarks(look, appliedSkinColor);

    void ApplyMarks(CharacterLook look, Color skinColor)
    {
        appliedSkinColor = skinColor;
        if (!SharedMarkZones.TryGetValue(Female, out var zones) || zones == null)
        {
            CacheMarkZones(Female, _ => null);
            zones = SharedMarkZones[Female];
        }

        for (int s = 0; s < MarkSlotCount; s++)
        {
            int shape = look != null ? Mathf.Clamp(look.Get(MarkShapeLookIds[s]), 0, MarkShapeMax) : 0;
            Vector4 posAxis = Vector4.zero;
            Vector4 paramVec = Vector4.zero;
            Color col = Color.clear;

            if (shape > 0)
            {
                int place = Mathf.Clamp(look.Get(MarkPlaceLookIds[s]), 0, zones.Length - 1);
                MarkZone zone = zones[place];
                float size = zone.BaseSize * EvalScale(GetSlider(look, MarkSizeLookIds[s]), MarkMinScale, MarkMaxScale);
                float rotDeg = ((GetSlider(look, MarkRotLookIds[s]) - 50f) / 50f) * MarkMaxRotationDegrees;
                float mirror = look.Get(MarkMirrorLookIds[s]) > 0 ? 1f : 0f;

                Vector3 centre = zone.Centre;
                // a bigger bust swells inward over the cleavage: the chest marks move out with it so they stay on the visible skin
                if (Female && (place == MarkPlaceChestRight || place == MarkPlaceChestLeft))
                    centre.x += Mathf.Sign(centre.x) * MarkChestBustOutX * BustBarValue / 100f;
                posAxis = new Vector4(centre.x, centre.y, centre.z, zone.AxisId);
                paramVec = new Vector4(size, rotDeg * Mathf.Deg2Rad, shape, mirror);
                col = ResolveMarkColor(look.Get(MarkColorLookIds[s]), skinColor, shape);
            }

            for (int m = 0; m < skinMaterials.Count; m++)
            {
                var mat = skinMaterials[m];
                mat.SetVector(MarkPosIds[s], posAxis);
                mat.SetVector(MarkParamsIds[s], paramVec);
                mat.SetColor(MarkColorIds[s], col);
            }
        }
    }
}
