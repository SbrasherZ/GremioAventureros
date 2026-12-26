// Streams and rivers of the outdoor errand zones (Game/ForestVisuals.cs, Game/RiverWater.cs). The mesh carries the
// river: uv0 is the current in metres per second, colour red the water's depth share, green the foam of a bank and blue
// the white water over a shallow bed. Two flow-mapped layers of ripples ride the current (each stretches for a cycle
// and fades into the other, so nothing smears), foam streaks drift with it, the colour goes from clear over the stones
// to dark green over the channel, and the sky and sun reflect on top. No depth texture and no keywords of its own.
Shader "Gremio/Agua"
{
    Properties
    {
        _BaseColor ("Shallow water colour (alpha: how solid looking straight down)", Color) = (0.32, 0.47, 0.40, 0.32)
        _DeepColor ("Deep water colour (alpha: how solid)", Color) = (0.05, 0.15, 0.17, 0.94)
        _HorizonColor ("Colour at grazing angles", Color) = (0.5, 0.65, 0.75, 1)
        _BumpMap ("Ripples", 2D) = "bump" {}
        _BumpScale ("Ripple strength", Float) = 0.8
        _Tiling ("Ripple repeats per metre", Float) = 0.45
        _Flow ("Drift of still water, metres per second (xy), second layer (zw)", Vector) = (0.05, 0.02, -0.03, 0.04)
        _FlowCycle ("Seconds one flow-mapped stretch lasts", Float) = 1.6
        _FoamTex ("Foam", 2D) = "black" {}
        _FoamTiling ("Foam repeats per metre", Float) = 0.9
        _FoamColor ("Foam colour (alpha: how solid)", Color) = (0.86, 0.9, 0.9, 0.9)
        _Smoothness ("Smoothness", Range(0, 1)) = 0.93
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
            TEXTURE2D(_FoamTex);
            SAMPLER(sampler_FoamTex);
            TEXTURE2D(_GremioPlanarReflTex);
            SAMPLER(sampler_GremioPlanarReflTex);
            half _GremioPlanarReflStrength;

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _DeepColor;
                half4 _HorizonColor;
                half4 _FoamColor;
                float4 _Flow;
                half _BumpScale;
                float _Tiling;
                float _FlowCycle;
                float _FoamTiling;
                half _Smoothness;
                half _Fresnel;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 flow : TEXCOORD0;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 flow : TEXCOORD1;
                half4 data : TEXCOORD2;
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
                output.flow = input.flow;
                output.data = input.color;
                output.fogFactor = (half)ComputeFogFactor(posInputs.positionCS.z);
                return output;
            }

            // Two copies of a texture pushed along the current, each restarting every cycle half a cycle apart; the
            // weights hide each restart under the other copy.
            half3 FlowNormal(float2 xz, float2 flow, float tiling, float2 jitter)
            {
                float t = _Time.y / max(_FlowCycle, 0.05);
                float p0 = frac(t), p1 = frac(t + 0.5);
                half w0 = 1.0h - abs(1.0h - 2.0h * (half)p0);
                float2 uv = xz * tiling;
                float2 shift = flow * _FlowCycle * tiling;
                half3 a = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uv - shift * p0 + jitter), _BumpScale);
                half3 b = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uv - shift * p1 + jitter + float2(0.5, 0.5)), _BumpScale);
                return a * w0 + b * (1.0h - w0);
            }

            half FlowFoam(float2 xz, float2 flow)
            {
                float t = _Time.y / max(_FlowCycle * 2.0, 0.05);
                float p0 = frac(t), p1 = frac(t + 0.5);
                half w0 = 1.0h - abs(1.0h - 2.0h * (half)p0);
                float2 uv = xz * _FoamTiling;
                float2 shift = flow * _FlowCycle * 2.0 * _FoamTiling;
                half a = SAMPLE_TEXTURE2D(_FoamTex, sampler_FoamTex, uv - shift * p0).r;
                half b = SAMPLE_TEXTURE2D(_FoamTex, sampler_FoamTex, uv - shift * p1 + float2(0.37, 0.61)).r;
                return a * w0 + b * (1.0h - w0);
            }

            half WaterCaustics(float2 xz, float2 flow, float t)
            {
                float2 p = xz * 1.15 - flow * t * 0.55;
                half w1 = sin(p.x * 3.1 + sin(p.y * 2.4 + t * 1.6)) * 0.5h + 0.5h;
                half w2 = sin(p.y * 3.7 + cos(p.x * 2.6 - t * 1.3)) * 0.5h + 0.5h;
                return pow(saturate(w1 * w2), 2.5h);
            }

            half4 ForwardFrag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                float2 xz = input.positionWS.xz;
                float2 flow = input.flow;
                half speed = (half)length(flow);
                half depth = input.data.r;

                // Ripples: two flowing scales plus a slow drift so still water is never a mirror.
                half3 n1 = FlowNormal(xz, flow, _Tiling, float2(0.0, 0.0));
                half3 n2 = FlowNormal(xz, flow * 1.15, _Tiling * 2.3, float2(0.21, 0.73));
                half3 n3 = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, xz * _Tiling * 0.6 + _Flow.xy * _Time.y), _BumpScale * 0.6h);
                half rough = 0.5h + saturate(speed * 0.6h) + input.data.b;   // faster and shallower: choppier
                float3 normalWS = normalize(float3((n1.x + n2.x * 0.6h) * rough + n3.x, 2.0, (n1.y + n2.y * 0.6h) * rough + n3.y));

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
                half deep = smoothstep(0.0h, 1.0h, depth);
                half4 body = lerp(_BaseColor, _DeepColor, deep);

                // Foam: the mask (bank + white water) decides how much of the foam picture survives.
                half mask = saturate(input.data.g * 0.85h + input.data.b);
                half foamPic = FlowFoam(xz, flow);
                half foam = smoothstep(1.0h - mask, 1.0h - mask + 0.18h, foamPic) * mask;
                foam *= saturate(0.35h + speed * 1.5h);                       // still water gathers little foam

                half caustics = WaterCaustics(xz, flow, _Time.y) * (1.0h - deep) * (1.0h - foam);
                SurfaceData surface = (SurfaceData)0;
                surface.albedo = lerp(lerp(body.rgb, _HorizonColor.rgb, fresnel * 0.85h), _FoamColor.rgb, foam);
                surface.smoothness = lerp(_Smoothness, 0.35h, foam);
                surface.emission = half3(0.45h, 0.72h, 0.70h) * (caustics * 0.28h);
                surface.occlusion = 1.0h;
                surface.alpha = saturate(max(lerp(body.a, 1.0h, fresnel), foam * _FoamColor.a));

                half4 color = UniversalFragmentPBR(inputData, surface);
                if (_GremioPlanarReflStrength > 0.001h)
                {
                    float2 reflUV = saturate(inputData.normalizedScreenSpaceUV + normalWS.xz * 0.035);
                    half3 reflCol = SAMPLE_TEXTURE2D(_GremioPlanarReflTex, sampler_GremioPlanarReflTex, reflUV).rgb;
                    half reflWeight = saturate(fresnel * _GremioPlanarReflStrength * (1.0h - foam));
                    color.rgb = lerp(color.rgb, reflCol, reflWeight);
                }
                color.rgb = MixFog(color.rgb, inputData.fogCoord);
                return half4(color.rgb, surface.alpha);
            }
            ENDHLSL
        }
    }
}
