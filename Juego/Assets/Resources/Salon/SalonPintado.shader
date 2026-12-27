// The guild hall's 2K URP Lit materials, lit the way AnimeToon lights the characters (house look "realista estilizado", approved 2026-12-27).
// HallLook makes the materials. No material keywords: a build needs no variant material for it.
Shader "Gremio/SalonPintado"
{
    Properties
    {
        [MainTexture] _BaseMap ("Base", 2D) = "white" {}
        [MainColor] _BaseColor ("Colour", Color) = (1, 1, 1, 1)
        [NoScaleOffset] _BumpMap ("Normal", 2D) = "bump" {}
        _BumpScale ("Normal Scale", Float) = 1
        [NoScaleOffset] _MetallicGlossMap ("Metallic (red)", 2D) = "white" {}
        _Metallic ("Metallic", Float) = 0
        _Cutoff ("Cutoff (0 = off)", Float) = 0
        [HDR] _EmissionColor ("Emission", Color) = (0, 0, 0, 1)
        [NoScaleOffset] _EmissionMap ("Emission Map", 2D) = "white" {}
        _Cull ("Cull", Float) = 2
        _Tone ("Vertex Colour (0 = off)", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        Cull [_Cull]

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
        TEXTURE2D(_MetallicGlossMap);
        TEXTURE2D(_EmissionMap);
        // The same block in every pass, or the SRP batcher drops the whole hall.
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST, _BaseMap_TexelSize;
            half4 _BaseColor, _EmissionColor;
            half _BumpScale, _Metallic, _Cutoff, _Cull, _Tone;
        CBUFFER_END

        struct A { float4 p : POSITION; float3 n : NORMAL; float4 t : TANGENT; float2 uv : TEXCOORD0; half4 c : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct D { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; float3 n : TEXCOORD1; };

        void Cut(float2 uv)
        {
            if (_Cutoff > 0) clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).a * _BaseColor.a - _Cutoff);
        }
        D DepthVert(A i)
        {
            D o;
            UNITY_SETUP_INSTANCE_ID(i);
            o.cs = TransformObjectToHClip(i.p.xyz);
            o.uv = TRANSFORM_TEX(i.uv, _BaseMap);
            o.n = TransformObjectToWorldNormal(i.n);
            return o;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_instancing
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            #define SHADE_COLOR half3(0.167h, 0.153h, 0.17h) // of the sun, left in the shade
            #define SHADE_SOFTNESS 0.22h
            #define BRUSH_TEXELS 5.0  // stroke radius on a 2K map
            #define BRUSH_FAR 1.5     // texels in one screen pixel from which the mipmaps have already smoothed the grain
            #define FLATTEN 0.4h      // how far a point is pulled to the colour around it
            #define SATURATION 0.78h
            #define RELIEF 0.55h
            #define LAMP_MOST 1.8h    // what one lamp gives at most: the beams beside the hall's light burned out
            #define MAX_FEET 24

            float4 _HallFeet[MAX_FEET]; // floor x and z of each person, and where the shadow ends from there
            float4 _HallFeetLook;       // how many, radius in metres, strength

            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; float3 ws : TEXCOORD1; float3 n : TEXCOORD2; float4 t : TEXCOORD3; half fog : TEXCOORD4; half3 tone : TEXCOORD5; };

            V Vert(A i)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(i);
                o.ws = TransformObjectToWorld(i.p.xyz);
                o.cs = TransformWorldToHClip(o.ws);
                o.n = TransformObjectToWorldNormal(i.n);
                o.t = float4(TransformObjectToWorldDir(i.t.xyz), i.t.w * GetOddNegativeScale());
                o.uv = TRANSFORM_TEX(i.uv, _BaseMap);
                o.fog = ComputeFogFactor(o.cs.z);
                o.tone = _Tone > 0 ? SRGBToLinear(i.c.rgb) : 1; // wear and variety, stored as sRGB
                return o;
            }

            // Each point takes, out of the four corners around it, the one closest to its own colour: photo grain goes, edges stay.
            half3 Painted(float2 uv)
            {
                float2 dx = ddx(uv), dy = ddy(uv);
                half3 own = SAMPLE_TEXTURE2D_GRAD(_BaseMap, sampler_BaseMap, uv, dx, dy).rgb;
                half3 best = own;
                float2 texels = max(abs(dx), abs(dy)) * _BaseMap_TexelSize.zw;
                [branch] if (max(texels.x, texels.y) < BRUSH_FAR)
                {
                float2 s = _BaseMap_TexelSize.xy * BRUSH_TEXELS * 0.5;
                float2 wx = dx + float2(s.x * 1.2, 0), wy = dy + float2(0, s.y * 1.2);
                half least = 1e3;
                [unroll] for (int q = 0; q < 4; q++)
                {
                    half3 c = SAMPLE_TEXTURE2D_GRAD(_BaseMap, sampler_BaseMap, uv + s * float2((q & 1) ? 1 : -1, (q & 2) ? 1 : -1), wx, wy).rgb;
                    half3 d = c - own; half away = dot(d, d);
                    if (away < least) { least = away; best = c; }
                }
                }
                half3 around = SAMPLE_TEXTURE2D_GRAD(_BaseMap, sampler_BaseMap, uv, dx + float2(_BaseMap_TexelSize.x * 60, 0), dy + float2(0, _BaseMap_TexelSize.y * 60)).rgb;
                return lerp(best, around, FLATTEN);
            }

            half3 Extra(Light l, float3 n)
            {
                return min(l.color * l.distanceAttenuation, LAMP_MOST) * (l.shadowAttenuation * smoothstep(-SHADE_SOFTNESS, SHADE_SOFTNESS * 2, dot(n, l.direction)));
            }

            // People on the floor: the touch of their feet at every graphics level, and a whole cast shadow where lamps cast none.
            half Feet(float3 ws, float3 n)
            {
                half dark = 0;
                if (ws.y < 0.25 && n.y > 0.6)
                {
                    int count = min((int)_HallFeetLook.x, MAX_FEET);
                    [loop] for (int i = 0; i < count; i++)
                    {
                        float2 p = ws.xz - _HallFeet[i].xy, a = _HallFeet[i].zw;
                        float along = saturate(dot(p, a) / max(dot(a, a), 1e-4));
                        half d = length(p - a * along) / _HallFeetLook.y;
                        dark = max(dark, (1 - smoothstep(0.25h, 1.0h, d)) * (1 - 0.6h * along));
                    }
                }
                return 1 - dark * _HallFeetLook.z;
            }

            half4 Frag(V i, bool front : SV_IsFrontFace) : SV_Target
            {
                Cut(i.uv);
                half3 albedo = Painted(i.uv) * _BaseColor.rgb * i.tone;
                half grey = dot(albedo, half3(0.299h, 0.587h, 0.114h));
                albedo = max(0, lerp(grey.xxx, albedo, SATURATION));

                float3 n = normalize(i.n) * (front ? 1 : -1);
                half feet = Feet(i.ws, n);
                half3 tn = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv), _BumpScale * RELIEF);
                if (dot(i.t.xyz, i.t.xyz) > 0.01) // a mesh without tangents keeps its plain normal
                    n = normalize(i.t.xyz * tn.x + cross(n, i.t.xyz) * i.t.w * tn.y + n * tn.z);
                float3 view = GetWorldSpaceNormalizeViewDir(i.ws);
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.ws));
                half band = smoothstep(-SHADE_SOFTNESS, SHADE_SOFTNESS, dot(n, sun.direction)) * sun.shadowAttenuation;
                AmbientOcclusionFactor ao = GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(i.cs));

                half3 extra = 0;
            #if defined(_ADDITIONAL_LIGHTS)
                InputData inputData = (InputData)0;
                inputData.positionWS = i.ws;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.cs);
                uint pixelLightCount = GetAdditionalLightsCount();
            #if USE_CLUSTER_LIGHT_LOOP
                [loop] for (uint lightIndex = 0; lightIndex < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); lightIndex++)
                {
                    CLUSTER_LIGHT_LOOP_SUBTRACTIVE_LIGHT_CHECK
                    extra += Extra(GetAdditionalLight(lightIndex, i.ws, half4(1, 1, 1, 1)), n);
                }
            #endif
                LIGHT_LOOP_BEGIN(pixelLightCount)
                    extra += Extra(GetAdditionalLight(lightIndex, i.ws, half4(1, 1, 1, 1)), n);
                LIGHT_LOOP_END
            #endif
                // Light pools low: the roof falls back and the eye goes to the people. Sunlit faces (outside) keep all of it.
                half3 shade = sun.color * SHADE_COLOR * (1 - band) + SampleSH(n) * ao.indirectAmbientOcclusion * ao.indirectAmbientOcclusion;
                half3 light = shade * lerp(1.0h, 0.55h, smoothstep(2.5, 8.0, i.ws.y)) + sun.color * band * ao.directAmbientOcclusion + extra * ao.directAmbientOcclusion;
                light *= feet;
                half3 colour = albedo * light;

                // Metal: a drawn band of shine and the room in it, tinted by the metal.
                half metal = _Metallic * SAMPLE_TEXTURE2D(_MetallicGlossMap, sampler_BaseMap, i.uv).r;
                if (metal > 0.3h)
                {
                    half up = saturate(dot(reflect(-view, n), float3(0, 1, 0)) * 0.5 + 0.5);
                    half shine = smoothstep(0.55h, 0.70h, up) * 0.45h + smoothstep(0.93h, 0.97h, up) * 0.8h;
                    colour = max(0, lerp(grey.xxx, albedo, 1.35h)) * min(light, 1.1h) * (0.32h + shine);
                }
                // The light edge the characters' skin and hair have.
                half edge = 1 - saturate(dot(n, view)); edge *= edge;
                colour += albedo * light * edge * edge * 0.18h;
                if (any(_EmissionColor.rgb > 0)) colour += SAMPLE_TEXTURE2D(_EmissionMap, sampler_BaseMap, i.uv).rgb * _EmissionColor.rgb;
                return half4(MixFog(colour, i.fog), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection, _LightPosition;
            D Vert(A i)
            {
                D o = DepthVert(i);
                UNITY_SETUP_INSTANCE_ID(i);
                float3 ws = TransformObjectToWorld(i.p.xyz);
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 dir = normalize(_LightPosition - ws);
            #else
                float3 dir = _LightDirection;
            #endif
                o.cs = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(ws, o.n, dir)));
                return o;
            }
            half4 Frag(D i) : SV_Target { Cut(i.uv); return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex DepthVert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            half Frag(D i) : SV_Target { Cut(i.uv); return i.cs.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex DepthVert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            half4 Frag(D i, bool front : SV_IsFrontFace) : SV_Target { Cut(i.uv); return half4(normalize(i.n) * (front ? 1 : -1), 0); }
            ENDHLSL
        }
    }
}
