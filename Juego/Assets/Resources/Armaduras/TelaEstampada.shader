// Gremio/ClothTwoSided plus a thread print (DECISIONES 2026-12-08): a colourless motif mask (herramientas/estampados.py) tiled at
// _PrintRep per metre over UV0, which ArmourPrintUv lays out upright and in metres at import. Colour and motif come per piece
// from a MaterialPropertyBlock (HeavyArmour.DyePrints); _PrintColor alpha 0 shows the bare cloth.
Shader "Gremio/ClothPrint"
{
    Properties
    {
        [MainTexture] _BaseMap("Albedo", 2D) = "white" {}
        [MainColor] _BaseColor("Color", Color) = (1,1,1,1)
        _Cutoff("Alpha Cutoff", Range(0.0, 1.0)) = 0.5
        _Smoothness("Smoothness", Range(0.0, 1.0)) = 0.5
        _SmoothnessTextureChannel("Smoothness texture channel", Float) = 0
        _Metallic("Metallic", Range(0.0, 1.0)) = 0.0
        _MetallicGlossMap("Metallic", 2D) = "white" {}
        _SpecColor("Specular", Color) = (0.2, 0.2, 0.2)
        _SpecGlossMap("Specular", 2D) = "white" {}
        _BumpScale("Scale", Float) = 1.0
        [Normal] _BumpMap("Normal Map", 2D) = "bump" {}
        _Parallax("Scale", Float) = 0.005
        _OcclusionStrength("Strength", Range(0.0, 1.0)) = 1.0
        [HDR] _EmissionColor("Color", Color) = (0,0,0)
        _EmissionMap("Emission", 2D) = "white" {}
        _Surface("__surface", Float) = 0.0
        _Blend("__blend", Float) = 0.0
        _Cull("__cull", Float) = 0.0
        [HideInInspector] _AlphaClip("__clip", Float) = 0.0
        [HideInInspector] _SrcBlend("__src", Float) = 1.0
        [HideInInspector] _DstBlend("__dst", Float) = 0.0
        [HideInInspector] _ZWrite("__zw", Float) = 1.0
        _PrintMask("Print mask", 2D) = "black" {}
        _PrintColor("Print thread colour (alpha: strength)", Color) = (0,0,0,0)
        _PrintRep("Print tiles per metre", Float) = 4.0
        _PrintStrength("Print strength", Range(0, 1)) = 1.0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "UniversalMaterialType" = "Lit" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend[_SrcBlend][_DstBlend]
            ZWrite[_ZWrite]
            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex LitPassVertex
            #pragma fragment TwoSidedFragment
            #pragma shader_feature_local _NORMALMAP
            #pragma shader_feature_local_fragment _EMISSION
            #pragma shader_feature_local_fragment _METALLICSPECGLOSSMAP
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            #pragma shader_feature_local_fragment _SURFACE_TYPE_TRANSPARENT
            #pragma shader_feature_local_fragment _ALPHAPREMULTIPLY_ON
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ EVALUATE_SH_MIXED EVALUATE_SH_VERTEX
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile _ _LIGHT_LAYERS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #pragma multi_compile_instancing
            #pragma instancing_options renderinglayer
            // LitForwardPass calls InitializeStandardLitSurfaceData: Lit's own is renamed and wrapped with the print.
            #define InitializeStandardLitSurfaceData InitializeLitSurfaceUnprinted
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #undef InitializeStandardLitSurfaceData
            TEXTURE2D(_PrintMask); SAMPLER(sampler_PrintMask);
            half4 _PrintColor; // per renderer (MaterialPropertyBlock): outside UnityPerMaterial
            float _PrintRep, _PrintStrength;
            static const half ThreadSmoothness = 0.59h, ThreadMetallic = 0.35h; // gold-thread sheen (the probe's _ms 150 and 90)

            inline void InitializeStandardLitSurfaceData(float2 uv, out SurfaceData outSurfaceData)
            {
                InitializeLitSurfaceUnprinted(uv, outSurfaceData);
                float2 metres = uv / max(_BaseMap_ST.xy, 1e-4);   // uv arrives scaled by the weave's tiling
                half m = SAMPLE_TEXTURE2D(_PrintMask, sampler_PrintMask, metres * _PrintRep).r * _PrintColor.a * _PrintStrength;
                half weave = 0.8h + 0.4h * saturate(dot(outSurfaceData.albedo, half3(0.2126h, 0.7152h, 0.0722h)) * 3.0h); // the weave still shows under the thread
                outSurfaceData.albedo = lerp(outSurfaceData.albedo, _PrintColor.rgb * weave, m);
                outSurfaceData.smoothness = lerp(outSurfaceData.smoothness, ThreadSmoothness, m);
                outSurfaceData.metallic = lerp(outSurfaceData.metallic, ThreadMetallic, m);
            }
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"

            void TwoSidedFragment(Varyings input, bool front : SV_IsFrontFace, out half4 outColor : SV_Target0)
            {
                if (!front) input.normalWS = -input.normalWS;
                LitPassFragment(input, outColor);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
