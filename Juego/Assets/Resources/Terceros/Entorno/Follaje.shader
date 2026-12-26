// Plants of the outdoor errand zones (Game/Greenery.cs): leaf cards cut by alpha and drawn on both faces, bark, grass
// tufts and far billboards, all drawn with GPU instancing. No keywords of its own: every option is a number, so a build
// needs no extra variants (the instancing variant is kept by Resources/Terceros/Entorno/follaje.mat).
//  * each instance takes a tint between _BaseColor and _TintB and a wind phase from where it stands;
//  * _SphereNormals rounds the shading of a crown made of flat cards (normals point away from _SphereCentre);
//  * _Sway bends the plant from the foot up, _Flutter shakes the leaves;
//  * _FadeEnd > 0 shrinks the plant to nothing between _FadeStart and _FadeEnd metres from the camera (grass cover).
Shader "Gremio/Follaje"
{
    Properties
    {
        _BaseMap ("Colour (alpha cuts)", 2D) = "white" {}
        _BaseColor ("Tint A", Color) = (1, 1, 1, 1)
        _TintB ("Tint B", Color) = (1, 1, 1, 1)
        _Cutoff ("Alpha cut", Range(0, 1)) = 0.35
        _BumpMap ("Normal map", 2D) = "bump" {}
        _BumpScale ("Normal strength (0 off)", Float) = 0
        _Translucency ("Light through the leaf", Range(0, 1)) = 0.35
        _Occlusion ("Dark towards the foot", Range(0, 1)) = 0
        _SphereNormals ("Round shading", Range(0, 1)) = 0
        _SphereCentre ("Round shading centre height", Float) = 3
        _Sway ("Sway metres at the top", Float) = 0
        _SwaySpeed ("Sway speed", Float) = 1.2
        _SwayHeight ("Plant height", Float) = 1
        _Flutter ("Leaf flutter metres", Float) = 0
        _FadeStart ("Fade start metres", Float) = 0
        _FadeEnd ("Fade end metres (0 off)", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "TransparentCutout" "Queue" = "AlphaTest" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);
        TEXTURE2D(_BumpMap);
        SAMPLER(sampler_BumpMap);

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half4 _TintB;
            half _Cutoff;
            half _BumpScale;
            half _Translucency;
            half _Occlusion;
            half _SphereNormals;
            float _SphereCentre;
            float _Sway;
            float _SwaySpeed;
            float _SwayHeight;
            float _Flutter;
            float _FadeStart;
            float _FadeEnd;
            float _Cull;
        CBUFFER_END

        float3 InstancePivotWS()
        {
            float4x4 m = GetObjectToWorldMatrix();
            return float3(m._m03, m._m13, m._m23);
        }

        float PivotHash(float3 pivotWS)
        {
            return frac(sin(dot(pivotWS.xz, float2(12.9898, 78.233))) * 43758.5453);
        }

        // Object position to world, with the distance fade and the wind.
        float3 PlantPositionWS(float3 positionOS)
        {
            float3 pivotWS = InstancePivotWS();
            if (_FadeEnd > 0.0)
            {
                float d = distance(pivotWS, _WorldSpaceCameraPos);
                positionOS *= saturate((_FadeEnd - d) / max(_FadeEnd - _FadeStart, 0.01));
            }
            float3 positionWS = TransformObjectToWorld(positionOS);
            float h = saturate(positionOS.y / max(_SwayHeight, 0.01));
            float t = _Time.y * _SwaySpeed + PivotHash(pivotWS) * 6.2831853;
            positionWS.xz += float2(sin(t), cos(t * 0.83 + 1.7)) * (_Sway * h * h);
            positionWS.xz += sin(t * 3.1 + dot(positionOS, float3(3.7, 2.9, 4.3))) * (_Flutter * h);
            return positionWS;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex ForwardVert
            #pragma fragment ForwardFrag

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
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
                half4 tintAndShade : TEXCOORD3; // rgb instance tint, a darkening towards the foot
                half fogFactor : TEXCOORD4;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings ForwardVert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                float3 positionWS = PlantPositionWS(input.positionOS.xyz);
                output.positionWS = positionWS;
                output.positionCS = TransformWorldToHClip(positionWS);
                float3 roundOS = normalize(input.positionOS.xyz - float3(0.0, _SphereCentre, 0.0) + float3(0.0, 1e-4, 0.0));
                output.normalWS = TransformObjectToWorldNormal(lerp(input.normalOS, roundOS, _SphereNormals));
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                half3 tint = lerp(_BaseColor.rgb, _TintB.rgb, (half)PivotHash(InstancePivotWS()));
                half foot = (half)saturate(input.positionOS.y / max(_SwayHeight, 0.01));
                output.tintAndShade = half4(tint, lerp(1.0h - _Occlusion, 1.0h, foot));
                output.fogFactor = (half)ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half3 ExtraLights(float3 positionWS, float4 positionCS, half3 normalWS)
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
                    Light extra = GetAdditionalLight(lightIndex, positionWS);
                    sum += extra.color * (extra.distanceAttenuation * (0.25h + 0.75h * saturate(dot(normalWS, extra.direction))));
                }
            #endif
                LIGHT_LOOP_BEGIN(pixelLightCount)
                    Light extra = GetAdditionalLight(lightIndex, positionWS);
                    sum += extra.color * (extra.distanceAttenuation * (0.25h + 0.75h * saturate(dot(normalWS, extra.direction))));
                LIGHT_LOOP_END
            #endif
                return sum;
            }

            half4 ForwardFrag(Varyings input, bool isFront : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                clip(tex.a - _Cutoff);

                float3 normalWS = normalize(input.normalWS);
                if (!isFront && _SphereNormals < 0.5h) normalWS = -normalWS;
                if (_BumpScale > 0.001h)
                {
                    // Tangent frame from screen derivatives: the plant meshes carry no tangents.
                    half3 normalTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, input.uv), _BumpScale);
                    float3 dp1 = ddx(input.positionWS), dp2 = ddy(input.positionWS);
                    float2 duv1 = ddx(input.uv), duv2 = ddy(input.uv);
                    float3 dp2perp = cross(dp2, normalWS), dp1perp = cross(normalWS, dp1);
                    float3 tangent = dp2perp * duv1.x + dp1perp * duv2.x;
                    float3 bitangent = dp2perp * duv1.y + dp1perp * duv2.y;
                    float invMax = rsqrt(max(dot(tangent, tangent), dot(bitangent, bitangent)) + 1e-12);
                    normalWS = normalize(tangent * (invMax * normalTS.x) + bitangent * (invMax * normalTS.y) + normalWS * normalTS.z);
                }

            #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                float4 shadowCoord = float4(GetNormalizedScreenSpaceUV(input.positionCS), 0.0, 1.0);
            #else
                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
            #endif
                Light mainLight = GetMainLight(shadowCoord);
                half3 viewDirWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                half ndotl = (half)dot(normalWS, mainLight.direction);
                half backLit = pow(saturate(dot(viewDirWS, -mainLight.direction)), 3.0h);
                half sss = (_Translucency * 0.6h * saturate(-ndotl)) + (_Translucency * 0.85h * backLit);
                half3 sssTint = half3(1.08h, 1.02h, 0.78h) * sss;
                half3 light = mainLight.color * ((saturate(ndotl) + sssTint) * mainLight.shadowAttenuation * mainLight.distanceAttenuation);
                light += SampleSH((half3)normalWS);
                light += ExtraLights(input.positionWS, input.positionCS, (half3)normalWS);

                half3 color = tex.rgb * input.tintAndShade.rgb * input.tintAndShade.a * light;
                color = MixFog(color, input.fogFactor);
                return half4(color, 1.0h);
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
            #pragma target 3.0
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
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings ShadowVert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                float3 positionWS = PlantPositionWS(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 lightDirectionWS = normalize(_LightPosition - positionWS);
            #else
                float3 lightDirectionWS = _LightDirection;
            #endif
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirectionWS));
                output.positionCS = ApplyShadowClamping(positionCS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return output;
            }

            half4 ShadowFrag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).a - _Cutoff);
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
            #pragma target 3.0
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings DepthVert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                output.positionCS = TransformWorldToHClip(PlantPositionWS(input.positionOS.xyz));
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return output;
            }

            half DepthFrag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).a - _Cutoff);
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
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex NormalsVert
            #pragma fragment NormalsFrag
            #pragma multi_compile_instancing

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
                float2 uv : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings NormalsVert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                output.positionCS = TransformWorldToHClip(PlantPositionWS(input.positionOS.xyz));
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                float3 roundOS = normalize(input.positionOS.xyz - float3(0.0, _SphereCentre, 0.0) + float3(0.0, 1e-4, 0.0));
                output.normalWS = TransformObjectToWorldNormal(lerp(input.normalOS, roundOS, _SphereNormals));
                return output;
            }

            half4 NormalsFrag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).a - _Cutoff);
                return half4(normalize(input.normalWS), 0.0);
            }
            ENDHLSL
        }
    }
}
