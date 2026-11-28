// Streams and rivers of the outdoor errand zones (Game/ForestVisuals.cs): two layers of ripples scrolling over each
// other in world metres, the sky and the sun reflected on them, and a see-through body that turns opaque at grazing
// angles. The depth tint comes from the zone's rules: shallow and deep water are two materials with their own colours,
// over a river bed the ground mesh already sinks. No depth texture and no keywords of its own.
Shader "Gremio/Agua"
{
    Properties
    {
        _BaseColor ("Water colour (alpha: how solid looking straight down)", Color) = (0.2, 0.5, 0.6, 0.6)
        _HorizonColor ("Colour at grazing angles", Color) = (0.5, 0.65, 0.75, 1)
        _BumpMap ("Ripples", 2D) = "bump" {}
        _BumpScale ("Ripple strength", Float) = 0.5
        _Tiling ("Ripple repeats per metre", Float) = 0.35
        _Flow ("Flow metres per second (xy), second layer (zw)", Vector) = (0.25, 0.05, -0.12, 0.09)
        _Smoothness ("Smoothness", Range(0, 1)) = 0.92
        _Fresnel ("Fresnel power", Float) = 4
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex ForwardVert
            #pragma fragment ForwardFrag

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #define _SURFACE_TYPE_TRANSPARENT 1

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BumpMap);
            SAMPLER(sampler_BumpMap);

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _HorizonColor;
                float4 _Flow;
                half _BumpScale;
                float _Tiling;
                half _Smoothness;
                half _Fresnel;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half fogFactor : TEXCOORD1;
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
                output.fogFactor = (half)ComputeFogFactor(posInputs.positionCS.z);
                return output;
            }

            half4 ForwardFrag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                float2 xz = input.positionWS.xz * _Tiling;
                float2 scroll = _Time.y * _Tiling;
                half3 a = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, xz + _Flow.xy * scroll), _BumpScale);
                half3 b = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, xz * 1.7 + float2(0.37, 0.11) + _Flow.zw * scroll * 1.7), _BumpScale);
                float3 normalWS = normalize(float3(a.x + b.x, 2.0, a.y + b.y)); // the surface is level: tangent +X, bitangent +Z

                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.positionCS = input.positionCS;
                inputData.normalWS = normalWS;
                inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                inputData.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                inputData.fogCoord = InitializeInputDataFog(float4(input.positionWS, 1.0), input.fogFactor);
                inputData.bakedGI = SampleSH((half3)normalWS);
                inputData.shadowMask = half4(1.0h, 1.0h, 1.0h, 1.0h);

                half fresnel = pow(1.0h - saturate(dot(normalWS, inputData.viewDirectionWS)), _Fresnel);

                SurfaceData surface = (SurfaceData)0;
                surface.albedo = lerp(_BaseColor.rgb, _HorizonColor.rgb, fresnel);
                surface.smoothness = _Smoothness;
                surface.occlusion = 1.0h;
                surface.alpha = saturate(lerp(_BaseColor.a, 1.0h, fresnel));

                half4 color = UniversalFragmentPBR(inputData, surface);
                color.rgb = MixFog(color.rgb, inputData.fogCoord);
                return half4(color.rgb, surface.alpha);
            }
            ENDHLSL
        }
    }
}
