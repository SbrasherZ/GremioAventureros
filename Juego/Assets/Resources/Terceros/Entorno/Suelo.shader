// Ground of the outdoor errand zones (Game/ForestVisuals.cs): four scanned surfaces laid out in world metres and mixed by
// a control map, tinted by the colour map the zone already painted from its rules (paths, furrows, ash, tall grass).
// _MainTex and _Control use the mesh UVs (one chunk, 0..1); the layers use world XZ. The scanned bases are grey packed
// sets (herramientas/pbr_edificios.py), so the colour comes from _MainTex. No keywords of its own.
Shader "Gremio/Suelo"
{
    Properties
    {
        _MainTex ("Zone colour map", 2D) = "white" {}
        _Control ("Layer weights (RGBA)", 2D) = "red" {}
        _Layer0 ("Layer R base", 2D) = "gray" {}
        _Layer1 ("Layer G base", 2D) = "gray" {}
        _Layer2 ("Layer B base", 2D) = "gray" {}
        _Layer3 ("Layer A base", 2D) = "gray" {}
        _Normal0 ("Layer R normal", 2D) = "bump" {}
        _Normal1 ("Layer G normal", 2D) = "bump" {}
        _Normal2 ("Layer B normal", 2D) = "bump" {}
        _Normal3 ("Layer A normal", 2D) = "bump" {}
        _Tiling ("Repeats per metre (R, G, B, A)", Vector) = (0.5, 0.33, 0.5, 0.5)
        _Smooth ("Smoothness (R, G, B, A)", Vector) = (0.08, 0.08, 0.06, 0.35)
        _MacroGain ("Colour map gain", Float) = 1.6
        _NormalStrength ("Normal strength", Float) = 1
        _Sharpness ("Blend sharpness", Float) = 1.5
        _HeightBlend ("Bright texels of a layer win its border", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        TEXTURE2D(_MainTex);
        SAMPLER(sampler_MainTex);
        TEXTURE2D(_Control);
        TEXTURE2D(_Layer0);
        SAMPLER(sampler_Layer0);
        TEXTURE2D(_Layer1);
        TEXTURE2D(_Layer2);
        TEXTURE2D(_Layer3);
        TEXTURE2D(_Normal0);
        SAMPLER(sampler_Normal0);
        TEXTURE2D(_Normal1);
        TEXTURE2D(_Normal2);
        TEXTURE2D(_Normal3);

        CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST;
            float4 _Tiling;
            half4 _Smooth;
            half _MacroGain;
            half _NormalStrength;
            half _Sharpness;
            half _HeightBlend;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex ForwardVert
            #pragma fragment ForwardFrag

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                half fogFactor : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings ForwardVert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = posInputs.positionCS;
                output.positionWS = posInputs.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = TRANSFORM_TEX(input.uv, _MainTex);
                output.fogFactor = (half)ComputeFogFactor(posInputs.positionCS.z);
                return output;
            }

            half2 GroundHash(half2 p)
            {
                return frac(sin(float2(dot(p, float2(127.1, 311.7)), dot(p, float2(269.5, 183.3)))) * 43758.5453);
            }

            half GroundNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                half a = GroundHash(i).x;
                half b = GroundHash(i + float2(1.0, 0.0)).x;
                half c = GroundHash(i + float2(0.0, 1.0)).x;
                half d = GroundHash(i + float2(1.0, 1.0)).x;
                return lerp(lerp(a, b, (half)u.x), lerp(c, d, (half)u.x), (half)u.y);
            }

            half4 ForwardFrag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                half3 macro = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv).rgb;
                half4 w = SAMPLE_TEXTURE2D(_Control, sampler_MainTex, input.uv);
                w = pow(max(w, 1e-4h), _Sharpness);

                float2 xz = input.positionWS.xz;
                half3 base0 = SAMPLE_TEXTURE2D(_Layer0, sampler_Layer0, xz * _Tiling.x).rgb;
                half3 base1 = SAMPLE_TEXTURE2D(_Layer1, sampler_Layer0, xz * _Tiling.y).rgb;
                half3 base2 = SAMPLE_TEXTURE2D(_Layer2, sampler_Layer0, xz * _Tiling.z).rgb;
                half3 base3 = SAMPLE_TEXTURE2D(_Layer3, sampler_Layer0, xz * _Tiling.w).rgb;
                w *= pow(max(half4(base0.g, base1.g, base2.g, base3.g), 0.02h), _HeightBlend); // 0: all ones
                w = max(w, 1e-6h);
                w /= (w.r + w.g + w.b + w.a);
                half3 base = base0 * w.r + base1 * w.g + base2 * w.b + base3 * w.a;
                half3 normalTS = UnpackNormal(SAMPLE_TEXTURE2D(_Normal0, sampler_Normal0, xz * _Tiling.x)) * w.r
                               + UnpackNormal(SAMPLE_TEXTURE2D(_Normal1, sampler_Normal0, xz * _Tiling.y)) * w.g
                               + UnpackNormal(SAMPLE_TEXTURE2D(_Normal2, sampler_Normal0, xz * _Tiling.z)) * w.b
                               + UnpackNormal(SAMPLE_TEXTURE2D(_Normal3, sampler_Normal0, xz * _Tiling.w)) * w.a;

                // The layers lie on the world's XZ plane: their tangent is +X and their bitangent +Z.
                float3 normalWS = normalize(normalize(input.normalWS) + float3(normalTS.x, 0.0, normalTS.y) * _NormalStrength);

                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.positionCS = input.positionCS;
                inputData.normalWS = normalWS;
                inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
            #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                inputData.shadowCoord = float4(inputData.normalizedScreenSpaceUV, 0.0, 1.0);
            #else
                inputData.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
            #endif
                inputData.fogCoord = InitializeInputDataFog(float4(input.positionWS, 1.0), input.fogFactor);
                inputData.bakedGI = SampleSH((half3)normalWS);
                inputData.shadowMask = half4(1.0h, 1.0h, 1.0h, 1.0h);

                half nMacro = GroundNoise(xz * 0.14) * 0.65h + GroundNoise(xz * 0.42) * 0.35h;
                SurfaceData surface = (SurfaceData)0;
                surface.albedo = saturate(base * macro * _MacroGain * lerp(0.93h, 1.07h, nMacro));
                surface.smoothness = saturate(dot(w, _Smooth) + (nMacro - 0.5h) * 0.08h);
                surface.occlusion = 1.0h;
                surface.alpha = 1.0h;

                half4 color = UniversalFragmentPBR(inputData, surface);
                color.rgb = MixFog(color.rgb, inputData.fogCoord);
                return half4(color.rgb, 1.0h);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }

            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings DepthVert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                return output;
            }

            half DepthFrag(Varyings input) : SV_Target
            {
                return input.positionCS.z;
            }
            ENDHLSL
        }

        // The PC renderer's ambient occlusion reads depth and normals from this pass.
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }

            ZWrite On

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex NormalsVert
            #pragma fragment NormalsFrag
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
            };

            Varyings NormalsVert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }

            half4 NormalsFrag(Varyings input) : SV_Target
            {
                return half4(normalize(input.normalWS), 0.0);
            }
            ENDHLSL
        }
    }
}
