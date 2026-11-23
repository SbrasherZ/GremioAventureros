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
        [Header(Hair shine on Medium and High)]
        _HairShine ("Hair Shine (hair materials only)", Float) = 0.0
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
            half _HairShine;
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
        CBUFFER_END

        // Global, set by GraphicsApplier: 1 on Low (or with the option off), 0 (never set) keeps the shine.
        half _GremioHairShineOff;
        // Global, set by GraphicsApplier to the skin level minus 2 (Low -2, Medium -1, High 0), so never set means High.
        half _GremioSkinQuality;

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

        int SkinQualityLevel() { return (int)round(2.0h + _GremioSkinQuality); }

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

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                float4 paint : TEXCOORD3; // zone (0 none, 1 torso, 2 arm, 3 leg), then the torso, arm and leg positions
                float3 bindPos : TEXCOORD4; // bind-pose position (HumanBody), anchors the skin noise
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
                half shineMask : TEXCOORD6;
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

                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = posInputs.positionCS;
                output.positionWS = posInputs.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.paintT = input.paint.yzw;
                output.paintZone = input.paint.x;
                output.shineMask = _ShineMask > 0.5h ? input.color.r : 1.0h;
                output.bindPos = input.bindPos;
                return output;
            }

            half Gauss(float x) { return exp(-x * x); }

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

            // Torches, lamps and extra directional lights, toon-banded; before, only the main light reached the skin.
            half3 SkinExtraLights(float3 positionWS, float3 normalWS, float4 positionCS, half softness)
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

                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                half4 albedo = tex * _Tint;
                if (_Cutoff > 0.001h)
                    clip(albedo.a - _Cutoff);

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

                int skinLevel = SkinQualityLevel();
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
                    albedo.rgb *= 1.0h + half3(0.0h, -SKIN_MOTTLE_GREEN, -SKIN_MOTTLE_BLUE) * mottle;
                    albedo.rgb *= lerp(half3(1.0h, 1.0h, 1.0h), SKIN_BLUSH_COLOR,
                        saturate(SkinBlush(input.paintZone, input.paintT, input.uv)));
                    if (skinHigh && _SkinPart > 1.5h && _Freckles > 0.0h)
                    {
                        half spot = step(0.86h, SkinNoise(input.bindPos * SKIN_FRECKLE_FREQ))
                                  * SkinNoise(input.bindPos * SKIN_MOTTLE_FREQ * 4.0 + 37.0);
                        albedo.rgb *= 1.0h - SKIN_FRECKLE_DARKEN * _Freckles * closeUp * spot * half3(0.2h, 0.6h, 0.8h);
                    }
                }

                float3 normalWS = normalize(input.normalWS);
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
                    if (skinHigh)
                    {
                        softness = max(softness, SKIN_SOFTNESS_HIGH);
                        if (closeUp > 0.0h && !painted && _SkinPart < 1.5h) // body only: on the flat anime face they read as a rash
                        {
                            // pores: bump from screen-space derivatives of a fine noise (Mikkelsen surface gradient)
                            float h = SkinNoise(input.bindPos * SKIN_PORE_FREQ) * SKIN_PORE_DEPTH * closeUp;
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

                half ndotl = dot(normalWS, mainLight.direction);
                half band = smoothstep(_ShadeThreshold - softness, _ShadeThreshold + softness, ndotl);
                band *= mainLight.shadowAttenuation;

                half3 toonLight = mainLight.color * lerp(shadeColor, half3(1.0h, 1.0h, 1.0h), band);
                half3 ambient = SampleSH(normalWS);
                half3 color;
                if (skin)
                {
                    half3 total = toonLight + ambient + SkinExtraLights(input.positionWS, normalWS, input.positionCS, softness);
                    // cap the light so pale skin keeps its colour instead of burning to white
                    total /= max(1.0h, max(total.r, max(total.g, total.b)));
                    color = albedo.rgb * total;
                    if (skinHigh)
                    {
                        float3 viewDir = GetWorldSpaceNormalizeViewDir(input.positionWS);
                        half edge = Gauss((band - 0.5h) / SKIN_TERMINATOR_WIDTH);
                        color += albedo.rgb * SKIN_TERMINATOR_COLOR * edge * mainLight.color;
                        half rim = pow(1.0h - saturate(dot(normalWS, viewDir)), 4.0h) * SKIN_RIM;
                        color += mainLight.color * albedo.rgb * rim * (0.35h + 0.65h * band);
                        half nh = saturate(dot(normalWS, normalize(mainLight.direction + viewDir)));
                        half sheen = smoothstep(0.80h, 0.98h, nh);
                        if (!painted && _SkinPart < 1.5h)
                            color += mainLight.color * sheen * sheen * SKIN_SHEEN * band * closeUp;
                    }
                }
                else
                {
                    color = albedo.rgb * (toonLight + ambient);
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
                    ring = smoothstep(0.35h, 0.55h, ring) * lerp(1.0h, n2, _StrandBreak) * band * input.shineMask;
                    color += mainLight.color * lerp(albedo.rgb, half3(1.0h, 1.0h, 1.0h), 0.7h) * ring * _ShineStrength;

                    half rim = pow(1.0h - saturate(dot(normalWS, viewWS)), 4.0h) * _RimStrength;
                    color += mainLight.color * albedo.rgb * rim * (0.35h + 0.65h * band);
                }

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

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                float4 paint : TEXCOORD3; // zone and positions, as in ForwardLit
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings OutlineVert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);

                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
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
                return output;
            }

            half4 OutlineFrag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                half3 skinColor = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb * _Tint.rgb;
                return half4(skinColor * SKIN_OUTLINE_DARKEN, 1.0h);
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
