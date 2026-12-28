Shader "Gremio/AnimeToon"
{
    Properties
    {
        [MainTexture] _BaseMap ("Base Map", 2D) = "white" {}
        [MainColor] _Tint ("Tint", Color) = (1, 1, 1, 1)
        _TintRight ("Tint On The Right Side (eyes; alpha 0 = Tint)", Color) = (0, 0, 0, 0)
        _EyeDesat ("Desaturate Base For Eye Tint", Float) = 0.0
        _ShadeThreshold ("Shade Threshold", Range(-1, 1)) = 0.0
        _ShadeSoftness ("Shade Softness", Range(0.001, 0.5)) = 0.06
        _ShadeColor ("Shade Color", Color) = (0.76, 0.72, 0.74, 1)
        _Cutoff ("Alpha Cutoff", Range(0, 1)) = 0.0
        _PaintOn ("Paint On", Float) = 0.0
        _ShirtColor ("Shirt Color", Color) = (0, 0, 0, 0)
        _SleeveColor ("Sleeve Color", Color) = (0, 0, 0, 0)
        _PantsColor ("Pants Color", Color) = (0, 0, 0, 0)
        _BootColor ("Boot Color", Color) = (0, 0, 0, 0)
        _GloveColor ("Glove Color", Color) = (0, 0, 0, 0)
        _CuffColor ("Cuff Color", Color) = (0, 0, 0, 0)
        _SleeveTo ("Sleeve To", Float) = 0.0
        _CuffFrom ("Cuff From", Float) = 0.0
        _BootTop ("Boot Top", Float) = 0.0
        _Waist ("Waist", Float) = 0.0
        _Neckline ("Neckline", Float) = 0.0
        [HideInInspector] _SrcBlend ("Src Blend", Float) = 1.0
        [HideInInspector] _DstBlend ("Dst Blend", Float) = 0.0
        [HideInInspector] _ZWrite ("ZWrite", Float) = 1.0
        _Cull ("Cull", Float) = 2.0
        [Header(Hair shine on Medium and High)]
        _HairShine ("Hair Shine (hair materials only)", Float) = 0.0
        _HairToneOn ("Hair Second Colour On", Float) = 0.0
        _Tint2 ("Hair Second Colour", Color) = (0, 0, 0, 1)
        _HairTone ("Hair Tone (style, start, soft, -)", Vector) = (0, 0.55, 0.6, 0)
        _ShineStrength ("Shine Strength", Range(0, 2)) = 1.0
        _ShineShift ("Shine Shift Along Strand", Range(-1, 1)) = 0.12
        _ShineJitter ("Shine Jitter Per Strand", Range(0, 1)) = 0.06
        _ShineExponent ("Shine Exponent", Range(1, 400)) = 160
        _StrandCount ("Strands Across UV", Float) = 70
        _StrandBreak ("Strand Break In Shine", Range(0, 1)) = 0.15
        _ShadeSaturation ("Shade Takes Hair Hue", Range(0, 1)) = 0.6
        _RimStrength ("Rim Strength", Range(0, 1)) = 0.18
        _ShineMask ("Shine Masked By Vertex Red", Float) = 0.0
        [Header(Skin, Medium and High graphics)]
        _SkinPart ("Skin Part (0 none, 1 body, 2 face)", Float) = 0.0
        _Freckles ("Freckles (face, High)", Range(0, 1)) = 0.0
        [Header(Shade of a hood on the face, HeavyArmour.Leather)]
        _HoodUp ("Height Plane Over The Bind Pose", Vector) = (0, 1, 0, 0)
        _HoodSide ("Side Plane Over The Bind Pose", Vector) = (1, 0, 0, 0)
        _HoodShade ("Hood Shade (from, whole, bow at the sides, strength)", Vector) = (0, 1, 0, 0)
        [Header(Skin not drawn under a garment)]
        _Cover0 ("Covered 0 (bind pose low, high, inner, outer)", Vector) = (0, 0, 0, 0)
        _Cover1 ("Covered 1", Vector) = (0, 0, 0, 0)
        _Cover2 ("Covered 2", Vector) = (0, 0, 0, 0)
        _Cover3 ("Covered 3", Vector) = (0, 0, 0, 0)
        [Header(Painted stockings on leg skin)]
        _StockingColor ("Stocking Color", Color) = (0, 0, 0, 0)
        _StockingTop ("Stocking Top", Float) = 0.0
        _StockingBand ("Stocking Band", Float) = 0.0
        _StockingSheer ("Stocking Sheer", Range(0, 1)) = 0.75
        _StockingStretch ("Stocking Stretch", Range(0, 1)) = 0.55
        _StockingEdge ("Stocking Edge", Float) = 3.0
        _StockingDent ("Stocking Dent", Float) = 0.0
        _StockingBulge ("Stocking Bulge", Float) = 0.0
        _StockingBulgeWidth ("Stocking Bulge Width", Float) = 0.0
        _StockingDriveL ("Stocking Drive L", Vector) = (0, 0, 0, 0)
        _StockingDriveR ("Stocking Drive R", Vector) = (0, 0, 0, 0)
        _StockingBandStyle ("Stocking Band Style (0 plain, 1 ribbed, 2 lace)", Float) = 0.0
        _StockingLegCentreL ("Stocking Leg Centre L (lowerXZ, upperXZ)", Vector) = (0, 0, 0, 0)
        _StockingLegCentreR ("Stocking Leg Centre R (lowerXZ, upperXZ)", Vector) = (0, 0, 0, 0)
        [NoScaleOffset] _StockingKnitMap ("Stocking Knit Mask", 2D) = "gray" {}
        [NoScaleOffset] _StockingJerseyMap ("Stocking Jersey Mask", 2D) = "gray" {}
        [NoScaleOffset] _StockingLaceMap ("Stocking Lace Mask", 2D) = "white" {}
        [NoScaleOffset] _StockingLace2Map ("Stocking Wave Lace Mask", 2D) = "white" {}
        [NoScaleOffset] _StockingKnitNormal ("Stocking Knit Normal (High)", 2D) = "bump" {}
        [NoScaleOffset] _StockingJerseyNormal ("Stocking Band Normal (High)", 2D) = "bump" {}
        _StockingColor2 ("Stocking Stripe Color", Color) = (0, 0, 0, 0)
        _StockingBandColor ("Stocking Band Color (alpha 0 = stocking color)", Color) = (0, 0, 0, 0)
        _StockingPattern ("Stocking Pattern (0 plain, 1 stripes, 2 top stripes, 3 fishnet)", Float) = 0.0
        _StockingStripe ("Stocking Stripe (pitch, first below band, width, gap; leg units)", Vector) = (0, 0, 0, 0)
        _StockingNet ("Stocking Net (cell m, thread m, far coverage or 0 = thread average)", Vector) = (0, 0, 0, 0)
        _StockingWeltFrom ("Stocking Welt From (leg units)", Float) = 10.0
        _StockingUp ("Stocking Mesh Up", Vector) = (0, 1, 0, 0)
        _StockingBowColor ("Stocking Bow Color", Color) = (0, 0, 0, 0)
        _StockingGarter ("Stocking Garter (belt bottom, belt top in torso pos, strap half width m; 0 = none)", Vector) = (0, 0, 0, 0)
        _StockingForward ("Stocking Mesh Forward", Vector) = (0, 0, 1, 0)
        _StockingWaist ("Stocking Waist (torso pos, band, bulge width; 0 = no tights)", Vector) = (0, 0, 0, 0)
        [Header(Right leg stocking (same meaning as the left leg above))]
        _StockingColorR ("Stocking Color R", Color) = (0, 0, 0, 0)
        _StockingTopR ("Stocking Top R", Float) = 0.0
        _StockingBandR ("Stocking Band R", Float) = 0.0
        _StockingSheerR ("Stocking Sheer R", Range(0, 1)) = 0.75
        _StockingStretchR ("Stocking Stretch R", Range(0, 1)) = 0.55
        _StockingBandStyleR ("Stocking Band Style R", Float) = 0.0
        _StockingColor2R ("Stocking Stripe Color R", Color) = (0, 0, 0, 0)
        _StockingBandColorR ("Stocking Band Color R", Color) = (0, 0, 0, 0)
        _StockingPatternR ("Stocking Pattern R", Float) = 0.0
        _StockingStripeR ("Stocking Stripe R", Vector) = (0, 0, 0, 0)
        _StockingNetR ("Stocking Net R", Vector) = (0, 0, 0, 0)
        _StockingWeltFromR ("Stocking Welt From R", Float) = 10.0
        _StockingBowColorR ("Stocking Bow Color R", Color) = (0, 0, 0, 0)
        _StockingGarterR ("Stocking Garter R", Vector) = (0, 0, 0, 0)
        _LegPlateColor ("Leg Armour Plate Color", Color) = (0.70, 0.72, 0.76, 1)
        _StockingTrimColor ("Stocking Trim Color", Color) = (0, 0, 0, 0)
        _StockingStrapColor ("Stocking Strap Color", Color) = (0, 0, 0, 0)
        _StockingMetalColor ("Stocking Metal Color", Color) = (0, 0, 0, 0)
        _StockingLacing ("Stocking Lacing (on, start below band, length, pitch; leg units)", Vector) = (0, 0, 0, 0)
        _StockingTrimColorR ("Stocking Trim Color R", Color) = (0, 0, 0, 0)
        _StockingStrapColorR ("Stocking Strap Color R", Color) = (0, 0, 0, 0)
        _StockingMetalColorR ("Stocking Metal Color R", Color) = (0, 0, 0, 0)
        _StockingLacingR ("Stocking Lacing R", Vector) = (0, 0, 0, 0)
        [Header(Civil gloves arm warmers and sleeves R is the right arm)]
        _ArmWearColor ("ArmWearColor", Color) = (0, 0, 0, 0)
        _ArmWearColor2 ("ArmWearColor2", Color) = (0, 0, 0, 0)
        _ArmWearCuffColor ("ArmWearCuffColor", Color) = (0, 0, 0, 0)
        _ArmWearBandColor ("ArmWearBandColor", Color) = (0, 0, 0, 0)
        _ArmWearTrimColor ("ArmWearTrimColor", Color) = (0, 0, 0, 0)
        _ArmWearMetalColor ("ArmWearMetalColor", Color) = (0, 0, 0, 0)
        _ArmWearLeatherColor ("ArmWearLeatherColor", Color) = (0, 0, 0, 0)
        _ArmWearShape ("Arm Wear Shape (from, to, cuff m, pattern)", Vector) = (0, 0, 0, 0)
        _ArmWearHand ("Arm Wear Hand (mode, knuckle pos, middle finger forward, point half width)", Vector) = (0, 0, 0, 0)
        _ArmWearNet ("Arm Wear Net (cell, thread, far, stripe pitch; m)", Vector) = (0, 0, 0, 0)
        _ArmWearFabric ("Arm Wear Fabric (trim m, opacity, arm length m, 0)", Vector) = (0, 0, 0, 0)
        _ArmWearColorR ("ArmWearColorR", Color) = (0, 0, 0, 0)
        _ArmWearColor2R ("ArmWearColor2R", Color) = (0, 0, 0, 0)
        _ArmWearCuffColorR ("ArmWearCuffColorR", Color) = (0, 0, 0, 0)
        _ArmWearBandColorR ("ArmWearBandColorR", Color) = (0, 0, 0, 0)
        _ArmWearTrimColorR ("ArmWearTrimColorR", Color) = (0, 0, 0, 0)
        _ArmWearMetalColorR ("ArmWearMetalColorR", Color) = (0, 0, 0, 0)
        _ArmWearLeatherColorR ("ArmWearLeatherColorR", Color) = (0, 0, 0, 0)
        _ArmWearShapeR ("ArmWearShapeR", Vector) = (0, 0, 0, 0)
        _ArmWearHandR ("ArmWearHandR", Vector) = (0, 0, 0, 0)
        _ArmWearNetR ("ArmWearNetR", Vector) = (0, 0, 0, 0)
        _ArmWearFabricR ("ArmWearFabricR", Vector) = (0, 0, 0, 0)
        _ArmWearAxisL ("ArmWearAxisL (bind pose)", Vector) = (0, 0, 0, 0)
        _ArmWearAxisR ("ArmWearAxisR (bind pose)", Vector) = (0, 0, 0, 0)
        _ArmWearDirL ("ArmWearDirL (bind pose)", Vector) = (0, 0, 0, 0)
        _ArmWearDirR ("ArmWearDirR (bind pose)", Vector) = (0, 0, 0, 0)
        [Header(Face paint and brows)]
        _FaceEye ("Face Eye Landmark (eyeX, eyeY, eyeZ, 0)", Vector) = (0, 0, 0, 0)
        _FaceMouth ("Face Mouth Landmark (mouthX, mouthY, mouthZ, 0)", Vector) = (0, 0, 0, 0)
        _FaceBrow ("Face Brow Landmark (browX, browZ, faceZMin, faceZMax)", Vector) = (0, 0, 0, 0)
        _FaceBlush ("Face Blush Strength", Range(0, 1)) = 0.0
        _FaceMark ("Face Beauty Mark (x, z, radius, on)", Vector) = (0, 0, 0, 0)
        _LipColor ("Lipstick Color (alpha = strength)", Color) = (0, 0, 0, 0)
        _EyeshadowColor ("Eyeshadow Color (alpha = strength)", Color) = (0, 0, 0, 0)
        _EyelineColor ("Eyeliner Override Color (alpha > 0.5 = on)", Color) = (0, 0, 0, 0)
        _PupilShape ("Pupil Shape (style 0..4, radius uv, 0, 0)", Vector) = (0, 0, 0, 0)
        _BrowWarp ("Brow Warp (arch, invThick, shortCut, on)", Vector) = (0, 1, 0, 0)
        _BeardStyle ("Beard Style (0 none, 1..6 styles)", Float) = 0.0
        _BeardColor ("Beard Color", Color) = (0, 0, 0, 0)
        [Header(Scars and tattoos on skin)]
        _Mark0Pos ("Mark 1 Centre and Axis (x, y, z, axisId)", Vector) = (0, 0, 0, 0)
        _Mark0Params ("Mark 1 Params (size, rotRad, shape, mirror)", Vector) = (0, 0, 0, 0)
        _Mark0Color ("Mark 1 Color", Color) = (0, 0, 0, 0)
        _Mark1Pos ("Mark 2 Centre and Axis (x, y, z, axisId)", Vector) = (0, 0, 0, 0)
        _Mark1Params ("Mark 2 Params (size, rotRad, shape, mirror)", Vector) = (0, 0, 0, 0)
        _Mark1Color ("Mark 2 Color", Color) = (0, 0, 0, 0)
        _Mark2Pos ("Mark 3 Centre and Axis (x, y, z, axisId)", Vector) = (0, 0, 0, 0)
        _Mark2Params ("Mark 3 Params (size, rotRad, shape, mirror)", Vector) = (0, 0, 0, 0)
        _Mark2Color ("Mark 3 Color", Color) = (0, 0, 0, 0)
        [Header(Painted underwear on body skin)]
        _UnderOn ("Underwear On", Float) = 0.0
        _UnderColor ("Underwear Color", Color) = (0.08, 0.08, 0.09, 1)
        _UnderColor2 ("Underwear Pattern Color", Color) = (0, 0, 0, 0)
        _UnderTrimColor ("Underwear Trim Color", Color) = (0, 0, 0, 0)
        _UnderOverlayColor ("Underwear Overlay Color", Color) = (0, 0, 0, 0)
        _UnderMetrics0 ("Underwear Metrics 0 (crotchH, hipCentreF, hipHalfW, neckH)", Vector) = (0, 0, 0.16, 0.55)
        _UnderMetrics1 ("Underwear Metrics 1 (nippleS, nippleH, nippleF, 0)", Vector) = (0.09, 0.40, 0.14, 0)
        _UnderStyle ("Underwear Style (fabric, pattern, trim, bandWidth)", Vector) = (0, 0, 0, 0)
        _UnderBottom0 ("Underwear Bottom 0 (waistF, waistB, sideH, legDrop)", Vector) = (0.13, 0.15, 0.11, 0)
        _UnderBottom1 ("Underwear Bottom 1 (gussetF, gussetB, taperF, taperB)", Vector) = (0.24, 0.36, 0.6, 0.9)
        _UnderBottom2 ("Underwear Bottom 2 (curveF, curveB, hasBottom, 0)", Vector) = (1.4, 1.1, 1, 0)
        _UnderTop0 ("Underwear Top 0 (topStyle, cupRadius, cupLower, cupUpper)", Vector) = (0, 0.078, 0.85, 0.85)
        _UnderTop1 ("Underwear Top 1 (cupDepth, topBandW, strapW, strapOffset)", Vector) = (0.11, 0.022, 0.012, 0)
        _UnderTop2 ("Underwear Top 2 (halter, neckF, neckB, armholeU)", Vector) = (0, 0.05, 0.02, 0.76)
        _UnderTop3 ("Underwear Top 3 (nameTag, frontFlap, flapH, corsetLow)", Vector) = (0, 0, 0.07, 0.14)
        _UnderOverlay ("Underwear Overlay (fabric, hem, split, 0)", Vector) = (4, -0.02, 0.55, 0)
        [NoScaleOffset] _UnderLaceMap ("Underwear Floral Lace Mask", 2D) = "white" {}
        [NoScaleOffset] _UnderNormalMap ("Underwear Fabric Normal (High)", 2D) = "bump" {}
        [NoScaleOffset] _UnderDetailMap ("Underwear Fabric Weave (R colour, G roughness)", 2D) = "gray" {}
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);
        TEXTURE2D(_StockingKnitMap);
        SAMPLER(sampler_StockingKnitMap);
        TEXTURE2D(_StockingJerseyMap);
        SAMPLER(sampler_StockingJerseyMap);
        TEXTURE2D(_StockingLaceMap);
        SAMPLER(sampler_StockingLaceMap);
        TEXTURE2D(_StockingLace2Map); // these three share the samplers above (fewer sampler slots)
        TEXTURE2D(_StockingKnitNormal);
        TEXTURE2D(_StockingJerseyNormal);
        TEXTURE2D(_UnderLaceMap); // shares sampler_StockingLaceMap
        TEXTURE2D(_UnderNormalMap); // these two share sampler_StockingKnitMap
        TEXTURE2D(_UnderDetailMap);

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _Tint;
            half4 _TintRight;
            half _EyeDesat;
            half _ShadeThreshold;
            half _ShadeSoftness;
            half4 _ShadeColor;
            half _Cutoff;
            half _PaintOn;
            half4 _ShirtColor;
            half4 _SleeveColor;
            half4 _PantsColor;
            half4 _BootColor;
            half4 _GloveColor;
            half4 _CuffColor;
            float _SleeveTo;
            float _CuffFrom;
            float _BootTop;
            float _Waist;
            float _Neckline;
            half _HairShine;
            half _HairToneOn;
            half4 _Tint2;
            float4 _HairTone;
            half _ShineStrength;
            half _ShineShift;
            half _ShineJitter;
            half _ShineExponent;
            float _StrandCount;
            half _StrandBreak;
            half _ShadeSaturation;
            half _RimStrength;
            half _ShineMask;
            half _SkinPart;
            half _Freckles;
            float4 _HoodUp;
            float4 _HoodSide;
            float4 _HoodShade;
            float4 _Cover0;
            float4 _Cover1;
            float4 _Cover2;
            float4 _Cover3;
            half4 _StockingColor;
            float _StockingTop;
            float _StockingBand;
            half _StockingSheer;
            half _StockingStretch;
            half _StockingEdge;
            float _StockingDent;
            float _StockingBulge;
            float _StockingBulgeWidth;
            float4 _StockingDriveL;
            float4 _StockingDriveR;
            half _StockingBandStyle;
            float4 _StockingLegCentreL;
            float4 _StockingLegCentreR;
            half4 _StockingColor2;
            half4 _StockingBandColor;
            half _StockingPattern;
            float4 _StockingStripe;
            float4 _StockingNet;
            float _StockingWeltFrom;
            float4 _StockingWaist;
            float4 _StockingUp;
            float4 _StockingForward;
            half4 _StockingBowColor;
            float4 _StockingGarter;
            half4 _StockingColorR;
            float _StockingTopR;
            float _StockingBandR;
            half _StockingSheerR;
            half _StockingStretchR;
            half _StockingBandStyleR;
            half4 _StockingColor2R;
            half4 _StockingBandColorR;
            half _StockingPatternR;
            float4 _StockingStripeR;
            float4 _StockingNetR;
            float _StockingWeltFromR;
            half4 _StockingBowColorR;
            float4 _StockingGarterR;
            half4 _LegPlateColor;
            half4 _StockingTrimColor;
            half4 _StockingStrapColor;
            half4 _StockingMetalColor;
            float4 _StockingLacing;
            half4 _StockingTrimColorR;
            half4 _StockingStrapColorR;
            half4 _StockingMetalColorR;
            float4 _StockingLacingR;
            half4 _ArmWearColor;
            half4 _ArmWearColor2;
            half4 _ArmWearCuffColor;
            half4 _ArmWearBandColor;
            half4 _ArmWearTrimColor;
            half4 _ArmWearMetalColor;
            half4 _ArmWearLeatherColor;
            float4 _ArmWearShape;
            float4 _ArmWearHand;
            float4 _ArmWearNet;
            float4 _ArmWearFabric;
            half4 _ArmWearColorR;
            half4 _ArmWearColor2R;
            half4 _ArmWearCuffColorR;
            half4 _ArmWearBandColorR;
            half4 _ArmWearTrimColorR;
            half4 _ArmWearMetalColorR;
            half4 _ArmWearLeatherColorR;
            float4 _ArmWearShapeR;
            float4 _ArmWearHandR;
            float4 _ArmWearNetR;
            float4 _ArmWearFabricR;
            float4 _ArmWearAxisL;
            float4 _ArmWearAxisR;
            float4 _ArmWearDirL;
            float4 _ArmWearDirR;
            float4 _FaceEye;
            float4 _FaceMouth;
            float4 _FaceBrow;
            half _FaceBlush;
            float4 _FaceMark;
            half4 _LipColor;
            half4 _EyeshadowColor;
            half4 _EyelineColor;
            float4 _PupilShape;
            float4 _BrowWarp;
            half _BeardStyle;
            half4 _BeardColor;
            float4 _Mark0Pos;
            float4 _Mark0Params;
            half4 _Mark0Color;
            float4 _Mark1Pos;
            float4 _Mark1Params;
            half4 _Mark1Color;
            float4 _Mark2Pos;
            float4 _Mark2Params;
            half4 _Mark2Color;
            half _UnderOn;
            half4 _UnderColor;
            half4 _UnderColor2;
            half4 _UnderTrimColor;
            half4 _UnderOverlayColor;
            float4 _UnderMetrics0;
            float4 _UnderMetrics1;
            float4 _UnderStyle;
            float4 _UnderBottom0;
            float4 _UnderBottom1;
            float4 _UnderBottom2;
            float4 _UnderTop0;
            float4 _UnderTop1;
            float4 _UnderTop2;
            float4 _UnderTop3;
            float4 _UnderOverlay;
        CBUFFER_END

        // Global, set by GraphicsApplier: 1 on Low (or with the option off), 0 (never set) keeps the shine.
        half _GremioHairShineOff;
        // Global, set by GraphicsApplier to the skin level minus 2 (Low -2, Medium -1, High 0), so never set means High.
        half _GremioSkinQuality;

        #define HOOD_SHADE_COLOR half3(0.055, 0.022, 0.030) // dark violet (capucha_ligera.py SHADE)

        // Skin look on Medium (Smooth) and High (Detailed); Low keeps the shared grey shade.
        #define SKIN_SHADE_COLOR half3(0.80, 0.60, 0.58)
        #define SKIN_SOFTNESS_HIGH 0.10
        #define SKIN_MOTTLE_FREQ 7.0
        #define SKIN_MOTTLE_GREEN 0.045
        #define SKIN_MOTTLE_BLUE 0.06
        #define SKIN_BLUSH_COLOR half3(1.0, 0.80, 0.78)
        #define SKIN_ELBOW_AT 0.50
        #define SKIN_ELBOW_WIDTH 0.06
        #define SKIN_ELBOW_BLUSH 0.55
        #define SKIN_KNUCKLE_AT 1.20
        #define SKIN_KNUCKLE_WIDTH 0.04
        #define SKIN_KNUCKLE_BLUSH 0.55
        #define SKIN_KNEE_AT 0.52
        #define SKIN_KNEE_WIDTH 0.05
        #define SKIN_KNEE_BLUSH 0.65
        #define SKIN_CHEEK_LEFT float2(0.31, 0.33)
        #define SKIN_CHEEK_RIGHT float2(0.69, 0.33)
        #define SKIN_CHEEK_SIZE float2(0.075, 0.045)
        #define SKIN_CHEEK_BLUSH 0.7
        #define SKIN_DETAIL_FADE_START 1.0
        #define SKIN_DETAIL_FADE_END 2.5
        #define SKIN_PORE_FREQ 350.0
        #define SKIN_PORE_DEPTH 0.0004
        #define SKIN_FRECKLE_FREQ 220.0
        #define SKIN_FRECKLE_DARKEN 0.10
        #define SKIN_TERMINATOR_COLOR half3(0.20, 0.04, 0.0)
        #define SKIN_TERMINATOR_WIDTH 0.18
        #define SKIN_RIM 0.35
        #define SKIN_SHEEN 0.06
        #define SKIN_OUTLINE_PX 1.5
        #define SKIN_OUTLINE_FADE_START 15.0
        #define SKIN_OUTLINE_FADE_END 25.0
        #define SKIN_OUTLINE_DARKEN 0.35
        #define STOCKING_COMPRESS_DENSITY 0.3h // extra opacity added where compressed knit bunches (back of knee, ankle)
        #define STOCKING_BUMP_NORM (729.0 / 16.0) // normalises s^4 * (1 - s)^2 to peak at 1.0 (s = 2/3)
        #define STOCKING_MIN_WIDTH 1e-6 // avoids dividing by zero when band or bulge width is 0
        #define STOCKING_FRESNEL_EPS 1e-4h // keeps pow(0, p) finite on grazing lookup
        #define STOCKING_EDGE_MIN 0.01h // lower bound on fresnel exponent so pow stays defined
        #define STOCKING_TWO_PI 6.2831853 // full circle in radians for ribbed band frequency
        #define STOCKING_MIN_RADIUS 1e-4 // lower clamp on horizontal leg radius around the centre line
        #define STOCKING_RIB_SPACING 0.003 // vertical rib pitch around the leg in metres (3 mm)
        #define STOCKING_RIB_DEPTH 0.4h // valley darkening share on ribbed stocking bands (0.25 barely read)
        #define STOCKING_LACE_REPEAT 10.0 // lace opacity tile frequency per metre
        #define STOCKING_LACE_CUTOFF 0.5h // lace mask clip threshold: holes below reveal the leg underneath
        #define STOCKING_KNIT_REPEAT 45.0 // sheer knit mask tile frequency per metre (14 drew coarse streaks that read as leg hair)
        #define STOCKING_KNIT_CONTRAST 0.05h // sheer knit opacity modulation around 0.5 (0.12 read as leg hair)
        #define STOCKING_JERSEY_REPEAT 20.0 // ring jersey mask tile frequency per metre
        #define STOCKING_JERSEY_DARKEN 0.15h // ring jersey darkening share in dark mask texels
        #define STOCKING_NORMAL_STRENGTH 0.7h // knit and band relief from the normal maps on High
        #define STOCKING_SHEEN_POWER 6.0h // nylon sheen highlight exponent down the front of each leg
        #define STOCKING_SHEEN_STRENGTH 0.18h // nylon sheen additive highlight strength on stocking pixels
        #define STOCKING_GARTER_SIDE_ANGLE 1.4 // outer garter strap angle from the front of the leg (rad, ~80 deg)
        #define STOCKING_WELT_OPACITY 0.9h // reinforced top or tights panty: denser knit
        #define STOCKING_PI 3.14159265
        #define STOCKING_ONE_LEG_CUT 0.93 // one-leg tights: the bare leg keeps the panty above this leg position
        #define STOCKING_RIP_CELL_U 0.06 // ripped: one possible hole per 6 x 8 cm cell of leg surface (m)
        #define STOCKING_RIP_CELL_H 0.08
        #define STOCKING_RIP_CHANCE 0.4 // share of cells with a hole
        #define STOCKING_RIP_MIN 0.005 // hole half size range (m): 1 to 3 cm holes
        #define STOCKING_RIP_MAX 0.015
        #define STOCKING_RUN_MIN 0.03 // ladder (run) length range from a hole (m)
        #define STOCKING_RUN_MAX 0.08
        #define STOCKING_RUN_HALF 0.001 // ladder half width (m)
        #define STOCKING_RUN_SHEER 0.65h // share of opacity a ladder loses
        #define STOCKING_RIP_RIM 0.0015 // rolled, denser nylon edge around each hole (m)
        #define STOCKING_RIP_WOBBLE 0.16 // irregular hole outline (share of its radius)
        #define STOCKING_SEAM_HALF 0.00125 // back seam half width (m; 2.5 mm line)
        #define STOCKING_SEAM_DARKEN 0.6h // seam colour = knit x this
        #define STOCKING_SEAM_OPACITY 0.9h
        #define STOCKING_GRADIENT_FROM 0.1 // gradient: share of the stocking height where Color starts fading
        #define STOCKING_GRADIENT_TO 0.9 // ...and where it is all Color2
        #define STOCKING_DAMASK_U 0.05 // damask motif cell (m), rows offset by half a cell
        #define STOCKING_DAMASK_H 0.07
        #define STOCKING_RUNE_COLUMN 0.03 // rune column width down the front of the leg (m)
        #define STOCKING_RUNE_PITCH 0.04 // one glyph every 4 cm (m)
        #define STOCKING_RUNE_W 0.012 // glyph box (m)
        #define STOCKING_RUNE_H 0.016
        #define STOCKING_RUNE_STROKE 0.0012 // glyph stroke width (m)
        #define STOCKING_RUNE_RAIL 0.0008 // thin rails on both column edges (m)
        #define STOCKING_RUNE_GLOW 1.3h // runes are a touch brighter than their colour (faint magic)
        #define STOCKING_ARGYLE_W 0.04 // argyle diamond (m)
        #define STOCKING_ARGYLE_H 0.06
        #define STOCKING_ARGYLE_LINE 0.001 // argyle overstripe width (m)
        #define STOCKING_STIRRUP_TOE 0.09 // stirrup: toes bare this far ahead of the ankle line (m)
        #define STOCKING_STIRRUP_HEEL 0.015 // heel bare this far behind the ankle line (m)...
        #define STOCKING_STIRRUP_HEEL_TOP 0.07 // ...and below this height (m)
        #define STOCKING_STIRRUP_FOOT_TOP 0.12 // the toe cut only reaches this high (m)
        #define STOCKING_BANDAGE_ANGLE 0.35 // bandage wrap slope (rad, 20 deg)
        #define STOCKING_BANDAGE_PITCH 0.022 // one wrap every 2.2 cm along the slope: 2.5 cm strips overlap (m)
        #define STOCKING_BANDAGE_LINE 0.0008 // dark overlap edge line (m)
        #define STOCKING_BANDAGE_SHADE 0.7h // strip shading where it tucks under the next wrap (0.82 read flat)
        #define STOCKING_BANDAGE_LIP 1.06h // the wrap's overlapping lip catches a little light
        #define STOCKING_BANDAGE_EDGE_DARKEN 0.35h
        #define STOCKING_BANDAGE_BOTTOM 0.08 // bandages start above the ankle (m)
        #define STOCKING_PATTERN_RIPPED 5 // StockingPattern values (HumanBody passes them as numbers)
        #define STOCKING_PATTERN_SEAM 6
        #define STOCKING_PATTERN_GRADIENT 7
        #define STOCKING_PATTERN_SPLIT 8
        #define STOCKING_PATTERN_DAMASK 9
        #define STOCKING_PATTERN_RUNES 10
        #define STOCKING_PATTERN_ARGYLE 11
        #define STOCKING_PATTERN_STIRRUP 12
        #define STOCKING_PATTERN_BANDAGE 13
        #define STOCKING_PART_BOW 2 // band ring part flags (UV5.w, HumanBody): bow, strap, metal, trim
        #define STOCKING_PART_STRAP 3
        #define STOCKING_PART_METAL 4
        #define STOCKING_PART_PLATE 6 // leg armour plates (HumanBody.SetLegPlates), not part of a stocking
        #define STOCKING_FABRIC_DARKEN 0.25h // jersey grain on strap leather and fabric trims
        #define STOCKING_METAL_RIM 0.6h // metal brightens toward grazing angles
        #define STOCKING_LACE_SLIT_HALF 0.01 // laced slit half width (m)
        #define STOCKING_LACE_CORD_HALF 0.001 // lacing cord half width (m)
        #define STOCKING_LACE_HEM 0.0015 // darker hem along both slit edges (m)
        #define STOCKING_LACE_HEM_DARKEN 0.6h
        #define STOCKING_NET_STRETCH_THIN 0.4 // share of fishnet thread width lost at full joint stretch
        #define STOCKING_NET_EDGE 0.6h // fishnet holes close up toward the silhouette edge by this much
        #define STOCKING_NET_FADE_FROM 0.2 // fishnet cells per pixel where the net starts fading to its average
        #define STOCKING_NET_FADE_SPAN 0.3 // ...and the span over which it fully becomes the average (no shimmer far away)

        // 0..1 inside [from, to] along x, antialiased by the pixel footprint aa.
        float StockingStripeBand(float x, float from, float to, float aa)
        {
            return saturate((x - from) / aa + 0.5) * saturate((to - x) / aa + 0.5);
        }

        // Lace band styles: 2 Fabric Lace 050, 4 the wave lace (Fabric Lace 049).
        bool StockingIsLace(int style) { return style == 2 || style == 4; }

        // Lace band mask (1 thread, 0 hole) at the leg coordinates.
        half StockingLaceMask(float2 legUV, int style)
        {
            float2 uv = legUV * STOCKING_LACE_REPEAT;
            half wave = SAMPLE_TEXTURE2D(_StockingLace2Map, sampler_StockingLaceMap, uv).r;
            half flower = SAMPLE_TEXTURE2D(_StockingLaceMap, sampler_StockingLaceMap, uv).r;
            return style == 4 ? wave : flower;
        }

        // One leg's stocking (the left leg's properties carry no suffix, the right leg's end in R).
        struct StockingSide
        {
            half4 color;
            float top;
            float band;
            half sheer;
            half stretch;
            half bandStyle;
            half4 color2;
            half4 bandColor;
            half pattern;
            float4 stripe;
            float4 net;
            float weltFrom;
            half4 bowColor;
            float4 garter;
            half4 trimColor;
            half4 strapColor;
            half4 metalColor;
            float4 lacing;
        };

        // The stocking of the leg at mesh x (Left bones sit at -x).
        StockingSide StockingSideAt(float x)
        {
            bool right = x > 0.0;
            StockingSide s;
            s.color = right ? _StockingColorR : _StockingColor;
            s.top = right ? _StockingTopR : _StockingTop;
            s.band = right ? _StockingBandR : _StockingBand;
            s.sheer = right ? _StockingSheerR : _StockingSheer;
            s.stretch = right ? _StockingStretchR : _StockingStretch;
            s.bandStyle = right ? _StockingBandStyleR : _StockingBandStyle;
            s.color2 = right ? _StockingColor2R : _StockingColor2;
            s.bandColor = right ? _StockingBandColorR : _StockingBandColor;
            s.pattern = right ? _StockingPatternR : _StockingPattern;
            s.stripe = right ? _StockingStripeR : _StockingStripe;
            s.net = right ? _StockingNetR : _StockingNet;
            s.weltFrom = right ? _StockingWeltFromR : _StockingWeltFrom;
            s.bowColor = right ? _StockingBowColorR : _StockingBowColor;
            s.garter = right ? _StockingGarterR : _StockingGarter;
            s.trimColor = right ? _StockingTrimColorR : _StockingTrimColor;
            s.strapColor = right ? _StockingStrapColorR : _StockingStrapColor;
            s.metalColor = right ? _StockingMetalColorR : _StockingMetalColor;
            s.lacing = right ? _StockingLacingR : _StockingLacing;
            return s;
        }

        // Diamond fishnet coverage (1 thread, 0 hole) from the diagonal cell coordinates ab and their pixel footprint aa
        // (taken outside any branch: gradients inside branches blew up the d3d11 compiler); fades to its far coverage.
        half StockingNetCoverage(float2 ab, float2 aa, float strain, float4 netSize)
        {
            float halfW = 0.5 * 1.41421356 * netSize.y / max(netSize.x, STOCKING_MIN_WIDTH);
            halfW *= 1.0 - STOCKING_NET_STRETCH_THIN * saturate(strain);
            float2 d = 0.5 - abs(frac(ab) - 0.5);
            float2 lines = 1.0 - saturate((d - halfW) / aa + 0.5);
            half net = (half)max(lines.x, lines.y);
            float open = saturate(1.0 - 2.0 * halfW);
            half avg = netSize.z > 0.0 ? (half)netSize.z : (half)(1.0 - open * open); // z: a darker far look (fine net)
            return lerp(net, avg, (half)saturate((max(aa.x, aa.y) - STOCKING_NET_FADE_FROM) / STOCKING_NET_FADE_SPAN));
        }

        int SkinQualityLevel() { return (int)round(2.0h + _GremioSkinQuality); }

        #define ARMWEAR_PART_BAND 10 // glove mesh flags (UV5.w, HumanBody.Gloves): band, metal, trim, leather
        #define ARMWEAR_PART_METAL 11
        #define ARMWEAR_PART_TRIM 12
        #define ARMWEAR_PART_LEATHER 13
        #define ARMWEAR_DORSAL_SHARP 8.0 // back-of-hand test: bind normal against up, scaled to a soft step
        #define ARMWEAR_LACE_SHARP 8.0h // lace mask to thread / hole

        // One arm's glove (the left arm's properties carry no suffix, the right arm's end in R).
        struct ArmWear
        {
            half4 color;
            half4 color2;
            half4 cuffColor;
            half4 bandColor;
            half4 trimColor;
            half4 metalColor;
            half4 leatherColor;
            float4 shape;
            float4 hand;
            float4 net;
            float4 fabric;
            float4 axis;
            float3 dir;
        };

        // The glove of the arm at mesh x (Left bones sit at -x).
        ArmWear ArmWearAt(float x)
        {
            bool right = x > 0.0;
            ArmWear a;
            a.color = right ? _ArmWearColorR : _ArmWearColor;
            a.color2 = right ? _ArmWearColor2R : _ArmWearColor2;
            a.cuffColor = right ? _ArmWearCuffColorR : _ArmWearCuffColor;
            a.bandColor = right ? _ArmWearBandColorR : _ArmWearBandColor;
            a.trimColor = right ? _ArmWearTrimColorR : _ArmWearTrimColor;
            a.metalColor = right ? _ArmWearMetalColorR : _ArmWearMetalColor;
            a.leatherColor = right ? _ArmWearLeatherColorR : _ArmWearLeatherColor;
            a.shape = right ? _ArmWearShapeR : _ArmWearShape;
            a.hand = right ? _ArmWearHandR : _ArmWearHand;
            a.net = right ? _ArmWearNetR : _ArmWearNet;
            a.fabric = right ? _ArmWearFabricR : _ArmWearFabric;
            a.axis = right ? _ArmWearAxisR : _ArmWearAxisL;
            a.dir = (right ? _ArmWearDirR : _ArmWearDirL).xyz;
            return a;
        }

        // Bind-pose arm coordinates: (distance round the arm, distance along it from the shoulder), in metres.
        // The branch cut sits on the underside of the arm.
        float2 ArmWearUV(float3 bindPos, ArmWear a)
        {
            float3 d = bindPos - a.axis.xyz;
            float along = dot(d, a.dir);
            float3 perp = d - a.dir * along;
            float3 e1 = normalize(_StockingUp.xyz - a.dir * dot(_StockingUp.xyz, a.dir) + 1e-6);
            float3 e2 = cross(a.dir, e1);
            float r = max(length(perp), STOCKING_MIN_RADIUS);
            return float2(atan2(dot(perp, e2), dot(perp, e1)) * r, along);
        }

        // Two-colour hair, where along the strand the second colour takes over; mirrors Core HairTone.Ramp
        // (_HairTone: x style 0 tips, 1 roots, 2 streaks, 3 back and tails, 4 bangs; y start; z soft, 0..1).
        float HairToneRamp(float along)
        {
            float soft = _HairTone.z * 0.5;
            float ramp = soft < 1e-4 ? step(_HairTone.y, along) : smoothstep(_HairTone.y - soft, _HairTone.y + soft, along);
            int style = (int)round(_HairTone.x);
            if (style == 1) return 1.0 - ramp;
            if (style == 3) return _HairTone.z < 1e-4 ? 1.0 : smoothstep(0.0, _HairTone.z, along);
            if (style == 2 || style == 4) return 1.0;
            return ramp;
        }

        // Bind-pose cylindrical leg coordinates: (distance around leg in metres, bind height in metres), in the mesh's
        // own up / forward axes (HumanBody; the VRoid mesh is -Z up). Branch cut sits at the back of the leg.
        float2 StockingLegUV(float3 bindPos, float legPos)
        {
            bool isRight = bindPos.x > 0.0; // mesh space: Right bones sit at +x (HumanBody)
            float4 centre = isRight ? _StockingLegCentreR : _StockingLegCentreL;
            float t = saturate((legPos - SKIN_KNEE_AT) / (1.0 - SKIN_KNEE_AT));
            float2 legCentreXZ = lerp(centre.xy, centre.zw, t);
            float3 side = cross(_StockingUp.xyz, _StockingForward.xyz);
            float2 relXZ = float2(dot(bindPos, side), dot(bindPos, _StockingForward.xyz)) - legCentreXZ;
            float radius = max(length(relXZ), STOCKING_MIN_RADIUS);
            float angle = radius > STOCKING_MIN_RADIUS ? atan2(relXZ.x, relXZ.y) : 0.0;
            return float2(angle * radius, dot(bindPos, _StockingUp.xyz));
        }

        // Horizontal distance from the leg centre line (same centre as StockingLegUV).
        float StockingLegRadius(float3 bindPos, float legPos)
        {
            bool isRight = bindPos.x > 0.0;
            float4 centre = isRight ? _StockingLegCentreR : _StockingLegCentreL;
            float t = saturate((legPos - SKIN_KNEE_AT) / (1.0 - SKIN_KNEE_AT));
            float3 side = cross(_StockingUp.xyz, _StockingForward.xyz);
            float2 relXZ = float2(dot(bindPos, side), dot(bindPos, _StockingForward.xyz)) - lerp(centre.xy, centre.zw, t);
            return length(relXZ);
        }

        // Whether the leg at mesh x wears a stocking (Left bones sit at -x).
        bool StockingSideOn(float x)
        {
            return (x > 0.0 ? _StockingColorR.a : _StockingColor.a) > 0.5h;
        }

        // Whether the leg at mesh x shows its band ring (bandages have none).
        bool StockingRingOn(float x)
        {
            return StockingSideOn(x) && (int)round(x > 0.0 ? _StockingPatternR : _StockingPattern) != STOCKING_PATTERN_BANDAGE;
        }

        float StockingHash21(float2 p)
        {
            p = frac(p * float2(0.1031, 0.1030));
            p += dot(p, p.yx + 33.33);
            return frac((p.x + p.y) * p.x);
        }

        float StockingSegDist(float2 p, float2 a, float2 b)
        {
            float2 pa = p - a, ba = b - a;
            float h = saturate(dot(pa, ba) / max(dot(ba, ba), 1e-6));
            return length(pa - ba * h);
        }

        // Ripped: x = hole (skin), y = ladder run below or above it, z = rolled rim. uv in leg metres, aa its pixel footprint.
        float3 StockingRips(float2 uv, float2 aa)
        {
            float2 cell = float2(STOCKING_RIP_CELL_U, STOCKING_RIP_CELL_H);
            float2 id = floor(uv / cell);
            float hole = 0.0, ladder = 0.0, rim = 0.0;
            [unroll] for (int dy = -1; dy <= 1; dy++)
            {
                float2 cid = id + float2(0.0, dy);
                if (StockingHash21(cid) < STOCKING_RIP_CHANCE)
                {
                    float r1 = StockingHash21(cid + 17.3), r2 = StockingHash21(cid + 41.7), r3 = StockingHash21(cid + 73.1);
                    float2 c = (cid + float2(0.25 + 0.5 * r1, 0.25 + 0.5 * r2)) * cell;
                    float2 rad = float2(lerp(STOCKING_RIP_MIN, STOCKING_RIP_MAX, r3), lerp(STOCKING_RIP_MIN, STOCKING_RIP_MAX, r2) * 1.3);
                    float2 qh = (uv - c) / rad;
                    float th = atan2(qh.y, qh.x);
                    float e = length(qh) * (1.0 + STOCKING_RIP_WOBBLE * sin(5.0 * th + 6.2832 * r1) + 0.5 * STOCKING_RIP_WOBBLE * sin(11.0 * th + 6.2832 * r3)); // torn, not cut
                    float px = max(aa.x / rad.x, aa.y / rad.y);
                    hole = max(hole, saturate((1.0 - e) / px + 0.5));
                    float rimE = STOCKING_RIP_RIM / min(rad.x, rad.y);
                    rim = max(rim, saturate((e - 1.0) / px + 0.5) * saturate((1.0 + rimE - e) / px + 0.5));
                    float runLen = lerp(STOCKING_RUN_MIN, STOCKING_RUN_MAX, r1);
                    float along = (uv.y - c.y) * (r2 > 0.5 ? -1.0 : 1.0);
                    float inRun = step(0.0, along) * saturate((runLen - along) / runLen);
                    ladder = max(ladder, inRun * saturate((STOCKING_RUN_HALF - abs(uv.x - c.x)) / aa.x + 0.5));
                }
            }
            return float3(hole, ladder, rim);
        }

        // Damask: four-petal medallion, broken ring and diamond lattice, rows offset by half a cell (1 = motif).
        half StockingDamask(float2 uv, float2 aa)
        {
            float2 cell = float2(STOCKING_DAMASK_U, STOCKING_DAMASK_H);
            float2 g = uv / cell;
            g.x += 0.5 * abs(fmod(floor(g.y), 2.0));
            float2 p = frac(g) - 0.5;
            float2 sp = p * float2(1.0, cell.y / cell.x);
            float px = max(aa.x / cell.x, aa.y / cell.x);
            float r = length(sp);
            float th = atan2(sp.x, sp.y);
            float petal = 0.30 * (0.55 + 0.45 * cos(4.0 * th)) - r;
            float ring = (cos(8.0 * th) > 0.2 ? 0.025 : -1.0) - abs(r - 0.40);
            float lattice = 0.015 - abs(abs(p.x) + abs(p.y) - 0.5);
            return (half)saturate(max(petal, max(ring, lattice)) / px + 0.5);
        }

        // Runes: a column down the front with one hashed glyph (four strokes on a 3 x 3 grid) every pitch, and rails.
        half StockingRunes(float2 uv, float2 aa)
        {
            float halfCol = 0.5 * STOCKING_RUNE_COLUMN;
            float id = floor(uv.y / STOCKING_RUNE_PITCH);
            float2 p = float2(uv.x, (frac(uv.y / STOCKING_RUNE_PITCH) - 0.5) * STOCKING_RUNE_PITCH);
            float2 box = 0.5 * float2(STOCKING_RUNE_W, STOCKING_RUNE_H);
            float2 q = p / box;
            float d = 1e3;
            [unroll] for (int k = 0; k < 4; k++)
            {
                int a = (int)floor(StockingHash21(float2(id, k * 3.1)) * 8.999);
                int b = (int)floor(StockingHash21(float2(id, k * 7.7 + 1.3)) * 8.999);
                float2 A = float2(a % 3, a / 3) - 1.0;
                float2 B = float2(b % 3, b / 3) - 1.0;
                if (a == b) B = -A;
                d = min(d, StockingSegDist(q, A, B));
            }
            float glyph = saturate((0.5 * STOCKING_RUNE_STROKE - d * box.x) / aa.x + 0.5);
            float rails = saturate((0.5 * STOCKING_RUNE_RAIL - abs(abs(uv.x) - halfCol)) / aa.x + 0.5);
            return (half)max(glyph * step(abs(uv.x), halfCol), rails);
        }

        // Argyle: x = which diamond colour (0 Color, 1 Color2, soft at the edges), y = thin overstripe.
        float2 StockingArgyle(float2 uv, float2 aa)
        {
            float2 size = float2(STOCKING_ARGYLE_W, STOCKING_ARGYLE_H);
            float2 g = uv / size;
            float2 q = float2(g.x + g.y, g.x - g.y);
            float qa = max(aa.x / size.x + aa.y / size.y, 1e-4);
            float parity = abs(fmod(floor(q.x) + floor(q.y), 2.0));
            float2 dq = abs(frac(q) - 0.5);
            float inside = saturate(min(0.5 - dq.x, 0.5 - dq.y) / qa * 2.0);
            float colour = lerp(0.5, parity, inside);
            float lineW = 0.5 * STOCKING_ARGYLE_LINE / size.x;
            float lineDrawn = max(lineW, 0.75 * qa); // at least a pixel wide, fainter when widened
            float stripe = saturate((lineDrawn - min(dq.x, dq.y)) / qa + 0.5) * (lineW / lineDrawn);
            return float2(colour, stripe);
        }

        // Band dent and flesh roll above the band; shared by all four passes so silhouette, outline and shadow agree.
        bool InCover(float4 c, float z, float x) { return c.y > c.x && z > c.x && z < c.y && x >= c.z && x < c.w; }

        // Skin under a garment that covers it all round is not drawn: it came through the cloth where the body bends.
        bool CoveredSkin(float3 bindPos)
        {
            float z = dot(bindPos, _HoodUp.xyz) + _HoodUp.w;
            float x = abs(dot(bindPos, _HoodSide.xyz) + _HoodSide.w);
            return InCover(_Cover0, z, x) || InCover(_Cover1, z, x) || InCover(_Cover2, z, x) || InCover(_Cover3, z, x);
        }

        float3 ApplyStockingDisplace(float3 positionOS, float3 normalOS, float4 paint, float3 bindPos)
        {
            if ((int)round(paint.x) == 3 && !StockingRingOn(bindPos.x))
                return positionOS;
            int zone = (int)round(paint.x);
            StockingSide ss = StockingSideAt(bindPos.x);
            float u, band, bulgeWidth;
            if (zone == 3)
            {
                u = paint.w - ss.top;
                band = ss.band;
                bulgeWidth = _StockingBulgeWidth;
            }
            else if (zone == 1 && _StockingWaist.x > 0.0)
            {
                u = paint.y - _StockingWaist.x; // tights: the waist band dents the torso the same way
                band = _StockingWaist.y;
                bulgeWidth = _StockingWaist.z;
            }
            else
                return positionOS;
            float disp = 0.0;
            if (band > STOCKING_MIN_WIDTH && u > -band && u < 0.0)
            {
                float s = (u + band) / band;
                float s2 = s * s;
                float om = 1.0 - s;
                disp -= _StockingDent * (STOCKING_BUMP_NORM * s2 * s2 * om * om);
            }
            else if (bulgeWidth > STOCKING_MIN_WIDTH && u > 0.0 && u < bulgeWidth)
            {
                float b = u / bulgeWidth;
                float om = 1.0 - b;
                float om2 = om * om;
                disp += _StockingBulge * (STOCKING_BUMP_NORM * b * b * om2 * om2);
            }
            return positionOS + normalOS * disp;
        }

        float SkinHash3(float3 p)
        {
            p = frac(p * 0.3183099 + 0.1);
            p *= 17.0;
            return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
        }

        // Smooth value noise in the bind pose (stable under animation, no UV seams).
        half SkinNoise(float3 x)
        {
            float3 i = floor(x);
            float3 f = frac(x);
            f = f * f * (3.0 - 2.0 * f);
            return lerp(
                lerp(lerp(SkinHash3(i), SkinHash3(i + float3(1, 0, 0)), f.x),
                     lerp(SkinHash3(i + float3(0, 1, 0)), SkinHash3(i + float3(1, 1, 0)), f.x), f.y),
                lerp(lerp(SkinHash3(i + float3(0, 0, 1)), SkinHash3(i + float3(1, 0, 1)), f.x),
                     lerp(SkinHash3(i + float3(0, 1, 1)), SkinHash3(i + float3(1, 1, 1)), f.x), f.y),
                f.z);
        }

        // Anime face paint, pupil SDF and brow UV warp constants (mesh-space metres, +x right, +y forward, z down).
        #define FACE_FRONT_MIN_Y 0.0
        #define FACE_BLUSH_COLOR half3(0.95, 0.42, 0.48)
        #define FACE_BLUSH_OFFSET_X 0.008
        #define FACE_BLUSH_OFFSET_Z 0.026
        #define FACE_BLUSH_RADIUS_X 0.028
        #define FACE_BLUSH_RADIUS_Z 0.016
        #define FACE_BLUSH_MAX_STRENGTH 0.55h
        #define FACE_MARK_COLOR half3(0.16, 0.10, 0.08)
        #define FACE_MARK_OPACITY 0.85h
        #define FACE_MARK_INNER_RATIO 0.55
        #define FACE_LIP_RADIUS_X 0.011
        #define FACE_LIP_RADIUS_Z 0.0045
        #define FACE_LIP_SOFT_INNER 0.45
        #define FACE_LIP_MUL_SHARE 0.35h
        #define FACE_LIP_MAX_STRENGTH 0.85h
        #define FACE_SHADOW_OFFSET_X 0.001
        #define FACE_SHADOW_OFFSET_Z 0.014
        #define FACE_SHADOW_RADIUS_X 0.015
        #define FACE_SHADOW_RADIUS_Z 0.0055
        #define FACE_SHADOW_SOFT_INNER 0.30
        #define FACE_SHADOW_MUL_SHARE 0.25h
        #define FACE_SHADOW_MAX_STRENGTH 0.65h
        #define FACE_EYELINE_DARK_FLOOR 0.72h
        #define IRIS_RIGHT_UV_X 0.250
        #define IRIS_LEFT_UV_X 0.750
        #define IRIS_UV_Y 0.510
        #define IRIS_UV_ASPECT_X 2.0
        #define IRIS_CLIP_RADIUS 0.19
        #define IRIS_CLIP_SOFT 0.02
        #define PUPIL_EDGE_SOFT 0.08
        #define PUPIL_COLOR half3(0.05, 0.04, 0.07)
        #define MARK_SKIN_HUE_LOW 0.04 // texel red minus blue below this is underwear (no mark), above MARK_SKIN_HUE_HIGH full skin
        #define MARK_SKIN_HUE_HIGH 0.10
        #define PUPIL_FILL_RADIUS 0.11 // the iris texture's own round pupil (aspect-corrected uv), covered before a shape is drawn
        #define PUPIL_FILL_SOFT 0.025
        #define PUPIL_SHAPE_SHADE 0.15h // the shape is the iris colour this dark
        #define PUPIL_FILL_GREY half3(0.11, 0.105, 0.15) // iris colour around the pupil before the eye tint (EyeIris_00 reads 0.20, 0.19, 0.27 in sRGB; this matches it on screen)
        #define PUPIL_OPACITY 0.92h
        #define PUPIL_HEART_SCALE 0.72
        #define PUPIL_HEART_OFFSET_Y 0.56
        #define PUPIL_HEART_LOBE_R 0.35355339
        #define PUPIL_STAR_K1 float2(0.80901699, -0.58778525)
        #define PUPIL_STAR_K2 float2(-0.80901699, -0.58778525)
        #define PUPIL_STAR_INNER 0.45
        #define PUPIL_SLIT_HALF_WIDTH 0.22
        #define PUPIL_SLIT_HALF_HEIGHT 1.25
        #define PUPIL_RUNE_DIAMOND 0.36
        #define PUPIL_RUNE_RING_R 0.92
        #define PUPIL_RUNE_RING_HALF 0.11
        #define PUPIL_RUNE_CROSS_HALF 0.09
        #define PUPIL_RUNE_CROSS_R 0.95
        #define BROW_RIGHT_UV_X 0.241
        #define BROW_LEFT_UV_X 0.759
        #define BROW_UV_Y 0.497
        #define BROW_ARCH_PEAK 0.02
        #define BROW_ARCH_SPAN 0.16
        #define BROW_SHORT_FADE 0.025

        // Male painted beard constants (mesh-space metres, +x right, +y forward, z down; relative to _FaceMouth).
        #define BEARD_HEAD_CENTER_Y -0.010 // head axis y for front-to-ear azimuth angle (m)
        #define BEARD_MAX_THETA 1.50 // max azimuth from midline before ear edge (~86 deg, rad)
        #define BEARD_THETA_FADE 0.14 // soft azimuth fade approaching the ear (rad)
        #define BEARD_EAR_MAX_X 0.076 // lateral cutoff keeping beard off the ears (m)
        #define BEARD_EAR_FADE 0.006 // lateral fade width before the ear (m)
        #define BEARD_NORMAL_MIN_Y -0.25 // back-facing normal fade start (excludes nape/back of head)
        #define BEARD_NORMAL_MAX_Y 0.05 // back-facing normal fade end
        #define BEARD_SIDE_SWEEP_START 0.82 // azimuth where the cheek line starts sweeping up to the sideburn (rad)
        #define BEARD_SIDE_SWEEP_END 1.42 // azimuth where the sideburn reaches full height (rad)
        #define BEARD_SIDEBURN_TOP_Z -0.036 // sideburn top above mouth centre (m; negative z is up)
        #define BEARD_LIP_GAP_X 0.0145 // half-width of bare skin gap around the lips (m)
        #define BEARD_LIP_GAP_Z 0.0068 // half-height of bare skin gap around the lips (m)
        #define BEARD_STUBBLE_LIP_GAP_X 0.0135 // tighter lip cutout half-width for stubble (m)
        #define BEARD_STUBBLE_LIP_GAP_Z 0.0058 // tighter lip cutout half-height for stubble (m)
        #define BEARD_STUBBLE_UPPER_LIP_Z -0.0155 // stubble upper limit above mouth centre, below nose (m)
        #define BEARD_STUBBLE_LIP_W 0.022 // half-width of the raised upper-lip stubble band (m)
        #define BEARD_STUBBLE_CHEEK_Z -0.006 // stubble cheek line below cheekbones (m)
        #define BEARD_STUBBLE_BOTTOM_MARGIN 0.002 // margin above faceZMax for stubble bottom fade (m)
        #define BEARD_STUBBLE_EDGE_SOFT 0.008 // soft outer feather of the stubble region (m)
        #define BEARD_STUBBLE_CELL 0.0020 // 3D follicle dot cell size (m, 2 mm)
        #define BEARD_STUBBLE_DOT_R 0.34 // dot radius in cell units (~0.68 mm; stays inside cell bounds)
        #define BEARD_STUBBLE_DOT_INNER 0.12 // dot core radius in cell units for soft antialiasing
        #define BEARD_STUBBLE_DOT_MIN 0.65 // minimum per-dot intensity multiplier
        #define BEARD_STUBBLE_BASE_SHARE 0.22h // faint underlying shadow share so stubble reads smoothly
        #define BEARD_STUBBLE_FAR_AVG 0.38h // average dot density faded toward at distance to prevent shimmer
        #define BEARD_STUBBLE_OPACITY 0.38h // peak stubble opacity
        #define BEARD_STACHE_SPINE_W 0.0152 // moustache spine half-width (m; + tip radius = 17 mm -> 34 mm wide)
        #define BEARD_STACHE_CENTER_Z -0.0105 // moustache centreline height above mouth centre (m)
        #define BEARD_STACHE_DROOP 0.0055 // downward droop of moustache outer ends (m)
        #define BEARD_STACHE_MID_R 0.0038 // moustache half-thickness at centre (m; leaves skin gap above lip)
        #define BEARD_STACHE_TIP_R 0.0018 // moustache half-thickness at outer ends (m)
        #define BEARD_GOATEE_HALF_W 0.011 // goatee half-width on chin (m; 22 mm wide)
        #define BEARD_GOATEE_CENTER_Z 0.022 // goatee centre below mouth centre (m)
        #define BEARD_GOATEE_HALF_H 0.014 // goatee half-height on chin (m; spans +8..+36 mm below mouth)
        #define BEARD_GOATEE_TOP_TAPER 0.25 // fraction narrower just under the lower lip
        #define BEARD_GOATEE_MIN_Y 0.018 // front-of-chin y floor so goatee stays off the neck underside (m)
        #define BEARD_GOATEE_Y_FADE 0.010 // fade span for goatee y floor (m)
        #define BEARD_CANDADO_TOP_X 0.0148 // mouth-corner connector x where it joins moustache (m)
        #define BEARD_CANDADO_BOT_X 0.0102 // mouth-corner connector x where it joins goatee (m)
        #define BEARD_CANDADO_TOP_Z -0.0055 // mouth-corner connector top z (m)
        #define BEARD_CANDADO_BOT_Z 0.0170 // mouth-corner connector bottom z (m)
        #define BEARD_CANDADO_BOW_X 0.0030 // outward bow around mouth corner (m)
        #define BEARD_CANDADO_LINE_R 0.0022 // mouth-corner connector half-width (m)
        #define BEARD_CORTA_CHEEK_Z 0.005 // short full beard cheek line below mouth and cheeks (m)
        #define BEARD_CORTA_BOTTOM_MARGIN 0.005 // trim margin above chin/neck bottom for Corta (m)
        #define BEARD_LARGA_CHEEK_Z 0.001 // long full beard cheek line, slightly fuller than Corta (m)
        #define BEARD_LARGA_EXPAND 0.0010 // extra fullness on moustache and connectors for Larga (m)
        #define BEARD_EDGE_SOFT 0.0022 // soft edge width on solid beard styles (m)
        #define BEARD_EDGE_NOISE_FREQ 260.0 // medium border breakup noise frequency (1/m)
        #define BEARD_EDGE_NOISE_AMP 0.0022 // medium border breakup amplitude (m)
        #define BEARD_EDGE_FINE_FREQ 720.0 // fine wispy border noise frequency (1/m)
        #define BEARD_EDGE_FINE_AMP 0.0010 // fine wispy border amplitude (m)
        #define BEARD_LIP_NOISE_SHARE 0.45 // reduced border breakup along the lip gap so hair stays off lips
        #define BEARD_STRAND_FREQ_XY 950.0 // fine hair strand frequency across x and y (1/m)
        #define BEARD_STRAND_FREQ_Z 140.0 // hair strand frequency along z, stretched vertically (1/m)
        #define BEARD_STRAND_CONTRAST 0.28h // strand luminance contrast around base shade
        #define BEARD_STRAND_ALPHA_VAR 0.12h // subtle strand opacity variation
        #define BEARD_STRAND_FADE_AA 250.0 // fades high-frequency strand contrast at distance (1/m)
        #define BEARD_BASE_SHADE 0.86h // base luminance factor matching hair texture value
        #define BEARD_SOLID_OPACITY 0.88h // opacity for Perilla, Bigote and Candado
        #define BEARD_CORTA_OPACITY 0.86h // opacity for Corta (short full beard)
        #define BEARD_LARGA_OPACITY 0.95h // denser opacity for Larga (long full beard)

        float BeardStacheSdf(float ax, float mz)
        {
            float t = clamp(ax / BEARD_STACHE_SPINE_W, 0.0, 1.0);
            float zMid = BEARD_STACHE_CENTER_Z + BEARD_STACHE_DROOP * t * t;
            float r = lerp(BEARD_STACHE_MID_R, BEARD_STACHE_TIP_R, t * t);
            return length(float2(ax - t * BEARD_STACHE_SPINE_W, mz - zMid)) - r;
        }

        float BeardGoateeSdf(float ax, float mz)
        {
            float vz = (mz - BEARD_GOATEE_CENTER_Z) / BEARD_GOATEE_HALF_H;
            float localW = BEARD_GOATEE_HALF_W * (1.0 - BEARD_GOATEE_TOP_TAPER * saturate(-vz));
            float2 q = float2(ax / localW, vz);
            return (length(q) - 1.0) * BEARD_GOATEE_HALF_W;
        }

        float BeardCandadoConnSdf(float ax, float mz)
        {
            float s = clamp((mz - BEARD_CANDADO_TOP_Z) / (BEARD_CANDADO_BOT_Z - BEARD_CANDADO_TOP_Z), 0.0, 1.0);
            float cx = lerp(BEARD_CANDADO_TOP_X, BEARD_CANDADO_BOT_X, s) + BEARD_CANDADO_BOW_X * 4.0 * s * (1.0 - s);
            float cz = lerp(BEARD_CANDADO_TOP_Z, BEARD_CANDADO_BOT_Z, s);
            return length(float2(ax - cx, mz - cz)) - BEARD_CANDADO_LINE_R;
        }

        float BeardLipGapSdf(float ax, float mz, float gapX, float gapZ)
        {
            float2 q = float2(ax / gapX, mz / gapZ);
            return (length(q) - 1.0) * min(gapX, gapZ);
        }

        // Single 3D jittered follicle dot layer in cell units; dot stays strictly inside [R, 1 - R] so no cell clips it.
        float BeardStubbleGrid(float3 g)
        {
            float3 cellId = floor(g);
            float3 f = frac(g);
            float3 jitter = float3(
                SkinHash3(cellId),
                SkinHash3(cellId + float3(17.3, 31.7, 53.1)),
                SkinHash3(cellId + float3(71.9, 11.3, 29.7))
            );
            float3 dotCenter = BEARD_STUBBLE_DOT_R + (1.0 - 2.0 * BEARD_STUBBLE_DOT_R) * jitter;
            float dist = length(f - dotCenter);
            float tone = lerp(BEARD_STUBBLE_DOT_MIN, 1.0, SkinHash3(cellId + float3(43.1, 89.7, 13.9)));
            return smoothstep(BEARD_STUBBLE_DOT_R, BEARD_STUBBLE_DOT_INNER, dist) * tone;
        }

        // Painted male beards on Face_00 skin (1 Sombra, 2 Perilla, 3 Bigote, 4 Candado, 5 Corta, 6 Larga).
        void ApplyFaceBeard(inout half3 albedoRgb, float3 bindPos, float3 bindNormal, float posAA, int style, half3 beardColor)
        {
            float ax = abs(bindPos.x - _FaceMouth.x);
            float mz = bindPos.z - _FaceMouth.z;
            float chinSpan = max(_FaceBrow.w - _FaceMouth.z, 0.02);
            float yRel = bindPos.y - BEARD_HEAD_CENTER_Y;
            float theta = (ax + abs(yRel)) > 1e-5 ? atan2(ax, yRel) : 0.0;

            float bnLen = length(bindNormal);
            float3 bn = bnLen > 1e-4 ? bindNormal / bnLen : float3(0.0, 1.0, 0.0);
            half frontMask = (half)(smoothstep(BEARD_MAX_THETA, BEARD_MAX_THETA - BEARD_THETA_FADE, theta)
                * smoothstep(BEARD_EAR_MAX_X, BEARD_EAR_MAX_X - BEARD_EAR_FADE, ax)
                * smoothstep(BEARD_NORMAL_MIN_Y, BEARD_NORMAL_MAX_Y, bn.y));
            if (frontMask <= 0.001h)
                return;

            float sideSweep = smoothstep(BEARD_SIDE_SWEEP_START, BEARD_SIDE_SWEEP_END, theta);

            if (style == 1) // Sombra: five o'clock shadow stubble dots across lower face
            {
                float upperLipBump = smoothstep(BEARD_STUBBLE_LIP_W, BEARD_STUBBLE_LIP_W * 0.5, ax);
                float topZ = lerp(BEARD_STUBBLE_CHEEK_Z, BEARD_SIDEBURN_TOP_Z, sideSweep);
                topZ = lerp(topZ, BEARD_STUBBLE_UPPER_LIP_Z, upperLipBump);
                float bottomSdf = mz - (chinSpan - BEARD_STUBBLE_BOTTOM_MARGIN);
                float regionSdf = max(topZ - mz, bottomSdf);
                float lipSdf = BeardLipGapSdf(ax, mz, BEARD_STUBBLE_LIP_GAP_X, BEARD_STUBBLE_LIP_GAP_Z);
                float sdf = max(regionSdf, -lipSdf);
                float soft = max(BEARD_STUBBLE_EDGE_SOFT, posAA);
                half regionMask = (half)smoothstep(soft, -soft, sdf) * frontMask;
                if (regionMask <= 0.001h)
                    return;

                float3 g = bindPos / BEARD_STUBBLE_CELL;
                float dots = max(BeardStubbleGrid(g), BeardStubbleGrid(g + float3(0.5, 0.5, 0.5)));
                float farBlend = saturate((posAA - BEARD_STUBBLE_CELL * 0.25) / (BEARD_STUBBLE_CELL * 0.75));
                half pattern = lerp((half)dots, BEARD_STUBBLE_FAR_AVG, (half)farBlend);
                half alpha = regionMask * BEARD_STUBBLE_OPACITY * lerp(BEARD_STUBBLE_BASE_SHARE, 1.0h, pattern);
                albedoRgb = lerp(albedoRgb, beardColor * BEARD_BASE_SHADE, alpha);
                return;
            }

            float sdf = 1.0;
            half opacity = BEARD_SOLID_OPACITY;
            half chinFront = 1.0h;

            if (style == 2) // Perilla: chin-only goatee
            {
                sdf = BeardGoateeSdf(ax, mz);
                chinFront = (half)smoothstep(BEARD_GOATEE_MIN_Y, BEARD_GOATEE_MIN_Y + BEARD_GOATEE_Y_FADE, bindPos.y);
            }
            else if (style == 3) // Bigote: moustache with slight droop and upper-lip gap
            {
                sdf = BeardStacheSdf(ax, mz);
            }
            else if (style == 4) // Candado: moustache + goatee + mouth-corner connectors
            {
                sdf = min(min(BeardStacheSdf(ax, mz), BeardGoateeSdf(ax, mz)), BeardCandadoConnSdf(ax, mz));
                chinFront = (half)smoothstep(BEARD_GOATEE_MIN_Y, BEARD_GOATEE_MIN_Y + BEARD_GOATEE_Y_FADE, bindPos.y);
            }
            else // 5 Corta, 6 Larga: full beard from ear to ear + chin + moustache
            {
                bool isLong = style >= 6;
                float cheekZ = lerp(isLong ? BEARD_LARGA_CHEEK_Z : BEARD_CORTA_CHEEK_Z, BEARD_SIDEBURN_TOP_Z, sideSweep);
                float jawSdf = cheekZ - mz;
                if (!isLong)
                    jawSdf = max(jawSdf, mz - (chinSpan - BEARD_CORTA_BOTTOM_MARGIN));
                float mouthFrame = min(BeardStacheSdf(ax, mz), BeardCandadoConnSdf(ax, mz));
                if (isLong)
                    mouthFrame -= BEARD_LARGA_EXPAND;
                sdf = min(jawSdf, mouthFrame);
                opacity = isLong ? BEARD_LARGA_OPACITY : BEARD_CORTA_OPACITY;
            }

            float edgeNoise = (SkinNoise(bindPos * BEARD_EDGE_NOISE_FREQ) - 0.5) * BEARD_EDGE_NOISE_AMP
                            + (SkinNoise(bindPos * BEARD_EDGE_FINE_FREQ + 19.7) - 0.5) * BEARD_EDGE_FINE_AMP;
            float lipSdf = BeardLipGapSdf(ax, mz, BEARD_LIP_GAP_X, BEARD_LIP_GAP_Z);
            float brokenSdf = max(sdf + edgeNoise, -lipSdf + edgeNoise * BEARD_LIP_NOISE_SHARE);
            float edgeSoft = max(BEARD_EDGE_SOFT, posAA);
            half mask = (half)smoothstep(edgeSoft, -edgeSoft, brokenSdf) * frontMask * chinFront;
            if (mask <= 0.001h)
                return;

            float3 strandPos = float3(bindPos.x * BEARD_STRAND_FREQ_XY, bindPos.y * BEARD_STRAND_FREQ_XY, bindPos.z * BEARD_STRAND_FREQ_Z);
            half strand = SkinNoise(strandPos) * 0.65h + SkinNoise(strandPos * 2.1 + float3(13.4, 7.1, 23.9)) * 0.35h;
            half strandDetail = (half)saturate(1.0 - posAA * BEARD_STRAND_FADE_AA);
            half shade = BEARD_BASE_SHADE * (1.0h + (strand - 0.5h) * BEARD_STRAND_CONTRAST * strandDetail);
            half alpha = saturate(mask * (1.0h + (strand - 0.5h) * 2.0h * BEARD_STRAND_ALPHA_VAR * strandDetail)) * opacity;
            albedoRgb = lerp(albedoRgb, beardColor * shade, alpha);
        }

        // Warps FaceBrow UVs around each brow centre: parabolic arch along u, thickness scale along v, outer end clip.
        float2 WarpBrowUV(float2 uv, out half browAlpha)
        {
            browAlpha = 1.0h;
            float centreU = uv.x < 0.5 ? BROW_RIGHT_UV_X : BROW_LEFT_UV_X;
            float outerSign = uv.x < 0.5 ? -1.0 : 1.0;
            float du = (uv.x - centreU) * outerSign;
            float dv = uv.y - BROW_UV_Y;
            float t = clamp((du - BROW_ARCH_PEAK) / BROW_ARCH_SPAN, -1.0, 1.0);
            float lift = _BrowWarp.x * (1.0 - t * t);
            float dvSample = (dv - lift) * _BrowWarp.y;
            if (_BrowWarp.z > 0.001)
                browAlpha = (half)saturate((_BrowWarp.z - du) / BROW_SHORT_FADE);
            return float2(uv.x, clamp(BROW_UV_Y + dvSample, 0.001, 0.999));
        }

        // Pupil SDFs in unit-radius iris coordinates (+y up, centred on the iris).
        float PupilSdfHeart(float2 q)
        {
            float2 h = float2(abs(q.x), q.y) * PUPIL_HEART_SCALE + float2(0.0, PUPIL_HEART_OFFSET_Y);
            if (h.y + h.x > 1.0)
            {
                float2 lobe = h - float2(0.25, 0.75);
                return sqrt(dot(lobe, lobe)) - PUPIL_HEART_LOBE_R;
            }
            float2 d1 = h - float2(0.0, 1.0);
            float2 d2 = h - 0.5 * max(h.x + h.y, 0.0);
            return sqrt(min(dot(d1, d1), dot(d2, d2))) * sign(h.x - h.y);
        }

        float PupilSdfStar(float2 q)
        {
            float2 k1 = PUPIL_STAR_K1;
            float2 k2 = PUPIL_STAR_K2;
            float2 p = float2(abs(q.x), q.y);
            p -= 2.0 * max(dot(k1, p), 0.0) * k1;
            p -= 2.0 * max(dot(k2, p), 0.0) * k2;
            p.x = abs(p.x);
            p.y -= 1.0;
            float2 ba = PUPIL_STAR_INNER * float2(-k1.y, k1.x) - float2(0.0, 1.0);
            float h = clamp(dot(p, ba) / dot(ba, ba), 0.0, 1.0);
            return length(p - ba * h) * sign(p.y * ba.x - p.x * ba.y);
        }

        float PupilSdfSlit(float2 q)
        {
            float2 p = abs(q);
            float w = PUPIL_SLIT_HALF_WIDTH;
            float h = PUPIL_SLIT_HALF_HEIGHT;
            float d = (h * h - w * w) / (2.0 * w);
            float r = d + w;
            return (p.y - h) * d > p.x * h ? length(p - float2(0.0, h)) : length(p + float2(d, 0.0)) - r;
        }

        float PupilSdfRune(float2 q)
        {
            float2 a = abs(q);
            float r = length(q);
            float diamond = (a.x + a.y) * 0.70710678 - PUPIL_RUNE_DIAMOND;
            float ring = abs(r - PUPIL_RUNE_RING_R) - PUPIL_RUNE_RING_HALF;
            float crossBar = max(min(a.x, a.y) - PUPIL_RUNE_CROSS_HALF, r - PUPIL_RUNE_CROSS_R);
            return min(diamond, min(ring, crossBar));
        }

        float PupilSdf(int style, float2 q)
        {
            if (style == 1) return PupilSdfHeart(q);
            if (style == 2) return PupilSdfStar(q);
            if (style == 3) return PupilSdfSlit(q);
            return PupilSdfRune(q);
        }

        // Skin decals (scars and tattoos) projected in bind pose (+x right, +y forward, z down).
        // Axis ids: 0 front (+y), 1 back (-y), 2 right arm/shoulder (-z in T-pose), 3 left arm/shoulder (-z in T-pose).
        #define MARK_NORMAL_MIN 0.12
        #define MARK_NORMAL_MAX 0.42
        #define MARK_DEPTH_MULT 2.5
        #define MARK_DEPTH_MIN 0.09
        #define MARK_DEPTH_SOFT 0.65
        #define MARK_BOUND_SQ 4.84
        #define MARK_AA_MIN 0.015
        #define MARK_SCAR_LEN 0.95
        #define MARK_SCAR_WIDTH 0.055
        #define MARK_SCAR_BEND 0.08
        #define MARK_SCAR_TIP_FLOOR 0.15
        #define MARK_CLAW_SPACING 0.34
        #define MARK_CLAW_SIDE_LEN 0.78
        #define MARK_CLAW_MID_LEN 0.98
        #define MARK_CLAW_SIDE_WIDTH 0.046
        #define MARK_CLAW_MID_WIDTH 0.055
        #define MARK_CLAW_BEND 0.10
        #define MARK_STITCH_LEN 0.95
        #define MARK_STITCH_WIDTH 0.048
        #define MARK_STITCH_BEND 0.05
        #define MARK_STITCH_PITCH 0.30
        #define MARK_STITCH_HALF_W 0.16
        #define MARK_STITCH_THICK 0.030
        #define MARK_STITCH_COUNT_HALF 2.0
        #define MARK_SCAR_RIM_WIDTH 0.06
        #define MARK_SCAR_RIM_LIFT 1.12h
        #define MARK_SCAR_RIM_ADD 0.04h
        #define MARK_SCAR_RIM_STRENGTH 0.45h
        #define MARK_SCAR_CORE_DARKEN 0.76h
        #define MARK_SCAR_OPACITY 0.88h
        #define MARK_HEART_SCALE 1.15
        #define MARK_HEART_OFFSET_Y 0.06
        #define MARK_MOON_OUTER_R 0.85
        #define MARK_MOON_INNER_R 0.74
        #define MARK_MOON_OFFSET float2(0.34, 0.12)
        #define MARK_RUNE_RING_R 0.88
        #define MARK_RUNE_RING_HALF 0.072
        #define MARK_RUNE_DIAMOND_R 0.622
        #define MARK_RUNE_DIAMOND_HALF 0.065
        #define MARK_TRIBAL_HALF_LEN 1.55
        #define MARK_TRIBAL_RAIL_Y 0.30
        #define MARK_TRIBAL_RAIL_HALF 0.045
        #define MARK_TRIBAL_ZIG_PERIOD 0.50
        #define MARK_TRIBAL_ZIG_AMP 0.21
        #define MARK_TRIBAL_ZIG_SLOPE_NORM 1.955
        #define MARK_TRIBAL_ZIG_HALF 0.055
        #define MARK_TATTOO_EDGE_SOFT 0.035
        #define MARK_TATTOO_OPACITY 0.88h
        #define MARK_TATTOO_SKIN_SHARE 0.18h
        #define MARK_BRUISE_ASPECT_X 0.90
        #define MARK_BRUISE_ASPECT_Y 1.18
        #define MARK_BRUISE_RADIUS 0.62
        #define MARK_BRUISE_WOBBLE_1 0.09
        #define MARK_BRUISE_WOBBLE_2 0.07
        #define MARK_BRUISE_WOBBLE_3 0.04
        #define MARK_BRUISE_SOFT 0.38
        #define MARK_BRUISE_CORE 0.22
        #define MARK_BRUISE_DEEP 0.35
        #define MARK_BRUISE_OPACITY 0.62h
        #define MARK_BRUISE_SKIN_SHARE 0.35h
        #define MARK_BRUISE_SKIN_BOOST 1.15h
        #define MARK_BRUISE_CORE_DARKEN 0.68h

        float MarkTaperedSlash(float2 q, float halfLen, float halfWidth, float bend)
        {
            float s = clamp(q.y / halfLen, -1.0, 1.0);
            float curveX = bend * (1.0 - s * s);
            float dist = length(q - float2(curveX, s * halfLen));
            float w = halfWidth * (MARK_SCAR_TIP_FLOOR + (1.0 - MARK_SCAR_TIP_FLOOR) * (1.0 - s * s));
            return dist - w;
        }

        float MarkSdf(int shape, float2 q)
        {
            if (shape == 1) // Cicatriz
                return MarkTaperedSlash(q, MARK_SCAR_LEN, MARK_SCAR_WIDTH, MARK_SCAR_BEND);
            if (shape == 2) // Garra: three parallel scars
            {
                float dL = MarkTaperedSlash(q + float2(MARK_CLAW_SPACING, 0.0), MARK_CLAW_SIDE_LEN, MARK_CLAW_SIDE_WIDTH, MARK_CLAW_BEND);
                float dM = MarkTaperedSlash(q, MARK_CLAW_MID_LEN, MARK_CLAW_MID_WIDTH, MARK_CLAW_BEND);
                float dR = MarkTaperedSlash(q - float2(MARK_CLAW_SPACING, 0.0), MARK_CLAW_SIDE_LEN, MARK_CLAW_SIDE_WIDTH, MARK_CLAW_BEND);
                return min(dM, min(dL, dR));
            }
            if (shape == 3) // Cicatriz cosida: vertical line with cross stitches
            {
                float mainLine = MarkTaperedSlash(q, MARK_STITCH_LEN, MARK_STITCH_WIDTH, MARK_STITCH_BEND);
                float sy = clamp(round(q.y / MARK_STITCH_PITCH), -MARK_STITCH_COUNT_HALF, MARK_STITCH_COUNT_HALF) * MARK_STITCH_PITCH;
                float s = sy / MARK_STITCH_LEN;
                float cx = MARK_STITCH_BEND * (1.0 - s * s);
                float stitch = StockingSegDist(q, float2(cx - MARK_STITCH_HALF_W, sy), float2(cx + MARK_STITCH_HALF_W, sy)) - MARK_STITCH_THICK;
                return min(mainLine, stitch);
            }
            if (shape == 4) // Estrella
                return PupilSdfStar(q);
            if (shape == 5) // Corazón
                return PupilSdfHeart(q * MARK_HEART_SCALE - float2(0.0, MARK_HEART_OFFSET_Y));
            if (shape == 6) // Luna
            {
                float outer = length(q) - MARK_MOON_OUTER_R;
                float inner = length(q - MARK_MOON_OFFSET) - MARK_MOON_INNER_R;
                return max(outer, -inner);
            }
            if (shape == 7) // Runa: circle with an inscribed diamond
            {
                float ring = abs(length(q) - MARK_RUNE_RING_R) - MARK_RUNE_RING_HALF;
                float diamond = abs((abs(q.x) + abs(q.y)) * 0.70710678 - MARK_RUNE_DIAMOND_R) - MARK_RUNE_DIAMOND_HALF;
                return min(ring, diamond);
            }
            if (shape == 8) // Banda tribal (horizontal zigzag band with border rails)
            {
                float rails = abs(abs(q.y) - MARK_TRIBAL_RAIL_Y) - MARK_TRIBAL_RAIL_HALF;
                float zPhase = frac(q.x / MARK_TRIBAL_ZIG_PERIOD + 0.25);
                float tri = (abs(zPhase - 0.5) * 4.0 - 1.0) * MARK_TRIBAL_ZIG_AMP;
                float zig = abs(q.y - tri) / MARK_TRIBAL_ZIG_SLOPE_NORM - MARK_TRIBAL_ZIG_HALF;
                return max(min(rails, zig), abs(q.x) - MARK_TRIBAL_HALF_LEN);
            }
            // shape == 9: Moretón (soft uneven bruise blotch)
            float2 bq = float2(q.x * MARK_BRUISE_ASPECT_X, q.y * MARK_BRUISE_ASPECT_Y);
            float bAngle = (abs(bq.x) + abs(bq.y)) > 1e-5 ? atan2(bq.y, bq.x) : 0.0;
            float bWobble = MARK_BRUISE_WOBBLE_1 * sin(2.0 * bAngle + 0.7)
                          + MARK_BRUISE_WOBBLE_2 * cos(3.0 * bAngle - 1.1)
                          + MARK_BRUISE_WOBBLE_3 * sin(5.0 * bAngle + 2.3);
            return length(bq) - (MARK_BRUISE_RADIUS + bWobble);
        }

        // Evaluates one projection of a mark slot; returns half3(coreMask, scarRimMask, scarCoreDeep).
        half3 EvalMarkProjection(float3 p, float3 n, float markPosAA, float4 posAxis, float4 params, int shape, bool isScar)
        {
            float3 d = p - posAxis.xyz;
            int axisId = (int)round(posAxis.w);
            float u, v, depth, facing;
            if (axisId == 1) // Back (-y)
            {
                u = -d.x; v = -d.z; depth = -d.y; facing = -n.y;
            }
            else if (axisId == 2) // Right arm / shoulder (outer face is -z in T-pose, +x when arm drops)
            {
                u = d.y; v = -d.x; depth = -d.z; facing = -n.z;
            }
            else if (axisId == 3) // Left arm / shoulder (outer face is -z in T-pose, -x when arm drops)
            {
                u = -d.y; v = d.x; depth = -d.z; facing = -n.z;
            }
            else // Front (+y)
            {
                u = d.x; v = -d.z; depth = d.y; facing = n.y;
            }

            half faceMask = (half)smoothstep(MARK_NORMAL_MIN, MARK_NORMAL_MAX, facing);
            float size = max(params.x, 1e-4);
            float maxDepth = max(size * MARK_DEPTH_MULT, MARK_DEPTH_MIN);
            half depthMask = (half)smoothstep(maxDepth, maxDepth * MARK_DEPTH_SOFT, abs(depth));
            half surfaceMask = faceMask * depthMask;
            if (surfaceMask <= 0.001h)
                return half3(0.0h, 0.0h, 0.0h);

            float sRot, cRot;
            sincos(params.y, sRot, cRot);
            float2 q = float2(u * cRot + v * sRot, -u * sRot + v * cRot) / size;
            if (dot(q, q) > MARK_BOUND_SQ)
                return half3(0.0h, 0.0h, 0.0h);

            float sdf = MarkSdf(shape, q);
            float aa = max(markPosAA / size, MARK_AA_MIN);
            if (isScar)
            {
                half core = (half)smoothstep(aa, -aa, sdf) * surfaceMask;
                half rim = (half)(smoothstep(-aa, aa, sdf) * smoothstep(MARK_SCAR_RIM_WIDTH + aa, MARK_SCAR_RIM_WIDTH * 0.3, sdf)) * surfaceMask;
                half deep = (half)smoothstep(0.0, -0.04, sdf);
                return half3(core, rim, deep);
            }
            if (shape == 9)
            {
                float bruiseSoft = max(aa, MARK_BRUISE_SOFT);
                half blotch = (half)smoothstep(bruiseSoft, -MARK_BRUISE_CORE, sdf) * surfaceMask;
                half deep = (half)smoothstep(0.0, -MARK_BRUISE_DEEP, sdf);
                return half3(blotch, 0.0h, deep);
            }
            float soft = max(aa * 1.5, MARK_TATTOO_EDGE_SOFT);
            half ink = (half)smoothstep(soft, -soft, sdf) * surfaceMask;
            return half3(ink, 0.0h, 0.0h);
        }

        void ApplySkinMark(inout half3 albedoRgb, float3 bindPos, float3 bindNormal, float markPosAA, half skinExpose, float4 posAxis, float4 params, half4 color)
        {
            int shape = (int)round(params.z);
            if (shape <= 0 || color.a < 0.001h)
                return;
            bool isScar = shape <= 3;
            bool isBruise = shape == 9;
            half3 m = EvalMarkProjection(bindPos, bindNormal, markPosAA, posAxis, params, shape, isScar);
            if (params.w > 0.5)
            {
                half3 m2 = EvalMarkProjection(float3(-bindPos.x, bindPos.y, bindPos.z), float3(-bindNormal.x, bindNormal.y, bindNormal.z), markPosAA, posAxis, params, shape, isScar);
                m.x = max(m.x, m2.x);
                m.y = max(m.y, m2.y) * (1.0h - m.x);
                m.z = max(m.z, m2.z);
            }
            if (m.x <= 0.001h && m.y <= 0.001h)
                return;
            if (isScar)
            {
                half3 raised = min(albedoRgb * MARK_SCAR_RIM_LIFT + half3(MARK_SCAR_RIM_ADD, MARK_SCAR_RIM_ADD * 0.75h, MARK_SCAR_RIM_ADD * 0.75h), half3(1.0h, 1.0h, 1.0h));
                albedoRgb = lerp(albedoRgb, raised, m.y * MARK_SCAR_RIM_STRENGTH * skinExpose);
                half3 scarTone = lerp(color.rgb, color.rgb * MARK_SCAR_CORE_DARKEN, m.z);
                albedoRgb = lerp(albedoRgb, scarTone, m.x * MARK_SCAR_OPACITY * skinExpose);
            }
            else if (isBruise)
            {
                half3 bruiseBase = lerp(color.rgb, color.rgb * albedoRgb * MARK_BRUISE_SKIN_BOOST, MARK_BRUISE_SKIN_SHARE);
                half3 bruiseTone = lerp(bruiseBase, bruiseBase * MARK_BRUISE_CORE_DARKEN, m.z);
                albedoRgb = lerp(albedoRgb, bruiseTone, m.x * MARK_BRUISE_OPACITY * skinExpose);
            }
            else
            {
                half3 inkColor = lerp(color.rgb, color.rgb * albedoRgb, MARK_TATTOO_SKIN_SHARE);
                albedoRgb = lerp(albedoRgb, inkColor, m.x * MARK_TATTOO_OPACITY * skinExpose);
            }
        }
        // Painted underwear constants (bind-pose metres, frame from _StockingUp / _StockingForward).
        #define UNDER_FABRIC_KNIT 0
        #define UNDER_FABRIC_SATIN 1
        #define UNDER_FABRIC_LACE 2
        #define UNDER_FABRIC_NYLON 3
        #define UNDER_FABRIC_TULLE 4
        #define UNDER_FABRIC_LINEN 5
        #define UNDER_PATTERN_STRIPES 1
        #define UNDER_PATTERN_DOTS 2
        #define UNDER_TRIM_NONE 0
        #define UNDER_TRIM_ELASTIC 1
        #define UNDER_TRIM_LACE 2
        #define UNDER_TRIM_PICOT 3
        #define UNDER_TRIM_CORD 4
        #define UNDER_TOP_NONE 0
        #define UNDER_TOP_CUPS 1
        #define UNDER_TOP_TRIANGLE 2
        #define UNDER_TOP_BANDEAU 3
        #define UNDER_TOP_SARASHI 4
        #define UNDER_TOP_CORSET 5
        #define UNDER_TOP_SUIT 6
        #define UNDER_BACK_SPAN 0.03 // front-to-back transition half-span in f (m)
        #define UNDER_SLOPE_EPS 0.001 // 1 mm finite-difference step for leg opening slope (m)
        #define UNDER_HALTER_NECK_S 0.03 // halter strap lateral position at neck height (m)
        #define UNDER_HALTER_NAPE_DROP 0.025 // halter nape tie drop below neck height (m)
        #define UNDER_RACER_BACK_S 0.025 // racerback strap lateral position on the back (m)
        #define UNDER_ARMHOLE_DROP 0.02 // suit armhole lower edge below nipple height (m)
        #define UNDER_SLINGSHOT_ARMHOLE_MAX 0.20 // ArmholeU below this tapers straps into the slingshot V
        #define UNDER_SUIT_SCOOP_LIFT 0.03 // gentle U-scoop rise from centre neckline to straps (m)
        #define UNDER_CORSET_DIP 0.016 // sweetheart centre dip on the front corset band (m)
        #define UNDER_CORSET_DIP_WIDTH 0.04 // sweetheart dip lateral Gaussian width (m)
        #define UNDER_CORSET_BONE_PITCH 0.045 // corset vertical boning seam spacing (m)
        #define UNDER_CORSET_BONE_HALF 0.0012 // corset boning seam half-width (m)
        #define UNDER_CORSET_BONE_DARK 0.24h // corset boning seam darkening share
        #define UNDER_CORSET_LACE_HALF 0.018 // corset back lacing slit half-width (m)
        #define UNDER_CORSET_LACE_PITCH 0.022 // corset back criss-cross lacing pitch (m)
        #define UNDER_CORSET_CORD_HALF 0.0014 // corset back lacing cord half-width (m)
        #define UNDER_CORSET_HEM_HALF 0.0020 // corset back slit hem half-width (m)
        #define UNDER_CORSET_HEM_DARK 0.30h // corset back slit hem darkening share
        #define UNDER_SARASHI_WRAP_PITCH 0.035 // sarashi diagonal wrap strip pitch (m)
        #define UNDER_SARASHI_ANGLE 0.28 // sarashi wrap tilt angle (rad, ~16 deg)
        #define UNDER_SARASHI_LINE 0.0012 // sarashi overlap seam line width (m)
        #define UNDER_SARASHI_SHADE 0.80h // sarashi strip shadow where it tucks under the next wrap
        #define UNDER_SARASHI_LIP 1.04h // sarashi wrap lip catch light
        #define UNDER_SARASHI_LINE_DARK 0.28h // sarashi overlap line darkening
        #define UNDER_NAMETAG_W 0.10 // school swimsuit chest name patch width (m)
        #define UNDER_NAMETAG_H 0.055 // school swimsuit chest name patch height (m)
        #define UNDER_NAMETAG_Y_OFFSET 0.038 // name patch centre height above nipple line (m)
        #define UNDER_NAMETAG_BORDER 0.002 // name patch stitched border width (m)
        #define UNDER_NAMETAG_COLOR half3(0.95h, 0.95h, 0.93h) // white name patch cloth
        #define UNDER_NAMETAG_BORDER_DARK 0.22h // subtle border darkening so white-on-white reads
        #define UNDER_FLAP_SEAM_HALF 0.0012 // old school swimsuit flap seam half-width (m)
        #define UNDER_FLAP_SHADOW_H 0.008 // flap drop shadow height below the seam (m)
        #define UNDER_FLAP_SHADOW_DARK 0.26h // flap shadow darkening share
        #define UNDER_STRIPE_PITCH 0.008 // shimapan horizontal stripe period (m, 8 mm)
        #define UNDER_DOT_PITCH 0.012 // polka dot grid pitch (m, 12 mm)
        #define UNDER_DOT_RADIUS 0.22 // polka dot radius in cell units
        #define UNDER_LACE_REPEAT 0.10 // floral lace tile size (m)
        #define UNDER_LACE_CUTOFF 0.30h // floral lace thread threshold (0.5 and 0.42 left too little thread: black lace read brown)
        #define UNDER_LACE_TRIM_REPEAT 0.05 // floral lace tile on lace trims (m)
        #define UNDER_LACE_TEX_SIZE 1024.0 // encaje_floral texels per tile
        #define UNDER_LACE_FAR_GAIN 2.0h // far lace coverage per unit of the mipped mask
        #define UNDER_LACE_GROUND_TINT 0.55h // lace tulle ground tint toward Color (0.25 and 0.40 read brown on black lace)
        #define UNDER_LACE_NET_ADD 0.20h // extra tint on hex net lines inside lace ground
        #define UNDER_LACE_GROUND_BLOCK 0.45h // skin blocking of tulle ground between lace threads
        #define UNDER_TULLE_DARK 0.20h // skin darkening under tulle / lace ground
        #define UNDER_TULLE_OPACITY 0.45h // base tulle sheer opacity
        #define UNDER_TULLE_NET_ADD 0.25h // extra opacity on tulle hex net lines
        #define UNDER_TULLE_FRESNEL 0.30h // extra tulle opacity at grazing angles
        #define UNDER_HEX_CELL 0.0012 // 1.2 mm hexagonal tulle net cell size (m)
        #define UNDER_HEX_THREAD_RATIO 0.09 // hex net half-thread width in cell units
        #define UNDER_HEX_FADE_FROM 0.20 // hex cells per pixel where net starts fading to average
        #define UNDER_HEX_FADE_SPAN 0.30 // span over which hex net fades to its far average
        #define UNDER_HEX_FAR_AVG 0.33h // far-distance average coverage of the hex net
        #define UNDER_SCALLOP_PITCH 0.018 // scalloped edge lobe period (m, 18 mm)
        #define UNDER_SCALLOP_DEPTH 0.005 // scalloped edge lobe depth (m, 5 mm)
        #define UNDER_EYELASH_LEN 0.002 // eyelash fringe length beyond scallop lobe (m, 2 mm)
        #define UNDER_EYELASH_PITCH 0.0018 // eyelash thread pitch along scalloped edge (m)
        #define UNDER_EYELASH_OPACITY 0.72h // eyelash fringe peak opacity
        #define UNDER_ELASTIC_RIB_PITCH 0.003 // elastic band rib spacing along edge (m)
        #define UNDER_ELASTIC_RIB_DEPTH 0.18h // elastic band rib valley darkening
        #define UNDER_STITCH_GAP 0.0025 // twin-needle stitch spacing (m)
        #define UNDER_STITCH_PITCH 0.004 // twin-needle dash period along edge (m)
        #define UNDER_STITCH_HALF 0.0005 // twin-needle stitch half-width (m)
        #define UNDER_STITCH_DARK 0.22h // twin-needle stitch contrast
        #define UNDER_PICOT_PITCH 0.006 // picot loop spacing outside edge (m)
        #define UNDER_PICOT_RADIUS 0.0022 // picot dot radius outside edge (m)
        #define UNDER_CORD_LIGHT 0.22h // rolled cord highlight along band middle
        #define UNDER_CORD_EDGE_DARK 0.20h // rolled cord edge shading
        #define UNDER_CREASE_DARK 0.28h // skin darkening at elastic edge crease
        #define UNDER_TOP_CREASE_SHARE 0.2h // share of the crease at top-part edges (cups, straps)
        #define UNDER_FABRIC_SHADE_COLOR half3(0.70h, 0.70h, 0.78h) // toon shade under fabric (the skin one is pink)
        #define UNDER_CREASE_WIDTH 0.0015 // elastic crease Gaussian width (m, 1.5 mm)
        #define UNDER_SWELL_LIGHT 0.06h // skin swell highlight outside elastic edge
        #define UNDER_SWELL_OFFSET 0.004 // swell highlight centre outside edge (m, 4 mm)
        #define UNDER_SWELL_WIDTH 0.004 // swell highlight Gaussian width (m, 4 mm)
        #define UNDER_TRIPLANAR_SHARPNESS 4.0 // power on the bind-normal weights of the three relief charts
        #define UNDER_KNIT_REPEAT 14.0 // knit weave tiles per metre (45 left the threads under a pixel: flat plasticine)
        #define UNDER_KNIT_NORMAL_STRENGTH 0.85h // knit normal relief on High
        #define UNDER_SATIN_REPEAT 10.0 // satin weave tiles per metre
        #define UNDER_SATIN_NORMAL_STRENGTH 0.60h // satin weave normal relief on High
        #define UNDER_LINEN_REPEAT 8.0 // linen weave tiles per metre
        #define UNDER_LINEN_NORMAL_STRENGTH 0.90h // linen normal relief on High
        #define UNDER_NYLON_REPEAT 18.0 // nylon fine knit tiles per metre
        #define UNDER_MACRO_REPEAT 0.27 // second, wider sample of the weave (share of its repeat): mottling seen from afar
        #define UNDER_MACRO_SHARE 0.6h // strength of the wide sample against the fine one
        #define UNDER_KNIT_WEAVE 0.55h // weave light and shade on the fabric colour, per fabric
        #define UNDER_SATIN_WEAVE 0.55h
        #define UNDER_LACE_WEAVE 0.25h
        #define UNDER_NYLON_WEAVE 0.55h
        #define UNDER_LINEN_WEAVE 0.60h
        #define UNDER_WEAVE_LIFT 0.10h // added light share of the weave: a multiplied weave vanishes on black cloth
        #define UNDER_ROUGH_SPEC 1.4h // how far the roughness map swings the highlight
        #define UNDER_NYLON_NORMAL_STRENGTH 0.55h // subtle micro-relief on nylon
        #define UNDER_LACE_NORMAL_STRENGTH 0.35h // thread micro-relief on floral lace
        #define UNDER_ELASTIC_NORMAL_STRENGTH 0.60h // ribbed elastic normal relief on High
        #define UNDER_KNIT_SPEC_POWER 26.0h // knit soft specular exponent
        #define UNDER_KNIT_SPEC_STRENGTH 0.08h // knit soft specular strength
        #define UNDER_KNIT_SHEEN 0.07h // knit grazing sheen strength
        #define UNDER_SATIN_ANISO_POWER 8.0h // satin anisotropic weave sheen exponent
        #define UNDER_SATIN_ANISO_STRENGTH 0.28h // satin broad weave sheen strength
        #define UNDER_SATIN_SPEC_POWER 40.0h // satin tight specular exponent (60 gave hard plastic spots)
        #define UNDER_SATIN_SPEC_STRENGTH 0.18h // satin tight specular strength (0.45 read as plastic)
        #define UNDER_NYLON_SPEC_POWER 70.0h // nylon strong tight specular exponent
        #define UNDER_NYLON_SPEC_STRENGTH 0.40h // nylon strong tight specular strength
        #define UNDER_NYLON_WIDE_POWER 12.0h // nylon wide soft specular exponent
        #define UNDER_NYLON_WIDE_STRENGTH 0.22h // nylon wide soft specular strength
        #define UNDER_NYLON_RIM 0.24h // nylon grazing rim strength
        #define UNDER_TULLE_SHEEN 0.10h // sheer tulle soft grazing sheen

        // 1.2 mm hexagonal mesh net (1 on thread, 0 in hole), fading to its average with pixel footprint uvAA.
        half UnderHexNet(float2 uv, float2 uvAA)
        {
            float2 r = float2(1.0, 1.7320508);
            float2 h = r * 0.5;
            float2 p = uv / UNDER_HEX_CELL;
            float2 ga = (p - r * floor(p / r)) - h;
            float2 p2 = p - h;
            float2 gb = (p2 - r * floor(p2 / r)) - h;
            float2 gv = dot(ga, ga) < dot(gb, gb) ? ga : gb;
            float2 av = abs(gv);
            float hexD = max(av.x, dot(av, float2(0.5, 0.8660254)));
            float distToLine = 0.5 - hexD;
            float px = max(uvAA.x, uvAA.y) / UNDER_HEX_CELL;
            half lineMask = (half)(1.0 - saturate((distToLine - UNDER_HEX_THREAD_RATIO) / max(px, 1e-4) + 0.5));
            half fade = (half)saturate((px - UNDER_HEX_FADE_FROM) / UNDER_HEX_FADE_SPAN);
            return lerp(lineMask, UNDER_HEX_FAR_AVG, fade);
        }

        float UnderLegEdge(float u, float gusset, float sideH, float curve, float legDrop)
        {
            float t = saturate((u - gusset) / max(1.0 - gusset, 1e-4));
            float p = t > 1e-6 ? pow(t, max(curve, 0.05)) : 0.0;
            return sideH * p - legDrop;
        }

        float UnderBottomLegSdf(float as, float h, float backT, float hipHalfW)
        {
            float sideH = _UnderBottom0.z;
            float legDrop = _UnderBottom0.w;
            float gusset = clamp(lerp(_UnderBottom1.x, _UnderBottom1.y, backT)
                + max(h, 0.0) * lerp(_UnderBottom1.z, _UnderBottom1.w, backT), 0.01, 0.95);
            float curve = max(lerp(_UnderBottom2.x, _UnderBottom2.y, backT), 0.05);
            float u0 = as / hipHalfW;
            float u1 = (as + UNDER_SLOPE_EPS) / hipHalfW;
            float e0 = UnderLegEdge(u0, gusset, sideH, curve, legDrop);
            float e1 = UnderLegEdge(u1, gusset, sideH, curve, legDrop);
            float slope = (e1 - e0) / UNDER_SLOPE_EPS;
            float dLeg = (h - e0) / sqrt(1.0 + slope * slope);
            if (u0 <= gusset && sideH > 1e-4 && h > -legDrop)
            {
                float ht = saturate((h + legDrop) / sideH);
                float uAtH = gusset + (1.0 - gusset) * (ht > 1e-6 ? pow(ht, 1.0 / curve) : 0.0);
                float dx = (uAtH - u0) * hipHalfW;
                dLeg = min(h + legDrop, dx);
            }
            return dLeg;
        }

        float UnderCupSdf(float as, float h, float f)
        {
            float nipS = _UnderMetrics1.x;
            float nipH = _UnderMetrics1.y;
            float nipF = _UnderMetrics1.z;
            float rx = max(_UnderTop0.y, 1e-4);
            float dh = h - nipH;
            float ry = max(rx * (dh >= 0.0 ? _UnderTop0.w : _UnderTop0.z), 1e-4);
            float ds = as - nipS;
            float2 q = float2(ds / rx, dh / ry);
            float ell = length(q);
            float gLen = length(float2(ds / (rx * rx), dh / (ry * ry)));
            float dCup = ell > 0.05 ? (1.0 - ell) / max(gLen, 1e-4) : min(rx, ry);
            float dDepth = f - (nipF - _UnderTop1.x);
            return min(dCup, dDepth);
        }

        float UnderStrapSdf(float as, float h, float f, float backT, float frontAttachH, float backAttachH, bool isSuit)
        {
            float strapW = _UnderTop1.z;
            if (strapW <= 1e-4)
                return -10.0;
            float neckH = _UnderMetrics0.w;
            float nipS = _UnderMetrics1.x;
            float nipH = _UnderMetrics1.y;
            float baseS = nipS + _UnderTop1.w;
            bool halter = _UnderTop2.x > 0.5;
            float strapS = baseS;
            float cosSlope = 1.0;

            if (isSuit && _UnderTop2.w < UNDER_SLINGSHOT_ARMHOLE_MAX)
            {
                float hipHalfW = max(_UnderMetrics0.z, 1e-4);
                float crotchS = lerp(_UnderBottom1.x, _UnderBottom1.y, backT) * hipHalfW * 0.5;
                float tV = saturate(h / max(nipH, 0.1));
                strapS = lerp(crotchS, baseS, tV);
                float dx = baseS - crotchS;
                float dy = max(nipH, 0.1);
                cosSlope = h < nipH ? dy / sqrt(dx * dx + dy * dy) : 1.0;
            }
            else if (isSuit && halter)
            {
                float tBack = saturate((neckH - h) / max(neckH - backAttachH, 0.05));
                float backS = lerp(baseS, UNDER_RACER_BACK_S, tBack);
                strapS = lerp(baseS, backS, backT);
                float dx = (UNDER_RACER_BACK_S - baseS) * backT;
                float dy = max(neckH - backAttachH, 0.05);
                cosSlope = dy / sqrt(dx * dx + dy * dy);
            }
            else if (halter)
            {
                float tHalt = saturate((h - frontAttachH) / max(neckH - frontAttachH, 0.05));
                strapS = lerp(baseS, UNDER_HALTER_NECK_S, tHalt);
                float dx = UNDER_HALTER_NECK_S - baseS;
                float dy = max(neckH - frontAttachH, 0.05);
                cosSlope = dy / sqrt(dx * dx + dy * dy);
                float minH = lerp(frontAttachH, neckH - UNDER_HALTER_NAPE_DROP, backT);
                float dLine = min((0.5 * strapW - abs(as - strapS)) * cosSlope, h - minH);
                float dNape = min(0.5 * strapW - abs(h - (neckH - UNDER_HALTER_NAPE_DROP)),
                    (UNDER_HALTER_NECK_S + 0.5 * strapW) - as);
                dNape = min(dNape, -f);
                return max(dLine, dNape);
            }

            float minH = lerp(frontAttachH, backAttachH, backT);
            return min((0.5 * strapW - abs(as - strapS)) * cosSlope, h - minH);
        }

        // Signed distances in metres (d > 0 inside): returns (combined base d, overlay d) plus bottom and top parts.
        float2 UnderShapeSdf(float as, float h, float f, float backT, out float dBottomOut, out float dTopOut)
        {
            float hipHalfW = max(_UnderMetrics0.z, 1e-4);
            float u = as / hipHalfW;
            float nipS = _UnderMetrics1.x;
            float nipH = _UnderMetrics1.y;
            float nipF = _UnderMetrics1.z;
            int topStyle = (int)round(_UnderTop0.x);

            float dLeg = UnderBottomLegSdf(as, h, backT, hipHalfW);
            float dWaist = lerp(_UnderBottom0.x, _UnderBottom0.y, backT) - h;
            bool hasBottom = _UnderBottom2.z > 0.5;
            dBottomOut = hasBottom ? (topStyle == UNDER_TOP_SUIT ? dLeg : min(dLeg, dWaist)) : -10.0;
            dTopOut = -10.0;

            if (topStyle == UNDER_TOP_CUPS)
            {
                float dCup = UnderCupSdf(as, h, f);
                float hBand = nipH - _UnderTop0.y * _UnderTop0.z;
                float dBand = _UnderTop1.y > 1e-4 ? (0.5 * _UnderTop1.y - abs(h - (hBand + 0.5 * _UnderTop1.y))) : -10.0;
                float frontAttach = nipH + _UnderTop0.y * _UnderTop0.w * 0.45;
                float dStrap = UnderStrapSdf(as, h, f, backT, frontAttach, hBand, false);
                dTopOut = max(max(dCup, dBand), dStrap);
            }
            else if (topStyle == UNDER_TOP_TRIANGLE)
            {
                float rx = max(_UnderTop0.y, 1e-4);
                float hBot = rx * _UnderTop0.z;
                float hTop = rx * _UnderTop0.w;
                float2 triP = float2(abs(as - nipS), h - nipH);
                float2 triN = normalize(float2(-(hTop + hBot), -rx));
                float dTri = min(triP.y + hBot, dot(triP - float2(0.0, hTop), triN));
                dTri = min(dTri, f - (nipF - _UnderTop1.x));
                float hBand = nipH - hBot;
                float dBand = _UnderTop1.y > 1e-4 ? (0.5 * _UnderTop1.y - abs(h - (hBand + 0.5 * _UnderTop1.y))) : -10.0;
                float frontAttach = nipH + hTop - 0.006;
                float dStrap = UnderStrapSdf(as, h, f, backT, frontAttach, hBand, false);
                dTopOut = max(max(dTri, dBand), dStrap);
            }
            else if (topStyle == UNDER_TOP_BANDEAU || topStyle == UNDER_TOP_SARASHI)
            {
                float lo = nipH - _UnderTop0.y * _UnderTop0.z;
                float hi = nipH + _UnderTop0.y * _UnderTop0.w;
                float mid = 0.5 * (lo + hi);
                float halfH = 0.5 * (hi - lo);
                dTopOut = halfH - abs(h - mid);
                if (_UnderTop1.z > 1e-4)
                    dTopOut = max(dTopOut, UnderStrapSdf(as, h, f, backT, hi - 0.008, lo, false));
            }
            else if (topStyle == UNDER_TOP_CORSET)
            {
                float dCup = UnderCupSdf(as, h, f);
                float dipArg = as / UNDER_CORSET_DIP_WIDTH;
                float dip = (1.0 - backT) * UNDER_CORSET_DIP * exp(-dipArg * dipArg);
                float hTopLine = nipH + _UnderTop0.y * _UnderTop0.w * 0.15 - dip;
                float dBand = min(h - _UnderTop3.w, hTopLine - h);
                float frontAttach = nipH + _UnderTop0.y * _UnderTop0.w * 0.45;
                float dStrap = UnderStrapSdf(as, h, f, backT, frontAttach, hTopLine - 0.02, false);
                dTopOut = max(max(dBand, dCup), dStrap);
            }
            else if (topStyle == UNDER_TOP_SUIT)
            {
                float strapS = nipS + _UnderTop1.w;
                float scoopT = saturate(as / max(strapS, 0.05));
                bool isSlingshot = _UnderTop2.w < UNDER_SLINGSHOT_ARMHOLE_MAX;
                float scoop = isSlingshot ? 0.0 : UNDER_SUIT_SCOOP_LIFT * scoopT * scoopT;
                float neckLine = nipH + lerp(_UnderTop2.y, _UnderTop2.z, backT) + scoop;
                float dNeck = neckLine - h;
                float armCutH = nipH - UNDER_ARMHOLE_DROP;
                float armSide = _UnderTop2.w * hipHalfW;
                if (!isSlingshot)
                {
                    // the armhole curves in to the strap's outer edge: a straight side left a pointed corner beside the strap
                    float strapIn = _UnderTop2.x > 0.5 ? lerp(strapS, UNDER_RACER_BACK_S, backT) : strapS;
                    float armT = saturate((h - armCutH) / max(nipH + lerp(_UnderTop2.y, _UnderTop2.z, backT) + UNDER_SUIT_SCOOP_LIFT - armCutH, 0.03));
                    armSide = lerp(armSide, min(armSide, strapIn + 0.5 * _UnderTop1.z), sqrt(armT * (2.0 - armT)));
                }
                float dArmhole = max(armSide - as, armCutH - h);
                float dSuitBody = min(dLeg, min(dNeck, dArmhole));
                float frontAttach = isSlingshot ? 0.08 : min(nipH + _UnderTop2.y, nipH - 0.01);
                float backAttach = isSlingshot ? 0.08 : min(nipH + _UnderTop2.z, nipH - 0.01);
                float dStrap = UnderStrapSdf(as, h, f, backT, frontAttach, backAttach, true);
                dBottomOut = dSuitBody;
                dTopOut = max(dSuitBody, dStrap);
            }

            float dOver = -10.0;
            if (_UnderOverlayColor.a > 0.01h)
            {
                float bandH = nipH - _UnderTop0.y * _UnderTop0.z;
                float hemH = _UnderOverlay.y;
                float dOverH = min(bandH - h, h - hemH);
                float splitT = saturate((bandH - h) / max(bandH - hemH, 0.05));
                float splitU = _UnderOverlay.z * splitT;
                float dSplit = (u - splitU) * hipHalfW;
                dOver = min(dOverH, lerp(dSplit, 1.0, backT));
            }

            return float2(max(dBottomOut, dTopOut), dOver);
        }

        // Covered skin, alpha cutout, hidden stocking rings and lace holes: shared by the shadow, depth and normals passes.
        void ClipCutouts(float2 uv0, float3 bindPos, float2 legRing)
        {
            clip(CoveredSkin(bindPos) ? -1.0 : 1.0);
            if (_Cutoff > 0.001h)
            {
                half browAlpha = 1.0h;
                float2 uv = _BrowWarp.w > 0.5 ? WarpBrowUV(uv0, browAlpha) : uv0;
                half alpha = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).a * browAlpha * _Tint.a;
                clip(alpha - _Cutoff);
            }
            if (legRing.y > 0.5 && legRing.y < STOCKING_PART_PLATE - 0.5 && !StockingRingOn(bindPos.x))
                clip(-1.0);
            if (StockingSideAt(bindPos.x).color.a > 0.5h && legRing.y > 0.5 && legRing.y < 1.5 && StockingIsLace((int)round(StockingSideAt(bindPos.x).bandStyle)))
            {
                float2 legUV = StockingLegUV(bindPos, legRing.x);
                half laceMask = StockingLaceMask(legUV, (int)round(StockingSideAt(bindPos.x).bandStyle));
                clip(laceMask - STOCKING_LACE_CUTOFF);
            }
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex ForwardVert
            #pragma fragment ForwardFrag

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_instancing
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                float4 paint : TEXCOORD3; // zone (0 none, 1 torso, 2 arm, 3 leg), then the torso, arm and leg positions
                float3 bindPos : TEXCOORD4; // bind-pose position (HumanBody), anchors the skin noise and decals
                float4 stretch : TEXCOORD5; // stocking stretch mask (HumanBody): x knee, y hip, z ankle, w ring flag (1 ring, 0 skin)
                float3 bindNormal : TEXCOORD6; // bind-pose normal (HumanBody), keeps skin marks on the facing side
                half4 color : COLOR; // hair: red 0 where the angel ring is off (braids), read only with _ShineMask
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float3 paintT : TEXCOORD3;
                nointerpolation float paintZone : TEXCOORD4; // flat: interpolated, torso to leg passed through the arm zone
                float3 bindPos : TEXCOORD5;
                half4 shineBindN : TEXCOORD6; // x shineMask (hair), yzw bind-pose normal (skin marks); packed to stay in SM 2.0
                float4 stretch : TEXCOORD7;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            float StrandHash(float i) { return frac(sin(i * 12.9898) * 43758.5453); }

            // Smooth value noise across the strands (VRoid hair UVs run each strand along V).
            half StrandNoise(float u)
            {
                float x = u * _StrandCount;
                float i = floor(x);
                return lerp(StrandHash(i), StrandHash(i + 1.0), smoothstep(0.0, 1.0, x - i));
            }

            Varyings ForwardVert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                float3 posOS = ApplyStockingDisplace(input.positionOS.xyz, input.normalOS, input.paint, input.bindPos);
                VertexPositionInputs posInputs = GetVertexPositionInputs(posOS);
                output.positionCS = posInputs.positionCS;
                output.positionWS = posInputs.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.paintT = input.paint.yzw;
                output.paintZone = input.paint.x;
                output.shineBindN = half4(_ShineMask > 0.5h ? input.color.r : 1.0h, (half3)input.bindNormal);
                output.bindPos = input.bindPos;
                output.stretch = float4(input.stretch.xyz, _SkinPart > 0.5h ? input.stretch.w : 0.0); // meshes without UV5 (hair) read w = 1: only skin has band rings
                return output;
            }

            half Gauss(float x) { return exp(-x * x); }

            // Floral lace threads: a sharp cut up close; once a texel is smaller than a pixel the mipped mask is its
            // average (about a third), which the cut dropped to bare ground, so far lace fades to its coverage instead.
            half UnderLaceThreads(half laceVal, float2 uvAA, float repeatM)
            {
                half sharp = (half)smoothstep(UNDER_LACE_CUTOFF - 0.05h, UNDER_LACE_CUTOFF + 0.05h, laceVal);
                half far = (half)saturate(max(uvAA.x, uvAA.y) / repeatM * UNDER_LACE_TEX_SIZE - 1.0);
                return lerp(sharp, saturate(laceVal * UNDER_LACE_FAR_GAIN), far);
            }

            // Underwear fabric relief: kind 2 is the elastic rib, any other the worn fabric's own map.
            half4 UnderNormalSample(int kind, float2 uv, float2 dx, float2 dy)
            {
                if (kind == 2)
                    return SAMPLE_TEXTURE2D_GRAD(_StockingJerseyNormal, sampler_StockingJerseyMap, uv, dx, dy);
                return SAMPLE_TEXTURE2D_GRAD(_UnderNormalMap, sampler_StockingKnitMap, uv, dx, dy);
            }

            // The fabric's weave (x light and shade, y roughness, both around 0.5) on the same three charts as the relief.
            half2 UnderWeaveSample(float repeat, float3 tri, float2 uvF, float2 dxF, float2 dyF,
                float2 uvS, float2 dxS, float2 dyS, float2 uvT, float2 dxT, float2 dyT)
            {
                return SAMPLE_TEXTURE2D_GRAD(_UnderDetailMap, sampler_StockingKnitMap, uvF * repeat, dxF * repeat, dyF * repeat).rg * (half)tri.x
                    + SAMPLE_TEXTURE2D_GRAD(_UnderDetailMap, sampler_StockingKnitMap, uvS * repeat, dxS * repeat, dyS * repeat).rg * (half)tri.y
                    + SAMPLE_TEXTURE2D_GRAD(_UnderDetailMap, sampler_StockingKnitMap, uvT * repeat, dxT * repeat, dyT * repeat).rg * (half)tri.z;
            }

            // Anime flush on elbows, knuckles and knees (from the painted-mesh positions) and on the cheeks (VRoid face UVs).
            half SkinBlush(float zone, float3 t, float2 uv)
            {
                if (_SkinPart > 1.5h)
                {
                    float2 d1 = (uv - SKIN_CHEEK_LEFT) / SKIN_CHEEK_SIZE;
                    float2 d2 = (uv - SKIN_CHEEK_RIGHT) / SKIN_CHEEK_SIZE;
                    return SKIN_CHEEK_BLUSH * (exp(-dot(d1, d1)) + exp(-dot(d2, d2)));
                }
                int z = (int)round(zone);
                if (z == 2)
                    return SKIN_ELBOW_BLUSH * Gauss((t.y - SKIN_ELBOW_AT) / SKIN_ELBOW_WIDTH)
                         + SKIN_KNUCKLE_BLUSH * Gauss((t.y - SKIN_KNUCKLE_AT) / SKIN_KNUCKLE_WIDTH);
                if (z == 3)
                    return SKIN_KNEE_BLUSH * Gauss((t.z - SKIN_KNEE_AT) / SKIN_KNEE_WIDTH);
                return 0.0h;
            }

            half3 ToonExtraLight(Light light, float3 normalWS, half softness)
            {
                half b = smoothstep(_ShadeThreshold - softness, _ShadeThreshold + softness, dot(normalWS, light.direction));
                return light.color * (light.distanceAttenuation * light.shadowAttenuation * b);
            }

            // Torches, lamps and extra directional lights, toon-banded; with «Piel de los personajes» Simple none reach the figure.
            half3 CharacterExtraLights(float3 positionWS, float3 normalWS, float4 positionCS, half softness)
            {
                half3 sum = half3(0.0h, 0.0h, 0.0h);
            #if defined(_ADDITIONAL_LIGHTS)
                InputData inputData = (InputData)0;
                inputData.positionWS = positionWS;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(positionCS);
                uint pixelLightCount = GetAdditionalLightsCount();
            #if USE_CLUSTER_LIGHT_LOOP
                [loop] for (uint lightIndex = 0; lightIndex < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); lightIndex++)
                {
                    CLUSTER_LIGHT_LOOP_SUBTRACTIVE_LIGHT_CHECK
                    sum += ToonExtraLight(GetAdditionalLight(lightIndex, positionWS), normalWS, softness);
                }
            #endif
                LIGHT_LOOP_BEGIN(pixelLightCount)
                    sum += ToonExtraLight(GetAdditionalLight(lightIndex, positionWS), normalWS, softness);
                LIGHT_LOOP_END
            #endif
                return sum;
            }

            half4 ForwardFrag(Varyings input, bool isFront : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                clip(CoveredSkin(input.bindPos) ? -1.0 : 1.0);

                half browAlpha = 1.0h;
                float2 baseUV = _BrowWarp.w > 0.5 ? WarpBrowUV(input.uv, browAlpha) : input.uv;
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, baseUV);
                tex.a *= browAlpha;
                if (_EyeDesat > 0.5h)
                {
                    half eyeLuma = dot(tex.rgb, half3(0.299h, 0.587h, 0.114h));
                    half eyePeak = max(tex.r, max(tex.g, tex.b));
                    tex.rgb = lerp(eyeLuma, eyePeak, 0.5h).xxx;
                }
                half4 albedo = tex * _Tint;
                if (_TintRight.a > 0.5h && input.bindPos.x > 0.0) // odd eyes: mesh space, Right bones sit at +x (HumanBody)
                    albedo.rgb = tex.rgb * _TintRight.rgb;
                if (_Cutoff > 0.001h)
                    clip(albedo.a - _Cutoff);
                if (_HairToneOn > 0.5h) // two-colour hair: paint.yz = (along the strand 0 root..1 tip, strand mask) from HumanBody
                    albedo.rgb = tex.rgb * lerp(_Tint.rgb, _Tint2.rgb, (half)(HairToneRamp(input.paintT.x) * input.paintT.y));

                bool painted = false;
                if (_PaintOn > 0.5h)
                {
                    half4 c = half4(0.0h, 0.0h, 0.0h, 0.0h);
                    int zone = (int)round(input.paintZone);
                    float3 t = input.paintT;
                    if (zone == 1)
                    {
                        if (t.x < _Waist)
                            c = _PantsColor;
                        else if (t.x < _Neckline)
                            c = _ShirtColor;
                    }
                    else if (zone == 2)
                    {
                        if (t.y > 1.0)
                            c = _GloveColor;
                        else if (_CuffColor.a > 0.5h && t.y > _CuffFrom)
                            c = _CuffColor;
                        else if (t.y < _SleeveTo)
                            c = _SleeveColor;
                    }
                    else if (zone == 3)
                    {
                        if (t.z < _BootTop)
                            c = _BootColor;
                        else
                            c = _PantsColor;
                    }
                    if (c.a > 0.5h)
                    {
                        albedo.rgb = c.rgb;
                        painted = true;
                    }
                }

                float3 normalWS = normalize(input.normalWS);
                float3 viewDir = GetWorldSpaceNormalizeViewDir(input.positionWS);
                int skinLevel = SkinQualityLevel();
                bool stockingDetail = skinLevel >= 1;
                bool gloveMesh = input.stretch.w > ARMWEAR_PART_BAND - 0.5;
                bool isRing = input.stretch.w > 0.5 && !gloveMesh;
                StockingSide ss = StockingSideAt(input.bindPos.x);
                int bandStyle = (int)round(ss.bandStyle);
                half stockingOpacity = 0.0h;
                // Stocking gradients in uniform control flow, before the stocking branch.
                float2 stockingUV = StockingLegUV(input.bindPos, input.paintT.z);
                float2 netAB = float2(stockingUV.x + stockingUV.y, stockingUV.x - stockingUV.y) / max(ss.net.x, STOCKING_MIN_WIDTH);
                float2 netAA = max(fwidth(netAB), 1e-4);
                float stripeP = input.paintT.z / max(ss.stripe.x, STOCKING_MIN_WIDTH);
                float stripePA = max(fwidth(stripeP), 1e-4);
                float stripeZA = max(fwidth(input.paintT.z), 1e-5);
                float stockingRadius = StockingLegRadius(input.bindPos, input.paintT.z);
                float fwidthU = fwidth(stockingUV.x);
                float2 stockingUVAA = max(fwidth(stockingUV), 1e-5);
                float stockingFootF = dot(input.bindPos, _StockingForward.xyz);
                float stockingFootFA = max(fwidth(stockingFootF), 1e-5);
                float2 stockingDX = ddx(stockingUV); // explicit gradients for the High relief sampled inside branches
                float2 stockingDY = ddy(stockingUV);
                float markPosAA = max(length(fwidth(input.bindPos)), 1e-4); // skin mark footprint in uniform control flow
                ArmWear aw = ArmWearAt(input.bindPos.x); // glove gradients, also in uniform control flow
                float2 armUV = ArmWearUV(input.bindPos, aw);
                float2 armNetAB = float2(armUV.x + armUV.y, armUV.x - armUV.y) / max(aw.net.x, STOCKING_MIN_WIDTH);
                float2 armNetAA = max(fwidth(armNetAB), 1e-4);
                float armStripeP = armUV.y / max(aw.net.w, STOCKING_MIN_WIDTH);
                float armStripeAA = max(fwidth(armStripeP), 1e-4);
                float armAlongAA = max(fwidth(armUV.y), 1e-5);
                float fingerAA = max(fwidth(input.stretch.x), 1e-4);
                float2 armDX = ddx(armUV);
                float2 armDY = ddy(armUV);
                // Underwear coordinates, SDF and gradients in uniform control flow, before the underwear branch.
                float3 underSide = cross(_StockingUp.xyz, _StockingForward.xyz);
                float underH = dot(input.bindPos, _StockingUp.xyz) - _UnderMetrics0.x;
                float underS = dot(input.bindPos, underSide);
                float underF = dot(input.bindPos, _StockingForward.xyz) - _UnderMetrics0.y;
                float underBackT = smoothstep(-UNDER_BACK_SPAN, UNDER_BACK_SPAN, -underF);
                float2 underUV = float2(underS, underH);
                float2 underDX = ddx(underUV);
                float2 underDY = ddy(underUV);
                float2 underUVAA = max(fwidth(underUV), 1e-5);
                // triplanar charts for the fabric relief: the front (s, h) chart alone smeared into swirls where the
                // bust turns to the sides and up; weights from the bind-pose normal
                float3 underBindN = (float3)input.shineBindN.yzw;
                underBindN = underBindN / max(length(underBindN), 1e-4);
                float3 underTriW = pow(abs(float3(dot(underBindN, _StockingForward.xyz), dot(underBindN, underSide), dot(underBindN, _StockingUp.xyz))), UNDER_TRIPLANAR_SHARPNESS);
                underTriW /= max(underTriW.x + underTriW.y + underTriW.z, 1e-5);
                float2 underUVSide = float2(underF, underH);
                float2 underUVTop = float2(underS, underF);
                float2 underDXSide = ddx(underUVSide);
                float2 underDYSide = ddy(underUVSide);
                float2 underDXTop = ddx(underUVTop);
                float2 underDYTop = ddy(underUVTop);
                float underBottomD = -10.0;
                float underTopD = -10.0;
                float2 underSdfs = UnderShapeSdf(abs(underS), underH, underF, underBackT, underBottomD, underTopD);
                float underD = underSdfs.x;
                float underOverD = underSdfs.y;
                float underDAA = max(fwidth(underD), 1e-5);
                float underOverDAA = max(fwidth(underOverD), 1e-5);
                half underOpacity = 0.0h;
                half underSkinBlock = 0.0h;
                int underActiveFabric = UNDER_FABRIC_KNIT;
                half underNormalScale = 0.0h;
                int underNormalKind = 0; // 0 knit, 1 satin, 2 elastic rib, 3 linen, 4 nylon
                half underSpecScale = 1.0h; // from the fabric's roughness map
                int stockingZone = (int)round(input.paintZone);
                bool tightsTorso = _StockingWaist.x > 0.0 && stockingZone == 1 && input.paintT.x < _StockingWaist.x;
                bool sideOn = StockingSideOn(input.bindPos.x);
                bool legPlate = isRing && input.stretch.w > STOCKING_PART_PLATE - 0.5;
                if (_UnderOn > 0.5h && _SkinPart > 0.5h && _SkinPart < 1.5h && !painted && !isRing && !gloveMesh && !legPlate && (stockingZone == 1 || stockingZone == 3 || (stockingZone == 2 && abs(underS) < _UnderMetrics0.z + 0.04)))
                {
                    float uD = stockingZone == 3 ? underBottomD : underD;
                    int uFabric = (int)round(_UnderStyle.x);
                    int uPattern = (int)round(_UnderStyle.y);
                    int uTrim = (int)round(_UnderStyle.z);
                    float uBandW = _UnderStyle.w;
                    int uTopStyle = (int)round(_UnderTop0.x);
                    half3 skinRgb = albedo.rgb;
                    float hipHalfW = max(_UnderMetrics0.z, 1e-4);
                    float torsoArc = (abs(underS) + abs(underF)) > 1e-5 ? atan2(abs(underS), underF) * hipHalfW : 0.0;
                    float edgeArc = torsoArc + underH * 0.6;
                    float scPhase = frac(edgeArc / UNDER_SCALLOP_PITCH);
                    float scX = scPhase * 2.0 - 1.0;
                    float scLobe = sqrt(max(0.0, 1.0 - scX * scX));
                    bool scallopedEdge = (uFabric == UNDER_FABRIC_LACE) || (uTrim == UNDER_TRIM_LACE && uBandW > 1e-4);
                    float dOuter = scallopedEdge ? uD + scLobe * UNDER_SCALLOP_DEPTH : uD;
                    half cover = (half)saturate(dOuter / underDAA + 0.5);

                    half3 baseCol = _UnderColor.rgb;
                    if (uPattern == UNDER_PATTERN_STRIPES)
                    {
                        float sp = frac(underH / UNDER_STRIPE_PITCH);
                        float spAA = max(underUVAA.y / UNDER_STRIPE_PITCH, 1e-4);
                        half stripe = (half)saturate(StockingStripeBand(sp, 0.0, 0.5, spAA) + StockingStripeBand(sp, 1.0, 1.5, spAA));
                        stripe = lerp(stripe, 0.5h, (half)saturate((spAA - 0.35) / 0.35));
                        baseCol = lerp(baseCol, _UnderColor2.rgb, stripe);
                    }
                    else if (uPattern == UNDER_PATTERN_DOTS)
                    {
                        float2 dg = underUV / UNDER_DOT_PITCH;
                        dg.x += 0.5 * abs(fmod(floor(dg.y), 2.0));
                        float2 dp = frac(dg) - 0.5;
                        float dotAA = max(max(underUVAA.x, underUVAA.y) / UNDER_DOT_PITCH, 1e-4);
                        half dotMask = (half)saturate((UNDER_DOT_RADIUS - length(dp)) / dotAA + 0.5);
                        baseCol = lerp(baseCol, _UnderColor2.rgb, dotMask);
                    }

                    // Special top garment details: sarashi diagonal wraps, corset boning + back lacing, suit flap + name tag.
                    half corsetSlit = 0.0h;
                    half corsetCord = 0.0h;
                    if (stockingZone == 1 && uTopStyle == UNDER_TOP_SARASHI && underTopD > -underDAA)
                    {
                        float wrapArc = (abs(underS) + abs(underF)) > 1e-5 ? atan2(underS, underF) * hipHalfW : 0.0;
                        float sl = underH * cos(UNDER_SARASHI_ANGLE) + wrapArc * sin(UNDER_SARASHI_ANGLE);
                        float wf = frac(sl / UNDER_SARASHI_WRAP_PITCH);
                        float wAA = max((underUVAA.y + underUVAA.x) / UNDER_SARASHI_WRAP_PITCH, 1e-4);
                        half wLine = (half)saturate((UNDER_SARASHI_LINE / UNDER_SARASHI_WRAP_PITCH - wf) / wAA + 0.5);
                        half wShade = lerp(UNDER_SARASHI_SHADE, UNDER_SARASHI_LIP, (half)smoothstep(0.0, 0.85, wf));
                        baseCol = baseCol * wShade * (1.0h - UNDER_SARASHI_LINE_DARK * wLine);
                    }
                    else if (stockingZone == 1 && uTopStyle == UNDER_TOP_CORSET && underTopD > -underDAA)
                    {
                        float bonePhase = abs(frac(torsoArc / UNDER_CORSET_BONE_PITCH + 0.5) - 0.5) * UNDER_CORSET_BONE_PITCH;
                        float boneAA = max(underUVAA.x, 1e-4);
                        half boneLine = (half)saturate((UNDER_CORSET_BONE_HALF - bonePhase) / boneAA + 0.5);
                        if (underF < 0.0 && underH > _UnderTop3.w + 0.01 && abs(underS) < UNDER_CORSET_LACE_HALF + UNDER_CORSET_HEM_HALF * 2.0)
                        {
                            float ax = abs(underS);
                            float ly = underH - _UnderTop3.w;
                            float tri = 1.0 - 4.0 * abs(frac(ly / UNDER_CORSET_LACE_PITCH + 0.25) - 0.5);
                            corsetSlit = (half)saturate((UNDER_CORSET_LACE_HALF - ax) / boneAA + 0.5);
                            float cordD = min(abs(underS - UNDER_CORSET_LACE_HALF * tri), abs(underS + UNDER_CORSET_LACE_HALF * tri));
                            corsetCord = (half)saturate((UNDER_CORSET_CORD_HALF - cordD) / boneAA + 0.5) * corsetSlit;
                            half hem = (half)saturate((UNDER_CORSET_HEM_HALF - abs(ax - UNDER_CORSET_LACE_HALF)) / boneAA + 0.5);
                            baseCol *= 1.0h - UNDER_CORSET_HEM_DARK * hem;
                            boneLine = 0.0h;
                        }
                        baseCol *= 1.0h - UNDER_CORSET_BONE_DARK * boneLine;
                    }
                    else if (uTopStyle == UNDER_TOP_SUIT && underF > 0.0 && uD > -underDAA)
                    {
                        if (_UnderTop3.y > 0.5) // FrontFlap
                        {
                            float dhFlap = underH - _UnderTop3.z;
                            half seam = (half)saturate((UNDER_FLAP_SEAM_HALF - abs(dhFlap)) / underUVAA.y + 0.5);
                            half shadow = dhFlap < 0.0 ? (half)saturate(1.0 + dhFlap / UNDER_FLAP_SHADOW_H) : 0.0h;
                            baseCol *= 1.0h - UNDER_FLAP_SHADOW_DARK * max(seam, shadow * shadow);
                        }
                        if (_UnderTop3.x > 0.5) // NameTag
                        {
                            float tagY = _UnderMetrics1.y + UNDER_NAMETAG_Y_OFFSET;
                            float dTag = min(0.5 * UNDER_NAMETAG_W - abs(underS), 0.5 * UNDER_NAMETAG_H - abs(underH - tagY));
                            float tagAA = max(max(underUVAA.x, underUVAA.y), 1e-4);
                            half tagMask = (half)saturate(dTag / tagAA + 0.5);
                            half tagBorder = (half)(saturate((UNDER_NAMETAG_BORDER - dTag) / tagAA + 0.5) * tagMask);
                            half3 tagCol = UNDER_NAMETAG_COLOR * (1.0h - UNDER_NAMETAG_BORDER_DARK * tagBorder);
                            baseCol = lerp(baseCol, tagCol, tagMask);
                        }
                    }

                    half3 underCol = baseCol;
                    half baseOp = 0.0h;
                    half baseSkinBlk = 0.0h;
                    int baseNormalKind = 0;
                    half baseNormalScale = 0.0h;

                    if (cover > 0.0h)
                    {
                        if (uFabric == UNDER_FABRIC_KNIT)
                        {
                            baseOp = cover;
                            baseSkinBlk = cover;
                            baseNormalKind = 0;
                            baseNormalScale = UNDER_KNIT_NORMAL_STRENGTH * cover;
                        }
                        else if (uFabric == UNDER_FABRIC_SATIN)
                        {
                            baseOp = cover;
                            baseSkinBlk = cover;
                            baseNormalKind = 1;
                            baseNormalScale = UNDER_SATIN_NORMAL_STRENGTH * cover;
                        }
                        else if (uFabric == UNDER_FABRIC_LACE)
                        {
                            half laceVal = SAMPLE_TEXTURE2D_GRAD(_UnderLaceMap, sampler_StockingLaceMap,
                                underUV / UNDER_LACE_REPEAT, underDX / UNDER_LACE_REPEAT, underDY / UNDER_LACE_REPEAT).r;
                            half threadMask = UnderLaceThreads(laceVal, underUVAA, UNDER_LACE_REPEAT);
                            half net = UnderHexNet(underUV, underUVAA);
                            half3 ground = lerp(skinRgb * (1.0h - UNDER_TULLE_DARK), baseCol, UNDER_LACE_GROUND_TINT + net * UNDER_LACE_NET_ADD);
                            half3 threadCol = baseCol * (0.92h + 0.16h * laceVal);
                            underCol = lerp(ground, threadCol, threadMask);
                            baseOp = cover;
                            baseSkinBlk = lerp(UNDER_LACE_GROUND_BLOCK + net * 0.20h, 1.0h, threadMask) * cover;
                            baseNormalKind = 0;
                            baseNormalScale = UNDER_LACE_NORMAL_STRENGTH * threadMask * cover;
                        }
                        else if (uFabric == UNDER_FABRIC_NYLON)
                        {
                            baseOp = cover;
                            baseSkinBlk = cover;
                            baseNormalKind = 4;
                            baseNormalScale = UNDER_NYLON_NORMAL_STRENGTH * cover;
                        }
                        else if (uFabric == UNDER_FABRIC_TULLE)
                        {
                            half net = UnderHexNet(underUV, underUVAA);
                            half fresnel = pow(max(1.0h - saturate(dot(normalWS, viewDir)), STOCKING_FRESNEL_EPS), 2.5h);
                            baseOp = saturate(UNDER_TULLE_OPACITY + UNDER_TULLE_NET_ADD * net + UNDER_TULLE_FRESNEL * fresnel) * cover;
                            baseSkinBlk = baseOp;
                        }
                        else // UNDER_FABRIC_LINEN
                        {
                            baseOp = cover;
                            baseSkinBlk = cover;
                            baseNormalKind = 3;
                            baseNormalScale = UNDER_LINEN_NORMAL_STRENGTH * cover;
                        }

                        if (uFabric != UNDER_FABRIC_TULLE)
                        {
                            float wRep = uFabric == UNDER_FABRIC_SATIN ? UNDER_SATIN_REPEAT : uFabric == UNDER_FABRIC_NYLON ? UNDER_NYLON_REPEAT
                                : uFabric == UNDER_FABRIC_LINEN ? UNDER_LINEN_REPEAT : UNDER_KNIT_REPEAT;
                            half wAmount = uFabric == UNDER_FABRIC_SATIN ? UNDER_SATIN_WEAVE : uFabric == UNDER_FABRIC_NYLON ? UNDER_NYLON_WEAVE
                                : uFabric == UNDER_FABRIC_LINEN ? UNDER_LINEN_WEAVE : uFabric == UNDER_FABRIC_LACE ? UNDER_LACE_WEAVE : UNDER_KNIT_WEAVE;
                            half2 fine = UnderWeaveSample(wRep, underTriW, underUV, underDX, underDY,
                                underUVSide, underDXSide, underDYSide, underUVTop, underDXTop, underDYTop);
                            half2 wide = UnderWeaveSample(wRep * UNDER_MACRO_REPEAT, underTriW, underUV, underDX, underDY,
                                underUVSide, underDXSide, underDYSide, underUVTop, underDXTop, underDYTop);
                            half shade = (fine.x - 0.5h + (wide.x - 0.5h) * UNDER_MACRO_SHARE) * wAmount;
                            underCol = saturate(underCol * (1.0h + shade * 2.0h) + shade * UNDER_WEAVE_LIFT);
                            underSpecScale = saturate(1.0h + (0.5h - fine.y) * UNDER_ROUGH_SPEC * 2.0h);
                        }

                        // Edge trims on 0 < d < BandWidth.
                        if (uTrim != UNDER_TRIM_NONE && uBandW > 1e-4)
                        {
                            half3 trimCol = _UnderTrimColor.rgb;
                            half inBand = (half)saturate((uBandW - uD) / underDAA + 0.5) * cover;
                            if (uTrim == UNDER_TRIM_ELASTIC && inBand > 0.0h)
                            {
                                half rib = 0.5h + 0.5h * (half)cos(edgeArc * (STOCKING_TWO_PI / UNDER_ELASTIC_RIB_PITCH));
                                half3 elCol = trimCol * (1.0h - (1.0h - rib) * UNDER_ELASTIC_RIB_DEPTH);
                                float s1 = abs(uD - uBandW);
                                float s2 = abs(uD - (uBandW - UNDER_STITCH_GAP));
                                float dash = smoothstep(0.35, 0.55, frac(edgeArc / UNDER_STITCH_PITCH));
                                half stitch = (half)(saturate((UNDER_STITCH_HALF - min(s1, s2)) / underDAA + 0.5) * dash);
                                elCol *= 1.0h - UNDER_STITCH_DARK * stitch;
                                underCol = lerp(underCol, elCol, inBand);
                                baseOp = max(baseOp, inBand);
                                baseSkinBlk = max(baseSkinBlk, inBand);
                                if (inBand > 0.5h)
                                {
                                    baseNormalKind = 2;
                                    baseNormalScale = UNDER_ELASTIC_NORMAL_STRENGTH * inBand;
                                }
                            }
                            else if (uTrim == UNDER_TRIM_LACE && inBand > 0.0h)
                            {
                                // the floral lace, finer: the stockings' geometric lace read as a checkerboard on a narrow band
                                half lMask = SAMPLE_TEXTURE2D_GRAD(_UnderLaceMap, sampler_StockingLaceMap,
                                    underUV / UNDER_LACE_TRIM_REPEAT, underDX / UNDER_LACE_TRIM_REPEAT, underDY / UNDER_LACE_TRIM_REPEAT).r;
                                half lThread = UnderLaceThreads(lMask, underUVAA, UNDER_LACE_TRIM_REPEAT);
                                half3 laceBandCol = lerp(skinRgb, trimCol, lThread);
                                underCol = lerp(underCol, laceBandCol, inBand);
                                baseOp = lerp(baseOp, cover, inBand);
                                baseSkinBlk = lerp(baseSkinBlk, lThread * cover, inBand);
                            }
                            else if (uTrim == UNDER_TRIM_PICOT && inBand > 0.0h)
                            {
                                underCol = lerp(underCol, trimCol, inBand);
                                baseOp = max(baseOp, inBand);
                                baseSkinBlk = max(baseSkinBlk, inBand);
                            }
                            else if (uTrim == UNDER_TRIM_CORD && inBand > 0.0h)
                            {
                                float cordT = saturate(uD / max(uBandW, 1e-4));
                                float cyl = max(0.0, 1.0 - (2.0 * cordT - 1.0) * (2.0 * cordT - 1.0));
                                half3 cordCol = trimCol * (1.0h - UNDER_CORD_EDGE_DARK * (1.0h - (half)cyl)) + half3(UNDER_CORD_LIGHT, UNDER_CORD_LIGHT, UNDER_CORD_LIGHT) * (half)(cyl * cyl);
                                underCol = lerp(underCol, cordCol, inBand);
                                baseOp = max(baseOp, inBand);
                                baseSkinBlk = max(baseSkinBlk, inBand);
                            }
                        }

                        if (corsetSlit > 0.0h)
                        {
                            baseOp = lerp(baseOp, 0.0h, corsetSlit);
                            baseSkinBlk = lerp(baseSkinBlk, 0.0h, corsetSlit);
                            underCol = lerp(underCol, _UnderTrimColor.rgb, corsetCord);
                            baseOp = max(baseOp, corsetCord);
                            baseSkinBlk = max(baseSkinBlk, corsetCord);
                        }

                        albedo.rgb = lerp(skinRgb, underCol, baseOp);
                        underOpacity = baseOp;
                        underSkinBlock = baseSkinBlk;
                        underActiveFabric = uFabric;
                        underNormalKind = baseNormalKind;
                        underNormalScale = baseNormalScale;
                    }

                    // Features just outside the garment edge: lace eyelash fringe, picot loops, or elastic skin crease + swell.
                    if (uFabric == UNDER_FABRIC_LACE && dOuter <= underDAA && dOuter > -UNDER_EYELASH_LEN - underDAA)
                    {
                        float lashT = saturate(-dOuter / UNDER_EYELASH_LEN);
                        float lashWave = 0.5 + 0.5 * cos(edgeArc * (STOCKING_TWO_PI / UNDER_EYELASH_PITCH));
                        float lashFade = saturate(1.0 - max(underUVAA.x, underUVAA.y) / UNDER_EYELASH_PITCH);
                        half lashBand = (half)(saturate(-dOuter / underDAA + 0.5) * saturate((dOuter + UNDER_EYELASH_LEN) / underDAA + 0.5));
                        half lashShape = (half)lerp(0.35, smoothstep(0.35 + 0.35 * lashT, 0.55 + 0.35 * lashT, lashWave), lashFade);
                        half lashA = lashBand * lashShape * (1.0h - (half)lashT) * UNDER_EYELASH_OPACITY * (1.0h - cover);
                        albedo.rgb = lerp(albedo.rgb, baseCol, lashA);
                        underSkinBlock = max(underSkinBlock, lashA);
                    }
                    if (uTrim == UNDER_TRIM_PICOT && uD < underDAA && uD > -UNDER_PICOT_RADIUS * 2.5 - underDAA)
                    {
                        float pArc = (frac(edgeArc / UNDER_PICOT_PITCH) - 0.5) * UNDER_PICOT_PITCH;
                        float pDist = length(float2(pArc, uD + UNDER_PICOT_RADIUS));
                        half picot = (half)saturate((UNDER_PICOT_RADIUS - pDist) / underDAA + 0.5) * (1.0h - cover);
                        albedo.rgb = lerp(albedo.rgb, _UnderTrimColor.rgb, picot);
                        underOpacity = max(underOpacity, picot);
                        underSkinBlock = max(underSkinBlock, picot);
                    }
                    bool hasCrease = (uFabric != UNDER_FABRIC_LACE && uFabric != UNDER_FABRIC_TULLE)
                        && (uTrim == UNDER_TRIM_ELASTIC || uTrim == UNDER_TRIM_CORD
                            || (uTrim == UNDER_TRIM_NONE && (uFabric == UNDER_FABRIC_KNIT || uFabric == UNDER_FABRIC_SATIN || uFabric == UNDER_FABRIC_NYLON)));
                    if (hasCrease && uD < underDAA && uD > -0.025)
                    {
                        float cArg = min(uD, 0.0) / UNDER_CREASE_WIDTH;
                        float sArg = (min(uD, 0.0) + UNDER_SWELL_OFFSET) / UNDER_SWELL_WIDTH;
                        half outside = 1.0h - baseOp;
                        // cup edges barely press: a full crease drew a dark ring around each cup
                        half creaseShare = underTopD > underBottomD ? UNDER_TOP_CREASE_SHARE : 1.0h;
                        half crease = UNDER_CREASE_DARK * creaseShare * (half)exp(-cArg * cArg) * outside;
                        half swell = UNDER_SWELL_LIGHT * (half)exp(-sArg * sArg) * outside;
                        albedo.rgb = albedo.rgb * (1.0h - crease) + half3(swell, swell * 0.94h, swell * 0.90h) * (0.5h + 0.5h * albedo.rgb);
                    }

                    // Sheer overlay (babydoll, negligee) drawn over both the bottom garment and the skin.
                    if (_UnderOverlayColor.a > 0.01h)
                    {
                        half overCover = (half)saturate(underOverD / underOverDAA + 0.5);
                        if (overCover > 0.0h)
                        {
                            int oFabric = (int)round(_UnderOverlay.x);
                            half3 oCol = _UnderOverlayColor.rgb;
                            half oOp = overCover;
                            if (oFabric == UNDER_FABRIC_TULLE)
                            {
                                half oNet = UnderHexNet(underUV, underUVAA);
                                half oFresnel = pow(max(1.0h - saturate(dot(normalWS, viewDir)), STOCKING_FRESNEL_EPS), 2.5h);
                                oOp = saturate(UNDER_TULLE_OPACITY + UNDER_TULLE_NET_ADD * oNet + UNDER_TULLE_FRESNEL * oFresnel) * overCover;
                            }
                            else if (oFabric == UNDER_FABRIC_LACE)
                            {
                                half oLace = SAMPLE_TEXTURE2D_GRAD(_UnderLaceMap, sampler_StockingLaceMap,
                                    underUV / UNDER_LACE_REPEAT, underDX / UNDER_LACE_REPEAT, underDY / UNDER_LACE_REPEAT).r;
                                half oNet = UnderHexNet(underUV, underUVAA);
                                half oThread = (half)smoothstep(UNDER_LACE_CUTOFF - 0.05h, UNDER_LACE_CUTOFF + 0.05h, oLace);
                                oOp = lerp(UNDER_LACE_GROUND_TINT + oNet * UNDER_LACE_NET_ADD, 1.0h, oThread) * overCover;
                            }
                            albedo.rgb = lerp(albedo.rgb, oCol, oOp);
                            underSkinBlock = max(underSkinBlock, oOp);
                            if (oOp > underOpacity)
                                underActiveFabric = oFabric;
                            underOpacity = max(underOpacity, oOp);
                        }
                    }
                }
                if (isRing && !legPlate && !StockingRingOn(input.bindPos.x))
                    clip(-1.0); // band ring (and bow) of the bare or bandaged leg
                if (legPlate)
                {
                    // leg armour plates (their own renderer): metal colour with a grazing rim, stockings or not
                    albedo.rgb = _LegPlateColor.rgb * (1.0h + STOCKING_METAL_RIM * (half)pow(1.0 - saturate(dot(normalWS, viewDir)), 2.0));
                    stockingOpacity = 1.0h;
                    isRing = false; // no stocking paint on a plate
                }
                bool tightsBorrow = false; // one-leg tights: the bare side keeps the panty part
                if (_StockingWaist.x > 0.0 && !sideOn && !isRing)
                {
                    StockingSide other = StockingSideAt(-input.bindPos.x);
                    tightsBorrow = other.color.a > 0.5h && (tightsTorso
                        || (stockingZone == 3 && input.paintT.z >= min(other.weltFrom, STOCKING_ONE_LEG_CUT)));
                    if (tightsBorrow)
                        ss = other;
                }
                if (!legPlate && ss.color.a > 0.5h && !painted && (sideOn || tightsBorrow) && (isRing || (stockingZone == 3 && input.paintT.z < ss.top) || tightsTorso))
                {
                    float2 legUV = stockingUV;
                    if (input.stretch.w > 1.5)
                    {
                        // ring parts: bow, leather strap, metal (buckle, bell, gold armlet, plates), fabric trims
                        int part = (int)round(input.stretch.w);
                        half3 partColor = part == STOCKING_PART_BOW ? ss.bowColor.rgb
                            : part == STOCKING_PART_STRAP ? ss.strapColor.rgb
                            : part == STOCKING_PART_METAL ? ss.metalColor.rgb : ss.trimColor.rgb;
                        if (part == STOCKING_PART_METAL)
                            partColor *= 1.0h + STOCKING_METAL_RIM * (half)pow(1.0 - saturate(dot(normalWS, viewDir)), 2.0);
                        else if (part != STOCKING_PART_BOW && stockingDetail)
                        {
                            half grain = SAMPLE_TEXTURE2D(_StockingJerseyMap, sampler_StockingJerseyMap, legUV * STOCKING_JERSEY_REPEAT).r;
                            partColor *= 1.0h - (1.0h - grain) * STOCKING_FABRIC_DARKEN;
                        }
                        partColor *= 1.0h - 0.9h * (half)saturate(input.stretch.w - part) * (part == 5 ? 1.0h : 0.0h); // loose socks: the creases between rolls
                        stockingOpacity = 1.0h;
                        albedo.rgb = partColor;
                    }
                    else if (isRing)
                    {
                        if (StockingIsLace(bandStyle))
                        {
                            half laceMask = StockingLaceMask(legUV, bandStyle);
                            clip(laceMask - STOCKING_LACE_CUTOFF);
                        }
                        half3 bandColor = ss.bandColor.a > 0.5h ? ss.bandColor.rgb : ss.color.rgb;
                        if (bandStyle == 1)
                        {
                            half rib = 0.5h + 0.5h * (half)cos(legUV.x * (STOCKING_TWO_PI / STOCKING_RIB_SPACING));
                            // finer than the pixels from afar: their average, not moire
                            rib = lerp(rib, 0.5h, (half)smoothstep(0.25, 0.5, (abs(stockingDX.x) + abs(stockingDY.x)) / STOCKING_RIB_SPACING));
                            bandColor *= 1.0h - (1.0h - rib) * STOCKING_RIB_DEPTH;
                        }
                        if (stockingDetail)
                        {
                            half jerseyMask = SAMPLE_TEXTURE2D(_StockingJerseyMap, sampler_StockingJerseyMap, legUV * STOCKING_JERSEY_REPEAT).r;
                            bandColor *= 1.0h - (1.0h - jerseyMask) * STOCKING_JERSEY_DARKEN;
                        }
                        stockingOpacity = 1.0h;
                        albedo.rgb = bandColor;
                    }
                    else
                    {
                        bool isRight = input.bindPos.x > 0.0; // mesh space: Right bones sit at +x (HumanBody)
                        float4 drive = isRight ? _StockingDriveR : _StockingDriveL;
                        float strain = dot(input.stretch.xyz, drive.xyz);
                        half op = ss.sheer;
                        op *= 1.0h - ss.stretch * (half)saturate(strain);
                        op = lerp(op, 1.0h, (half)saturate(-strain) * STOCKING_COMPRESS_DENSITY);
                        half fresnel = pow(max(1.0h - saturate(dot(normalWS, viewDir)), STOCKING_FRESNEL_EPS), max(_StockingEdge, STOCKING_EDGE_MIN));
                        int pattern = (int)round(ss.pattern);
                        bool welt = tightsTorso ? ss.weltFrom < 1.5 : input.paintT.z >= ss.weltFrom; // tights: a panty welt reaches the torso
                        if (pattern == 3)
                            op = max(welt ? STOCKING_WELT_OPACITY : StockingNetCoverage(netAB, netAA, strain, ss.net), fresnel * STOCKING_NET_EDGE);
                        else
                        {
                            op = lerp(op, 1.0h, fresnel);
                            if (stockingDetail)
                            {
                                half knitMask = SAMPLE_TEXTURE2D(_StockingKnitMap, sampler_StockingKnitMap, legUV * STOCKING_KNIT_REPEAT).r;
                                op += (knitMask - 0.5h) * STOCKING_KNIT_CONTRAST;
                            }
                            if (welt)
                                op = max(op, STOCKING_WELT_OPACITY);
                        }
                        if (tightsTorso && input.paintT.x >= _StockingWaist.x - _StockingWaist.y)
                            op = 1.0h;
                        if (!tightsTorso && input.paintT.z >= ss.top - ss.band && !StockingIsLace(bandStyle))
                            op = 1.0h;
                        half3 knitColor = ss.color.rgb;
                        if (pattern == 1 || pattern == 2)
                        {
                            float aa = stripeZA;
                            half stripe;
                            if (pattern == 1)
                            {
                                float fp = frac(stripeP);
                                stripe = (half)StockingStripeBand(fp, 0.0, 0.5, stripePA)
                                    + (half)StockingStripeBand(fp, 1.0, 1.5, stripePA); // wraps the antialias over the cell edge
                            }
                            else
                            {
                                float k = (ss.top - ss.band - ss.stripe.y) - input.paintT.z;
                                float w = ss.stripe.z;
                                stripe = (half)(StockingStripeBand(k, 0.0, w, aa) + StockingStripeBand(k, w + ss.stripe.w, 2.0 * w + ss.stripe.w, aa));
                            }
                            knitColor = lerp(knitColor, ss.color2.rgb, saturate(stripe));
                        }
                        if (pattern >= STOCKING_PATTERN_RIPPED && !tightsTorso)
                        {
                            float r = max(stockingRadius, STOCKING_MIN_RADIUS);
                            float aaU = stockingUVAA.x;
                            if (pattern == STOCKING_PATTERN_RIPPED)
                            {
                                float3 rip = StockingRips(stockingUV, stockingUVAA);
                                op *= 1.0h - STOCKING_RUN_SHEER * (half)rip.y;
                                op = max(op, STOCKING_WELT_OPACITY * (half)rip.z);
                                op = lerp(op, 0.0h, (half)rip.x);
                            }
                            else if (pattern == STOCKING_PATTERN_SEAM)
                            {
                                float seamHalf = max(STOCKING_SEAM_HALF, 0.75 * aaU); // at least a pixel wide: far away it broke into dashes
                                half seam = (half)(saturate((seamHalf - (STOCKING_PI * r - abs(stockingUV.x))) / aaU + 0.5) * (STOCKING_SEAM_HALF / seamHalf));
                                knitColor *= 1.0h - (1.0h - STOCKING_SEAM_DARKEN) * seam;
                                op = max(op, STOCKING_SEAM_OPACITY * seam);
                            }
                            else if (pattern == STOCKING_PATTERN_GRADIENT)
                            {
                                float g = smoothstep(STOCKING_GRADIENT_FROM, STOCKING_GRADIENT_TO, input.paintT.z / max(min(ss.top, 1.0), 1e-3));
                                knitColor = lerp(ss.color.rgb, ss.color2.rgb, (half)g);
                            }
                            else if (pattern == STOCKING_PATTERN_SPLIT)
                            {
                                half front = (half)saturate((0.5 * STOCKING_PI * r - abs(stockingUV.x)) / aaU + 0.5);
                                knitColor = lerp(ss.color2.rgb, ss.color.rgb, front);
                            }
                            else if (pattern == STOCKING_PATTERN_DAMASK)
                                knitColor = lerp(knitColor, ss.color2.rgb, StockingDamask(stockingUV, stockingUVAA));
                            else if (pattern == STOCKING_PATTERN_RUNES)
                            {
                                half rune = StockingRunes(stockingUV, stockingUVAA);
                                knitColor = lerp(knitColor, ss.color2.rgb * STOCKING_RUNE_GLOW, rune);
                                op = max(op, rune);
                            }
                            else if (pattern == STOCKING_PATTERN_ARGYLE)
                            {
                                float2 arg = StockingArgyle(stockingUV, stockingUVAA);
                                knitColor = lerp(ss.color.rgb, ss.color2.rgb, (half)arg.x);
                                half3 lineColor = ss.bandColor.a > 0.5h ? ss.bandColor.rgb : ss.color2.rgb;
                                knitColor = lerp(knitColor, lineColor, (half)arg.y);
                            }
                            else if (pattern == STOCKING_PATTERN_STIRRUP)
                            {
                                float4 c = input.bindPos.x > 0.0 ? _StockingLegCentreR : _StockingLegCentreL;
                                float h = stockingUV.y;
                                float toe = saturate((stockingFootF - (c.y + STOCKING_STIRRUP_TOE)) / stockingFootFA + 0.5)
                                    * saturate((STOCKING_STIRRUP_FOOT_TOP - h) / stockingUVAA.y + 0.5);
                                float heel = saturate(((c.y - STOCKING_STIRRUP_HEEL) - stockingFootF) / stockingFootFA + 0.5)
                                    * saturate((STOCKING_STIRRUP_HEEL_TOP - h) / stockingUVAA.y + 0.5);
                                op = lerp(op, 0.0h, (half)max(toe, heel));
                            }
                            else if (pattern == STOCKING_PATTERN_BANDAGE)
                            {
                                float sl = stockingUV.y * cos(STOCKING_BANDAGE_ANGLE) + stockingUV.x * sin(STOCKING_BANDAGE_ANGLE);
                                float f = frac(sl / STOCKING_BANDAGE_PITCH);
                                float fa = max((stockingUVAA.y + stockingUVAA.x) / STOCKING_BANDAGE_PITCH, 1e-4);
                                half edge = (half)saturate((STOCKING_BANDAGE_LINE / STOCKING_BANDAGE_PITCH - f) / fa + 0.5);
                                half shade = lerp(STOCKING_BANDAGE_SHADE, STOCKING_BANDAGE_LIP, (half)smoothstep(0.0, 0.85, f));
                                knitColor = ss.color.rgb * shade * (1.0h - STOCKING_BANDAGE_EDGE_DARKEN * edge);
                                op = (half)saturate((stockingUV.y - STOCKING_BANDAGE_BOTTOM) / stockingUVAA.y + 0.5);
                            }
                        }
                        if (ss.lacing.x > 0.5 && !tightsTorso)
                        {
                            // laced slit down the outer thigh: skin between crossed cords, darker hems
                            float r = max(stockingRadius, STOCKING_MIN_RADIUS);
                            float lx = stockingUV.x - (input.bindPos.x < 0.0 ? -1.0 : 1.0) * 0.5 * STOCKING_PI * r;
                            float ly = (ss.top - ss.band - ss.lacing.y) - input.paintT.z;
                            if (ly >= 0.0 && ly <= ss.lacing.z)
                            {
                                float aaU = stockingUVAA.x;
                                float tri = 1.0 - 4.0 * abs(frac(ly / max(ss.lacing.w, STOCKING_MIN_WIDTH) + 0.25) - 0.5);
                                float hw = STOCKING_LACE_SLIT_HALF;
                                half slit = (half)saturate((hw - abs(lx)) / aaU + 0.5);
                                float cordD = min(abs(lx - hw * tri), abs(lx + hw * tri));
                                half cord = (half)saturate((STOCKING_LACE_CORD_HALF - cordD) / aaU + 0.5);
                                half hem = (half)saturate((STOCKING_LACE_HEM - abs(abs(lx) - hw)) / aaU + 0.5);
                                op = lerp(op, 0.0h, slit);
                                knitColor *= 1.0h - (1.0h - STOCKING_LACE_HEM_DARKEN) * hem;
                                op = max(op, hem);
                                knitColor = lerp(knitColor, ss.trimColor.rgb, cord);
                                op = max(op, cord);
                            }
                        }
                        stockingOpacity = saturate(op);
                        albedo.rgb = lerp(albedo.rgb, knitColor, stockingOpacity);
                    }
                }
                if (ss.garter.y > 0.0 && !painted) // belt bounds are set on both legs when either wears garters
                {
                    half garter = 0.0h;
                    if (stockingZone == 1 && input.paintT.x >= ss.garter.x && input.paintT.x < ss.garter.y)
                        garter = 1.0h; // belt
                    bool strapZone = (stockingZone == 3 && input.paintT.z >= ss.top) || (stockingZone == 1 && input.paintT.x < ss.garter.x);
                    if (strapZone && sideOn && ss.garter.z > 0.0)
                    {
                        // Two straps per leg, front and outer side, from the band top to the belt.
                        float sideAngle = (input.bindPos.x < 0.0 ? -1.0 : 1.0) * STOCKING_GARTER_SIDE_ANGLE;
                        float r = max(stockingRadius, STOCKING_MIN_RADIUS);
                        float front = abs(stockingUV.x);
                        float outer = abs(stockingUV.x - sideAngle * r);
                        float aaU = max(fwidthU, 1e-5);
                        garter = max(garter, (half)saturate((ss.garter.z - min(front, outer)) / aaU + 0.5));
                    }
                    if (garter > 0.0h)
                    {
                        StockingSide gs = ss; // the belt takes the garter leg's colour (HLSL has no ?: on structs)
                        if (ss.garter.z <= 0.0)
                            gs = StockingSideAt(-input.bindPos.x);
                        albedo.rgb = lerp(albedo.rgb, gs.bandColor.a > 0.5h ? gs.bandColor.rgb : gs.color.rgb, garter);
                        stockingOpacity = max(stockingOpacity, garter);
                    }
                }
                if (gloveMesh)
                {
                    // glove parts: band, metal (finger loop, hoops, buckles, studs), fabric trims, leather straps
                    int part = (int)round(input.stretch.w);
                    half3 pc = part == ARMWEAR_PART_METAL ? aw.metalColor.rgb : part == ARMWEAR_PART_TRIM ? aw.trimColor.rgb
                        : part == ARMWEAR_PART_LEATHER ? aw.leatherColor.rgb : aw.bandColor.rgb;
                    if (part == ARMWEAR_PART_METAL)
                        pc *= 1.0h + STOCKING_METAL_RIM * (half)pow(1.0 - saturate(dot(normalWS, viewDir)), 2.0);
                    else if (stockingDetail)
                    {
                        half grain = SAMPLE_TEXTURE2D_GRAD(_StockingJerseyMap, sampler_StockingJerseyMap, armUV * STOCKING_JERSEY_REPEAT,
                            armDX * STOCKING_JERSEY_REPEAT, armDY * STOCKING_JERSEY_REPEAT).r;
                        pc *= 1.0h - (1.0h - grain) * STOCKING_FABRIC_DARKEN;
                    }
                    albedo.rgb = pc;
                    stockingOpacity = 1.0h;
                }
                else if (stockingZone == 2 && aw.color.a > 0.5h && !painted)
                {
                    // painted glove: top edge, lower edge of a sleeve, and how far over the hand
                    float len = aw.axis.w;
                    float armPos = input.paintT.y;
                    int hand = (int)round(aw.hand.x);
                    half cover = (half)saturate((armUV.y - aw.shape.x * len) / armAlongAA + 0.5);
                    cover *= (half)saturate((aw.shape.y * len - armUV.y) / armAlongAA + 0.5);
                    if (hand == 1)
                        cover *= (half)saturate((0.5 - input.stretch.x) / fingerAA + 0.5);
                    else if (hand == 3 && armPos > 1.0)
                    {
                        // back of the hand in a point to the middle knuckle, palm free
                        half dorsal = (half)saturate(dot((float3)input.shineBindN.yzw, _StockingUp.xyz) * ARMWEAR_DORSAL_SHARP + 0.5);
                        float lat = abs(dot(input.bindPos, _StockingForward.xyz) - aw.hand.z);
                        float tip = aw.hand.y - (aw.hand.y - 1.0) * saturate(lat / max(aw.hand.w, STOCKING_MIN_WIDTH));
                        cover *= dorsal * (half)saturate((tip * len - armUV.y) / armAlongAA + 0.5);
                    }
                    if (cover > 0.0h)
                    {
                        int armPattern = (int)round(aw.shape.w);
                        half3 col = aw.color.rgb;
                        half awOp = (half)aw.fabric.y;
                        float below = armUV.y - aw.shape.x * len; // metres under the top edge
                        if (armPattern == 1)
                        {
                            half stripe = (half)saturate((abs(frac(armStripeP) - 0.5) - 0.25) / armStripeAA + 0.5);
                            col = lerp(col, aw.color2.rgb, stripe);
                        }
                        else if (armPattern == 2)
                            awOp = StockingNetCoverage(armNetAB, armNetAA, 0.0, aw.net);
                        else if (armPattern == 3)
                        {
                            half lace = SAMPLE_TEXTURE2D_GRAD(_StockingLaceMap, sampler_StockingLaceMap, armUV * STOCKING_LACE_REPEAT,
                                armDX * STOCKING_LACE_REPEAT, armDY * STOCKING_LACE_REPEAT).r;
                            awOp *= (half)saturate((lace - STOCKING_LACE_CUTOFF) * ARMWEAR_LACE_SHARP);
                        }
                        if (aw.shape.z > 0.0 && (below < aw.shape.z || (hand == 1 && armPos > 1.0)))
                        {
                            // ribbed cuff on the top edge, and over the hand of fingerless warmers
                            half rib = 0.5h + 0.5h * (half)cos(armUV.x * (STOCKING_TWO_PI / STOCKING_RIB_SPACING));
                            col = aw.cuffColor.rgb * (1.0h - (1.0h - rib) * STOCKING_RIB_DEPTH);
                            awOp = 1.0h;
                        }
                        if (aw.fabric.x > 0.0 && (below < aw.fabric.x || (hand == 0 && aw.shape.y * len - armUV.y < aw.fabric.x)))
                        {
                            col = aw.color2.rgb; // trim along the edges
                            awOp = 1.0h;
                        }
                        if (stockingDetail && armPattern != 2)
                        {
                            half grain = SAMPLE_TEXTURE2D_GRAD(_StockingJerseyMap, sampler_StockingJerseyMap, armUV * STOCKING_JERSEY_REPEAT,
                                armDX * STOCKING_JERSEY_REPEAT, armDY * STOCKING_JERSEY_REPEAT).r;
                            col *= 1.0h - (1.0h - grain) * STOCKING_JERSEY_DARKEN;
                        }
                        awOp *= cover;
                        albedo.rgb = lerp(albedo.rgb, col, awOp);
                        stockingOpacity = max(stockingOpacity, awOp);
                    }
                }
                half skinExpose = saturate(1.0h - max(stockingOpacity, underSkinBlock));

                bool skin = _SkinPart > 0.5h && skinLevel >= 1;
                bool skinHigh = skin && skinLevel >= 2;
                half closeUp = saturate((SKIN_DETAIL_FADE_END - distance(input.positionWS, _WorldSpaceCameraPos))
                    / (SKIN_DETAIL_FADE_END - SKIN_DETAIL_FADE_START));
                if (skin && !painted)
                {
                    // blotchy redness so the skin is not plastic-flat
                    half mottle = SkinNoise(input.bindPos * SKIN_MOTTLE_FREQ) * 0.6h
                                + SkinNoise(input.bindPos * SKIN_MOTTLE_FREQ * 2.9 + 11.0) * 0.4h;
                    mottle = (mottle - 0.5h) * 2.0h;
                    albedo.rgb *= 1.0h + half3(0.0h, -SKIN_MOTTLE_GREEN, -SKIN_MOTTLE_BLUE) * (mottle * skinExpose);
                    albedo.rgb *= lerp(half3(1.0h, 1.0h, 1.0h), SKIN_BLUSH_COLOR,
                        saturate(SkinBlush(input.paintZone, input.paintT, input.uv)) * skinExpose);
                    if (skinHigh && _SkinPart > 1.5h && _Freckles > 0.0h)
                    {
                        half spot = step(0.86h, SkinNoise(input.bindPos * SKIN_FRECKLE_FREQ))
                                  * SkinNoise(input.bindPos * SKIN_MOTTLE_FREQ * 4.0 + 37.0);
                        albedo.rgb *= 1.0h - SKIN_FRECKLE_DARKEN * _Freckles * closeUp * spot * skinExpose * half3(0.2h, 0.6h, 0.8h);
                    }
                }

                // Painted anime face options: blush, eyeshadow, lipstick, beauty mark (face skin only), eyeliner and pupil SDFs.
                if (_SkinPart > 1.5h && !painted && input.bindPos.y > FACE_FRONT_MIN_Y)
                {
                    if (_FaceBlush > 0.001h)
                    {
                        float2 blushCenter = float2(_FaceEye.x + FACE_BLUSH_OFFSET_X, _FaceEye.z + FACE_BLUSH_OFFSET_Z);
                        float2 bd = (float2(abs(input.bindPos.x), input.bindPos.z) - blushCenter) / float2(FACE_BLUSH_RADIUS_X, FACE_BLUSH_RADIUS_Z);
                        half bm = (half)saturate(1.0 - dot(bd, bd));
                        bm *= bm;
                        albedo.rgb = lerp(albedo.rgb, FACE_BLUSH_COLOR, bm * _FaceBlush * FACE_BLUSH_MAX_STRENGTH);
                    }
                    if (_EyeshadowColor.a > 0.001h)
                    {
                        float2 shadowCenter = float2(_FaceEye.x + FACE_SHADOW_OFFSET_X, _FaceEye.z - FACE_SHADOW_OFFSET_Z);
                        float2 sd = (float2(abs(input.bindPos.x), input.bindPos.z) - shadowCenter) / float2(FACE_SHADOW_RADIUS_X, FACE_SHADOW_RADIUS_Z);
                        half sm = (half)smoothstep(1.0, FACE_SHADOW_SOFT_INNER, length(sd));
                        half3 shadowTint = lerp(_EyeshadowColor.rgb, _EyeshadowColor.rgb * albedo.rgb, FACE_SHADOW_MUL_SHARE);
                        albedo.rgb = lerp(albedo.rgb, shadowTint, sm * _EyeshadowColor.a * FACE_SHADOW_MAX_STRENGTH);
                    }
                    if (_LipColor.a > 0.001h)
                    {
                        float2 ld = (input.bindPos.xz - _FaceMouth.xz) / float2(FACE_LIP_RADIUS_X, FACE_LIP_RADIUS_Z);
                        half lm = (half)smoothstep(1.0, FACE_LIP_SOFT_INNER, length(ld));
                        half3 lipTint = lerp(_LipColor.rgb, _LipColor.rgb * albedo.rgb, FACE_LIP_MUL_SHARE);
                        albedo.rgb = lerp(albedo.rgb, lipTint, lm * _LipColor.a * FACE_LIP_MAX_STRENGTH);
                    }
                    if (_FaceMark.w > 0.5)
                    {
                        float md = length(input.bindPos.xz - _FaceMark.xy);
                        half mm = (half)smoothstep(_FaceMark.z, _FaceMark.z * FACE_MARK_INNER_RATIO, md);
                        albedo.rgb = lerp(albedo.rgb, FACE_MARK_COLOR, mm * FACE_MARK_OPACITY);
                    }
                }
                if (_SkinPart > 1.5h && !painted && _BeardStyle > 0.5h && _BeardColor.a > 0.001h)
                {
                    ApplyFaceBeard(albedo.rgb, input.bindPos, (float3)input.shineBindN.yzw, markPosAA, (int)round(_BeardStyle), _BeardColor.rgb);
                }
                if (_SkinPart > 0.5h && !painted && (_Mark0Params.z > 0.5 || _Mark1Params.z > 0.5 || _Mark2Params.z > 0.5))
                {
                    float3 bindN = (float3)input.shineBindN.yzw;
                    float bindNLen = length(bindN);
                    half3 unmarked = albedo.rgb;
                    bindN = bindNLen > 1e-4 ? bindN / bindNLen : float3(0.0, 1.0, 0.0);
                    ApplySkinMark(albedo.rgb, input.bindPos, bindN, markPosAA, skinExpose, _Mark0Pos, _Mark0Params, _Mark0Color);
                    ApplySkinMark(albedo.rgb, input.bindPos, bindN, markPosAA, skinExpose, _Mark1Pos, _Mark1Params, _Mark1Color);
                    ApplySkinMark(albedo.rgb, input.bindPos, bindN, markPosAA, skinExpose, _Mark2Pos, _Mark2Params, _Mark2Color);
                    // the VRoid underwear lives in the body texture: white or black, where skin is clearly redder than blue
                    half skinness = (half)saturate((tex.r - tex.b - MARK_SKIN_HUE_LOW) / (MARK_SKIN_HUE_HIGH - MARK_SKIN_HUE_LOW));
                    albedo.rgb = lerp(unmarked, albedo.rgb, skinness);
                }
                if (_EyelineColor.a > 0.5h)
                {
                    half luma = dot(tex.rgb, half3(0.299h, 0.587h, 0.114h));
                    albedo.rgb = _EyelineColor.rgb * lerp(FACE_EYELINE_DARK_FLOOR, 1.0h, luma);
                }
                if (_PupilShape.x > 0.5)
                {
                    float irisU = input.uv.x < 0.5 ? IRIS_RIGHT_UV_X : IRIS_LEFT_UV_X;
                    float2 irisP = float2((input.uv.x - irisU) * IRIS_UV_ASPECT_X, input.uv.y - IRIS_UV_Y);
                    float irisDist = length(irisP);
                    if (irisDist < IRIS_CLIP_RADIUS)
                    {
                        // cover the texture's round pupil with the iris's own colour, so a dark shape reads on it
                        half3 ring = PUPIL_FILL_GREY; // the iris texture around the pupil is this flat grey before the eye colour tints it
                        half3 eyeTint = (_TintRight.a > 0.5h && input.bindPos.x > 0.0) ? _TintRight.rgb : _Tint.rgb;
                        half fill = (half)smoothstep(PUPIL_FILL_RADIUS, PUPIL_FILL_RADIUS - PUPIL_FILL_SOFT, irisDist);
                        albedo.rgb = lerp(albedo.rgb, ring * eyeTint, fill);
                        float2 q = irisP / max(_PupilShape.y, 1e-4);
                        float sdf = PupilSdf((int)round(_PupilShape.x), q);
                        half irisMask = (half)smoothstep(IRIS_CLIP_RADIUS, IRIS_CLIP_RADIUS - IRIS_CLIP_SOFT, irisDist);
                        half pupilMask = (half)smoothstep(PUPIL_EDGE_SOFT, -PUPIL_EDGE_SOFT, sdf) * irisMask;
                        albedo.rgb = lerp(albedo.rgb, ring * eyeTint * PUPIL_SHAPE_SHADE, pupilMask * PUPIL_OPACITY); // a fixed near-black rendered lilac on the iris
                        albedo.a = max(albedo.a, pupilMask); // the iris blends over the eye white: a see-through shape read grey
                    }
                }

                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                Light mainLight = GetMainLight(shadowCoord);

                bool hairShine = _HairShine > 0.5h && _GremioHairShineOff < 0.5h;
                half3 shadeColor = _ShadeColor.rgb;
                if (hairShine)
                {
                    // cards are drawn from both sides: light the side the camera sees
                    normalWS = isFront ? normalWS : -normalWS;
                    // shadows take the hair's own hue instead of the shared grey
                    half3 hue = albedo.rgb / max(max(albedo.r, max(albedo.g, albedo.b)), 0.05h);
                    shadeColor *= lerp(half3(1.0h, 1.0h, 1.0h), hue, _ShadeSaturation);
                }

                half softness = _ShadeSoftness;
                if (skin)
                {
                    shadeColor = SKIN_SHADE_COLOR;
                    // fabric over the skin shades neutral: the pink skin shade turned white satin into skin colour
                    shadeColor = lerp(shadeColor, UNDER_FABRIC_SHADE_COLOR, 1.0h - (1.0h - underOpacity) * (1.0h - stockingOpacity)); // white socks came out pink
                    if (skinHigh)
                    {
                        softness = max(softness, SKIN_SOFTNESS_HIGH);
                        if (closeUp > 0.0h && !painted && _SkinPart < 1.5h) // body only: on the flat anime face they read as a rash
                        {
                            // pores: bump from screen-space derivatives of a fine noise (Mikkelsen surface gradient)
                            float h = SkinNoise(input.bindPos * SKIN_PORE_FREQ) * SKIN_PORE_DEPTH * closeUp * skinExpose;
                            float3 dpdx = ddx(input.positionWS);
                            float3 dpdy = ddy(input.positionWS);
                            float3 r1 = cross(dpdy, normalWS);
                            float3 r2 = cross(normalWS, dpdx);
                            float det = dot(dpdx, r1);
                            float3 surfGrad = sign(det) * (ddx(h) * r1 + ddy(h) * r2);
                            normalWS = normalize(abs(det) * normalWS - surfGrad);
                        }
                    }
                }

                if (skinHigh && stockingOpacity > 0.0h && input.stretch.w < 1.5)
                {
                    // knit or band relief in the leg's own frame: x around the leg, y up the leg (not on the bow)
                    float repeat = isRing ? STOCKING_JERSEY_REPEAT : STOCKING_KNIT_REPEAT;
                    float2 uv = stockingUV * repeat;
                    half4 packed = isRing
                        ? SAMPLE_TEXTURE2D_GRAD(_StockingJerseyNormal, sampler_StockingJerseyMap, uv, stockingDX * repeat, stockingDY * repeat)
                        : SAMPLE_TEXTURE2D_GRAD(_StockingKnitNormal, sampler_StockingKnitMap, uv, stockingDX * repeat, stockingDY * repeat);
                    half3 n = UnpackNormalScale(packed, STOCKING_NORMAL_STRENGTH * stockingOpacity);
                    float3 upWS = normalize(TransformObjectToWorldDir(_StockingUp.xyz));
                    float3 aroundWS = normalize(cross(upWS, normalWS) + 1e-5);
                    float3 alongWS = cross(normalWS, aroundWS);
                    normalWS = normalize(aroundWS * n.x + alongWS * n.y + normalWS * n.z);
                }

                if (skinHigh && underNormalScale > 0.01h && stockingOpacity < 0.95h)
                {
                    float uRep = underNormalKind == 1 ? UNDER_SATIN_REPEAT : underNormalKind == 2 ? STOCKING_JERSEY_REPEAT : underNormalKind == 3 ? UNDER_LINEN_REPEAT
                        : underNormalKind == 4 ? UNDER_NYLON_REPEAT : UNDER_KNIT_REPEAT;
                    half uScale = underNormalScale * (1.0h - stockingOpacity);
                    half3 uNF = UnpackNormalScale(UnderNormalSample(underNormalKind, underUV * uRep, underDX * uRep, underDY * uRep), uScale);
                    half3 uNS = UnpackNormalScale(UnderNormalSample(underNormalKind, underUVSide * uRep, underDXSide * uRep, underDYSide * uRep), uScale);
                    half3 uNT = UnpackNormalScale(UnderNormalSample(underNormalKind, underUVTop * uRep, underDXTop * uRep, underDYTop * uRep), uScale);
                    half3 uN = normalize(half3(uNF.xy * (half)underTriW.x + uNS.xy * (half)underTriW.y + uNT.xy * (half)underTriW.z, 1.0h));
                    float3 uUpWS = normalize(TransformObjectToWorldDir(_StockingUp.xyz));
                    float3 uAroundWS = normalize(cross(uUpWS, normalWS) + 1e-5);
                    float3 uAlongWS = cross(normalWS, uAroundWS);
                    normalWS = normalize(uAroundWS * uN.x + uAlongWS * uN.y + normalWS * uN.z);
                }

                half ndotl = dot(normalWS, mainLight.direction);
                half turned = smoothstep(_ShadeThreshold - softness, _ShadeThreshold + softness, ndotl);
                half band = turned * mainLight.shadowAttenuation;

                half3 toonLight = mainLight.color * lerp(shadeColor, half3(1.0h, 1.0h, 1.0h), band);
                half3 ambient = SampleSH(normalWS);
                // SSAO darkens the figure like the scene around it (armpits, under the hair, feet on the floor)
                AmbientOcclusionFactor ao = GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(input.positionCS));
                toonLight *= ao.directAmbientOcclusion;
                ambient *= ao.indirectAmbientOcclusion;
                half3 color;
                if (skin)
                {
                    half3 total = toonLight + ambient + CharacterExtraLights(input.positionWS, normalWS, input.positionCS, softness);
                    // cap the light so pale skin keeps its colour instead of burning to white
                    total /= max(1.0h, max(total.r, max(total.g, total.b)));
                    color = albedo.rgb * total;
                    if (skinHigh)
                    {
                        // where the skin turns from the light, not at the edge of a shadow thrown on it (a bright line under sleeves and skirts)
                        half edge = Gauss((turned - 0.5h) / SKIN_TERMINATOR_WIDTH) * mainLight.shadowAttenuation;
                        color += albedo.rgb * SKIN_TERMINATOR_COLOR * (edge * skinExpose) * mainLight.color;
                        half rim = pow(1.0h - saturate(dot(normalWS, viewDir)), 4.0h) * SKIN_RIM;
                        color += mainLight.color * albedo.rgb * rim * (0.35h + 0.65h * band);
                        half nh = saturate(dot(normalWS, normalize(mainLight.direction + viewDir)));
                        half sheen = smoothstep(0.80h, 0.98h, nh);
                        if (!painted && _SkinPart < 1.5h)
                            color += mainLight.color * sheen * sheen * SKIN_SHEEN * band * closeUp * skinExpose;
                    }
                }
                else
                {
                    // hair, eyes and VRoid clothes take torchlight too, not only the skin
                    half3 extra = skinLevel >= 1 ? CharacterExtraLights(input.positionWS, normalWS, input.positionCS, softness) : half3(0.0h, 0.0h, 0.0h);
                    color = albedo.rgb * (toonLight + ambient + extra);
                }

                if (stockingDetail && stockingOpacity > 0.0h)
                {
                    half ndotv = max(saturate(dot(normalWS, viewDir)), STOCKING_FRESNEL_EPS);
                    half stockingSheen = pow(ndotv, STOCKING_SHEEN_POWER) * saturate(ndotl * 0.5h + 0.5h);
                    color += mainLight.color * (STOCKING_SHEEN_STRENGTH * stockingSheen * stockingOpacity);
                }

                if (stockingDetail && underOpacity > 0.01h && stockingOpacity < 0.99h)
                {
                    half uVis = underOpacity * (1.0h - stockingOpacity);
                    half uNdotV = max(saturate(dot(normalWS, viewDir)), STOCKING_FRESNEL_EPS);
                    float3 uHalf = normalize(mainLight.direction + viewDir);
                    half uNdotH = max((half)saturate(dot(normalWS, uHalf)), STOCKING_FRESNEL_EPS);
                    half uLit = saturate(ndotl * 0.5h + 0.5h) * (0.35h + 0.65h * band);
                    if (underActiveFabric == UNDER_FABRIC_KNIT)
                    {
                        half spec = pow(uNdotH, UNDER_KNIT_SPEC_POWER) * UNDER_KNIT_SPEC_STRENGTH * band;
                        half sheen = pow(uNdotV, STOCKING_SHEEN_POWER) * UNDER_KNIT_SHEEN * uLit;
                        color += mainLight.color * ((spec + sheen) * underSpecScale * uVis);
                    }
                    else if (underActiveFabric == UNDER_FABRIC_SATIN)
                    {
                        float3 uUpWS = normalize(TransformObjectToWorldDir(_StockingUp.xyz));
                        float3 uTangent = normalize(cross(uUpWS, normalWS) + 1e-5);
                        half th = abs((half)dot(uTangent, uHalf));
                        half aniso = pow(max(1.0h - th, STOCKING_FRESNEL_EPS), UNDER_SATIN_ANISO_POWER) * UNDER_SATIN_ANISO_STRENGTH * uLit;
                        half tight = pow(uNdotH, UNDER_SATIN_SPEC_POWER) * UNDER_SATIN_SPEC_STRENGTH * band;
                        half3 sheenTint = lerp(albedo.rgb, half3(1.0h, 1.0h, 1.0h), 0.55h);
                        color += mainLight.color * (sheenTint * aniso + tight) * underSpecScale * uVis;
                    }
                    else if (underActiveFabric == UNDER_FABRIC_NYLON)
                    {
                        half tight = pow(uNdotH, UNDER_NYLON_SPEC_POWER) * UNDER_NYLON_SPEC_STRENGTH * band;
                        half wide = pow(uNdotH, UNDER_NYLON_WIDE_POWER) * UNDER_NYLON_WIDE_STRENGTH * uLit;
                        half rim = pow(max(1.0h - uNdotV, STOCKING_FRESNEL_EPS), 3.0h) * UNDER_NYLON_RIM * uLit;
                        color += mainLight.color * ((tight + wide) * underSpecScale + albedo.rgb * rim) * uVis;
                    }
                    else if (underActiveFabric == UNDER_FABRIC_TULLE || underActiveFabric == UNDER_FABRIC_LACE)
                    {
                        half sheen = pow(max(1.0h - uNdotV, STOCKING_FRESNEL_EPS), 2.5h) * UNDER_TULLE_SHEEN * uLit;
                        color += mainLight.color * (sheen * uVis);
                    }
                }

                if (hairShine)
                {
                    // Idealised strand: world up laid on the surface, as if every lock ran from the crown down.
                    // The real card directions zigzag from card to card and broke the ring into streaks.
                    // shortcut: assumes an upright head, fine while nobody lies down or hangs upside down.
                    float3 strand = float3(0.0, 1.0, 0.0) - normalWS * normalWS.y;
                    strand = normalize(strand + float3(0.0, 0.0, 1e-4));

                    // Kajiya-Kay angel ring: a clean band, only slightly nudged per lock
                    half n1 = StrandNoise(input.uv.x);
                    half n2 = StrandNoise(input.uv.x * 2.7 + 17.0);
                    float3 shifted = normalize(strand + normalWS * (_ShineShift + (n1 - 0.5h) * _ShineJitter));
                    float3 viewWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                    float3 halfWS = normalize(mainLight.direction + viewWS);
                    half th = dot(shifted, halfWS);
                    half ring = pow(saturate(sqrt(1.0h - th * th)), _ShineExponent);
                    ring = smoothstep(0.35h, 0.55h, ring) * lerp(1.0h, n2, _StrandBreak) * band * input.shineBindN.x;
                    color += mainLight.color * lerp(albedo.rgb, half3(1.0h, 1.0h, 1.0h), 0.7h) * ring * _ShineStrength;

                    half rim = pow(1.0h - saturate(dot(normalWS, viewWS)), 4.0h) * _RimStrength;
                    color += mainLight.color * albedo.rgb * rim * (0.35h + 0.65h * band);
                }

                if (_HoodShade.w > 0.001)
                {
                    float hoodX = dot(input.bindPos, _HoodSide.xyz) + _HoodSide.w;
                    float hoodZ = dot(input.bindPos, _HoodUp.xyz) + _HoodUp.w + _HoodShade.z * hoodX * hoodX;
                    color = lerp(color, HOOD_SHADE_COLOR, (half)(smoothstep(_HoodShade.x, _HoodShade.y, hoodZ) * _HoodShade.w));
                }
                color = MixFog(color, ComputeFogFactor(TransformWorldToHClip(input.positionWS).z));
                return half4(color, albedo.a);
            }
            ENDHLSL
        }

        Pass
        {
            // High skin only: inverted hull a constant 1.5 px wide, darkened skin colour, fading out with distance.
            Name "SkinOutline"
            Tags { "LightMode" = "SRPDefaultUnlit" }

            Cull Front
            ZWrite On

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex OutlineVert
            #pragma fragment OutlineFrag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                float4 paint : TEXCOORD3; // zone and positions, as in ForwardLit
                float3 bindPos : TEXCOORD4;
                float4 stretch : TEXCOORD5;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 paintT : TEXCOORD1; // torso, arm and leg positions
                nointerpolation float paintZone : TEXCOORD2;
                float3 bindPos : TEXCOORD3;
                float isRing : TEXCOORD4;
                float fogFactor : TEXCOORD5;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings OutlineVert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.paintT = input.paint.yzw;
                output.paintZone = input.paint.x;
                output.bindPos = input.bindPos;
                output.isRing = _SkinPart > 0.5h ? input.stretch.w : 0.0; // meshes without UV5 (hair) read w = 1
                output.fogFactor = 0.0;

                float3 posOS = ApplyStockingDisplace(input.positionOS.xyz, input.normalOS, input.paint, input.bindPos);
                float3 positionWS = TransformObjectToWorld(posOS);
                float fade = saturate((SKIN_OUTLINE_FADE_END - distance(positionWS, _WorldSpaceCameraPos))
                    / (SKIN_OUTLINE_FADE_END - SKIN_OUTLINE_FADE_START));
                if (_SkinPart < 0.5h || SkinQualityLevel() < 2 || fade <= 0.0)
                {
                    output.positionCS = float4(0.0, 0.0, 0.0, 1.0); // every vertex on one point: nothing is drawn
                    return output;
                }
                float4 positionCS = TransformWorldToHClip(positionWS);
                float3 normalCS = mul((float3x3)UNITY_MATRIX_VP, TransformObjectToWorldNormal(input.normalOS));
                float2 dir = normalize(normalCS.xy + float2(1e-5, 1e-5));
                // no outline on the hands: between the fingers it reads as dark fuzz
                if (round(input.paint.x) == 2.0 && input.paint.z > 1.0)
                    fade = 0.0;
                positionCS.xy += dir * (SKIN_OUTLINE_PX * fade * 2.0 / _ScreenParams.xy) * positionCS.w;
                output.positionCS = positionCS;
                output.fogFactor = ComputeFogFactor(positionCS.z);
                return output;
            }

            half4 OutlineFrag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                clip(CoveredSkin(input.bindPos) ? -1.0 : 1.0);
                bool isRing = input.isRing > 0.5;
                if (isRing && input.isRing < STOCKING_PART_PLATE - 0.5 && !StockingRingOn(input.bindPos.x))
                    clip(-1.0);
                if (StockingSideAt(input.bindPos.x).color.a > 0.5h && isRing && input.isRing < 1.5 && StockingIsLace((int)round(StockingSideAt(input.bindPos.x).bandStyle)))
                {
                    float2 legUV = StockingLegUV(input.bindPos, input.paintT.z);
                    half laceMask = StockingLaceMask(legUV, (int)round(StockingSideAt(input.bindPos.x).bandStyle));
                    clip(laceMask - STOCKING_LACE_CUTOFF);
                }
                half3 skinColor = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb * _Tint.rgb;
                if (StockingSideAt(input.bindPos.x).color.a > 0.5h && (isRing || ((int)round(input.paintZone) == 3 && input.paintT.z < StockingSideAt(input.bindPos.x).top)))
                    skinColor = lerp(skinColor, StockingSideAt(input.bindPos.x).color.rgb, isRing ? 1.0h : StockingSideAt(input.bindPos.x).sheer);
                // Painted cloth, underwear and gloves take their own colour: in skin colour the line read as a bright halo round dark cloth.
                int zone = (int)round(input.paintZone);
                if (_PaintOn > 0.5h && !isRing)
                {
                    half4 c = half4(0.0h, 0.0h, 0.0h, 0.0h);
                    if (zone == 1) c = input.paintT.x < _Waist ? _PantsColor : input.paintT.x < _Neckline ? _ShirtColor : c;
                    else if (zone == 2) c = _CuffColor.a > 0.5h && input.paintT.y > _CuffFrom ? _CuffColor : input.paintT.y < _SleeveTo ? _SleeveColor : c;
                    else if (zone == 3) c = input.paintT.z < _BootTop ? _BootColor : _PantsColor;
                    skinColor = lerp(skinColor, c.rgb, step(0.5h, c.a));
                }
                if (_UnderOn > 0.5h && !isRing && (zone == 1 || zone == 3))
                {
                    float h = dot(input.bindPos, _StockingUp.xyz) - _UnderMetrics0.x;
                    float f = dot(input.bindPos, _StockingForward.xyz) - _UnderMetrics0.y;
                    float bottomD = -10.0, topD = -10.0;
                    float2 sdf = UnderShapeSdf(abs(dot(input.bindPos, cross(_StockingUp.xyz, _StockingForward.xyz))), h, f, smoothstep(-UNDER_BACK_SPAN, UNDER_BACK_SPAN, -f), bottomD, topD);
                    if ((zone == 3 ? bottomD : sdf.x) > 0.0) skinColor = _UnderColor.rgb;
                }
                if (zone == 2 && !isRing)
                {
                    ArmWear aw = ArmWearAt(input.bindPos.x);
                    float along = dot(input.bindPos - aw.axis.xyz, aw.dir) / max(aw.axis.w, 1e-4);
                    if (aw.color.a > 0.5h && along > aw.shape.x && along < aw.shape.y) skinColor = lerp(skinColor, aw.color.rgb, aw.fabric.y);
                }
                return half4(MixFog(skinColor * SKIN_OUTLINE_DARKEN, input.fogFactor), 1.0h);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }

            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                float4 paint : TEXCOORD3;
                float3 bindPos : TEXCOORD4;
                float4 stretch : TEXCOORD5;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 bindPos : TEXCOORD1;
                float2 legRing : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings ShadowVert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                float3 posOS = ApplyStockingDisplace(input.positionOS.xyz, input.normalOS, input.paint, input.bindPos);
                float3 positionWS = TransformObjectToWorld(posOS);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);

            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 lightDirectionWS = normalize(_LightPosition - positionWS);
            #else
                float3 lightDirectionWS = _LightDirection;
            #endif

                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirectionWS));
                output.positionCS = ApplyShadowClamping(positionCS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.bindPos = input.bindPos;
                output.legRing = float2(input.paint.w, _SkinPart > 0.5h ? input.stretch.w : 0.0); // meshes without UV5 (hair) read w = 1
                return output;
            }

            half4 ShadowFrag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                ClipCutouts(input.uv, input.bindPos, input.legRing);
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }

            ZWrite On
            ColorMask R
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                float4 paint : TEXCOORD3;
                float3 bindPos : TEXCOORD4;
                float4 stretch : TEXCOORD5;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 bindPos : TEXCOORD1;
                float2 legRing : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings DepthVert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                float3 posOS = ApplyStockingDisplace(input.positionOS.xyz, input.normalOS, input.paint, input.bindPos);
                output.positionCS = TransformObjectToHClip(posOS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.bindPos = input.bindPos;
                output.legRing = float2(input.paint.w, _SkinPart > 0.5h ? input.stretch.w : 0.0); // meshes without UV5 (hair) read w = 1
                return output;
            }

            half DepthFrag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                ClipCutouts(input.uv, input.bindPos, input.legRing);
                return input.positionCS.z;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }

            ZWrite On
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex DepthNormalsVert
            #pragma fragment DepthNormalsFrag
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                float4 paint : TEXCOORD3;
                float3 bindPos : TEXCOORD4;
                float4 stretch : TEXCOORD5;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 bindPos : TEXCOORD1;
                float2 legRing : TEXCOORD2;
                float3 normalWS : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings DepthNormalsVert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                float3 posOS = ApplyStockingDisplace(input.positionOS.xyz, input.normalOS, input.paint, input.bindPos);
                output.positionCS = TransformObjectToHClip(posOS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.bindPos = input.bindPos;
                output.legRing = float2(input.paint.w, _SkinPart > 0.5h ? input.stretch.w : 0.0); // meshes without UV5 (hair) read w = 1
                return output;
            }

            // Forward+ renderer: plain world normals, no octahedral packing (that is only for the deferred G-buffer).
            half4 DepthNormalsFrag(Varyings input, bool isFront : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                ClipCutouts(input.uv, input.bindPos, input.legRing);
                float3 n = normalize(input.normalWS);
                return half4(isFront ? n : -n, 0.0h); // hair cards and capes seen from behind
            }
            ENDHLSL
        }
    }
}
