Shader "Gremio/AnimeToon"
{
    Properties
    {
        [MainTexture] _BaseMap ("Base Map", 2D) = "white" {}
        [MainColor] _Tint ("Tint", Color) = (1, 1, 1, 1)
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

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _Tint;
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
        CBUFFER_END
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

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                float4 paint : TEXCOORD3; // zone (0 none, 1 torso, 2 arm, 3 leg), then the torso, arm and leg positions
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
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.paintT = input.paint.yzw;
                output.paintZone = input.paint.x;
                return output;
            }

            half4 ForwardFrag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);

                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                half4 albedo = tex * _Tint;
                if (_Cutoff > 0.001h)
                    clip(albedo.a - _Cutoff);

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
                        albedo.rgb = c.rgb;
                }

                float3 normalWS = normalize(input.normalWS);
                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                Light mainLight = GetMainLight(shadowCoord);

                half ndotl = dot(normalWS, mainLight.direction);
                half band = smoothstep(_ShadeThreshold - _ShadeSoftness, _ShadeThreshold + _ShadeSoftness, ndotl);
                band *= mainLight.shadowAttenuation;

                half3 toonLight = mainLight.color * lerp(_ShadeColor.rgb, half3(1.0h, 1.0h, 1.0h), band);
                half3 ambient = SampleSH(normalWS);
                half3 color = albedo.rgb * (toonLight + ambient);

                return half4(color, albedo.a);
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

                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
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
                if (_Cutoff > 0.001h)
                {
                    half alpha = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).a * _Tint.a;
                    clip(alpha - _Cutoff);
                }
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

                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return output;
            }

            half DepthFrag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                if (_Cutoff > 0.001h)
                {
                    half alpha = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).a * _Tint.a;
                    clip(alpha - _Cutoff);
                }
                return input.positionCS.z;
            }
            ENDHLSL
        }
    }
}
