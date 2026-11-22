Shader "Gremio/Sky"
{
    Properties
    {
        _ZenithColor ("Zenith Color", Color) = (0.15, 0.35, 0.75, 1)
        _HorizonColor ("Horizon Color", Color) = (0.65, 0.78, 0.92, 1)
        _GroundColor ("Ground Color", Color) = (0.18, 0.17, 0.16, 1)
        _SunDir ("Sun Direction", Vector) = (0, 0.5, 0.866, 0)
        _SunColor ("Sun Color", Color) = (1, 0.95, 0.85, 1)
        _SunSize ("Sun Size", Float) = 0.032
        _GlowColor ("Glow Color", Color) = (1, 0.6, 0.3, 1)
        _GlowStrength ("Glow Strength", Float) = 1.0
        _MoonDir ("Moon Direction", Vector) = (0, -0.5, -0.866, 0)
        _MoonColor ("Moon Color", Color) = (0.85, 0.9, 1, 1)
        _MoonPhase ("Moon Phase", Range(0, 1)) = 0.5
        _MoonSize ("Moon Size", Float) = 0.038
        _MoonHalo ("Moon Halo", Float) = 1.0
        _StarDensity ("Star Density", Range(0, 1)) = 0.8
        _StarBrightness ("Star Brightness", Float) = 0.0
        _StarSeed ("Star Seed", Float) = 0.0
        _CloudCover ("Cloud Cover", Range(0, 1)) = 0.3
        _CloudDark ("Cloud Darkness", Range(0, 1)) = 0.0
        _CloudColor ("Cloud Color", Color) = (1, 1, 1, 1)
        _CloudOffset ("Cloud Offset", Vector) = (0, 0, 0, 0)
        _CloudScale ("Cloud Scale", Float) = 1.8
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Background"
            "RenderType" = "Background"
            "PreviewType" = "Skybox"
            "RenderPipeline" = "UniversalPipeline"
        }
        ZWrite Off
        Cull Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _ZenithColor;
                half4 _HorizonColor;
                half4 _GroundColor;
                float4 _SunDir;
                half4 _SunColor;
                float _SunSize;
                half4 _GlowColor;
                float _GlowStrength;
                float4 _MoonDir;
                half4 _MoonColor;
                float _MoonPhase;
                float _MoonSize;
                float _MoonHalo;
                float _StarDensity;
                float _StarBrightness;
                float _StarSeed;
                float _CloudCover;
                float _CloudDark;
                half4 _CloudColor;
                float4 _CloudOffset;
                float _CloudScale;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 viewDir : TEXCOORD0;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.viewDir = input.positionOS.xyz;
                return output;
            }

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float ValueNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                float a = Hash21(i);
                float b = Hash21(i + float2(1.0, 0.0));
                float c = Hash21(i + float2(0.0, 1.0));
                float d = Hash21(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            // 4-octave FBM value noise for the cloud dome.
            float Fbm4(float2 p)
            {
                float v = 0.0;
                float amp = 0.5;
                for (int i = 0; i < 4; i++)
                {
                    v += amp * ValueNoise(p);
                    p = p * 2.03 + float2(17.1, 31.7);
                    amp *= 0.5;
                }
                return v;
            }

            // Hash21 leaves visible lattices of aligned dots on integer cells; stars use this 3D hash instead (clouds keep Hash21).
            float StarHash(float2 cell, float salt)
            {
                float3 p3 = frac(float3(cell, salt) * 0.1031);
                p3 += dot(p3, p3.zyx + 31.32);
                return frac((p3.x + p3.y) * p3.z);
            }

            float3 ComputeStars(float3 dir)
            {
                if (_StarBrightness <= 0.001 || dir.y <= 0.02)
                    return 0.0;

                // Project onto the dominant cube face so cells stay uniform over the whole dome.
                float3 ad = abs(dir);
                float2 starUV;
                float faceId;
                if (ad.x >= ad.y && ad.x >= ad.z)
                {
                    starUV = dir.yz / ad.x;
                    faceId = dir.x > 0.0 ? 1.0 : 2.0;
                }
                else if (ad.y >= ad.x && ad.y >= ad.z)
                {
                    starUV = dir.xz / ad.y;
                    faceId = dir.y > 0.0 ? 3.0 : 4.0;
                }
                else
                {
                    starUV = dir.xy / ad.z;
                    faceId = dir.z > 0.0 ? 5.0 : 6.0;
                }

                float2 grid = starUV * 110.0;
                float2 cell = floor(grid);
                float2 local = frac(grid) - 0.5;

                float salt = faceId * 7.0 + frac(_StarSeed * 0.001) * 50.0;
                float h1 = StarHash(cell, salt);
                float cutoff = 1.0 - 0.08 * saturate(_StarDensity);
                if (h1 < cutoff)
                    return 0.0;

                float h2 = StarHash(cell, salt + 101.0);
                float h3 = StarHash(cell, salt + 202.0);
                float2 offset = (float2(h2, h3) - 0.5) * 0.55;
                float d = length(local - offset);

                float shape = 1.0 - smoothstep(0.0, 0.16, d);
                float lumHash = StarHash(cell, salt + 303.0);
                float mag = 0.15 + 1.45 * pow(lumHash, 4.0); // many faint, a few bright
                float twinkle = 0.65 + 0.35 * sin(_Time.y * (1.5 + h2 * 3.5) + h3 * 62.8318);
                float horizonFade = smoothstep(0.03, 0.25, dir.y);

                float3 tint = lerp(float3(0.80, 0.88, 1.0), float3(1.0, 0.92, 0.80), h2);
                return tint * (shape * mag * twinkle * horizonFade * _StarBrightness);
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 dir = normalize(input.viewDir);
                float3 sunDir = normalize(_SunDir.xyz);
                float3 moonDir = normalize(_MoonDir.xyz);

                // Base sky gradient above horizon, softly blended into ground colour below.
                float skyT = pow(saturate(dir.y), 0.55);
                float3 skyCol = lerp(_HorizonColor.rgb, _ZenithColor.rgb, skyT);
                float groundFactor = smoothstep(-0.08, 0.02, dir.y);
                float3 col = lerp(_GroundColor.rgb, skyCol, groundFactor);

                // Sun glow near the sun, stronger when the sun is near the horizon (sunrise/sunset).
                float sunDot = dot(dir, sunDir);
                float sunFocus = saturate(sunDot);
                float sunVisible = smoothstep(-0.30, -0.02, sunDir.y);
                float sunLow = 1.0 - smoothstep(0.05, 0.55, abs(sunDir.y));
                float horizonBand = exp(-abs(dir.y) * 5.0);
                float glowWide = pow(sunFocus, 4.0) * (0.25 + 0.75 * horizonBand);
                float glowTight = pow(sunFocus, 24.0) * 0.65;
                float glow = (glowWide + glowTight) * _GlowStrength * (0.2 + 0.95 * sunLow) * sunVisible * groundFactor;
                col += _GlowColor.rgb * glow;

                // Clouds projected on a dome; computed early so they also hide stars.
                float cloudAlpha = 0.0;
                float3 cloudCol = _CloudColor.rgb;
                if (_CloudCover > 0.001 && dir.y > 0.0)
                {
                    float2 cloudUV = dir.xz / (dir.y + 0.15) * _CloudScale + _CloudOffset.xy;
                    float n = Fbm4(cloudUV);
                    float threshold = lerp(0.84, 0.16, saturate(_CloudCover));
                    float density = smoothstep(threshold - 0.12, threshold + 0.18, n);
                    float horizonFade = smoothstep(0.0, 0.16, dir.y);
                    cloudAlpha = density * smoothstep(0.0, 0.05, _CloudCover) * horizonFade;

                    float sunFacing = pow(saturate(sunDot * 0.5 + 0.5), 1.5);
                    float rim = pow(sunFocus, 6.0) * (1.0 - density * 0.65);
                    cloudCol = _CloudColor.rgb * (0.62 + 0.38 * sunFacing) + _SunColor.rgb * (rim * 0.65 * sunVisible);
                    cloudCol *= lerp(1.0, 0.16, saturate(_CloudDark));
                }

                // Sun disc (occluded below the horizon).
                float sunDist = length(dir - sunDir);
                float sunDisc = (1.0 - smoothstep(_SunSize * 0.65, _SunSize, sunDist)) * step(0.0, sunDot);
                col += _SunColor.rgb * (sunDisc * groundFactor * 2.0);

                // Moon disc with phase shadow circle and faint halo.
                float moonDot = dot(dir, moonDir);
                float moonAbove = smoothstep(-0.08, 0.04, moonDir.y) * groundFactor;
                float moonDiscMask = 0.0;
                if (moonDot > 0.0 && moonAbove > 0.001)
                {
                    float3 moonUpRef = abs(moonDir.y) < 0.99 ? float3(0.0, 1.0, 0.0) : float3(1.0, 0.0, 0.0);
                    float3 moonRight = normalize(cross(moonUpRef, moonDir));
                    float3 moonUp = cross(moonDir, moonRight);
                    float2 moonLocal = float2(dot(dir - moonDir, moonRight), dot(dir - moonDir, moonUp));

                    float moonDist = length(moonLocal);
                    moonDiscMask = 1.0 - smoothstep(_MoonSize * 0.88, _MoonSize, moonDist);

                    // Phase: 0 = new, 0.5 = full, 1 = new. Offset shadow circle sideways.
                    float shadowSign = _MoonPhase < 0.5 ? 1.0 : -1.0;
                    float fullness = 1.0 - abs(_MoonPhase - 0.5) * 2.0;
                    float shadowShift = shadowSign * fullness * (_MoonSize * 2.15);
                    float shadowDist = length(moonLocal - float2(shadowShift, 0.0));
                    float lit = smoothstep(_MoonSize * 0.92, _MoonSize * 1.06, shadowDist);

                    float haloPower = lerp(48.0, 14.0, saturate((_MoonHalo - 1.0) * 0.7));
                    float halo = pow(saturate(moonDot), haloPower) * (0.18 * _MoonHalo);

                    col += _MoonColor.rgb * ((moonDiscMask * lit * 1.35 + halo) * moonAbove);
                }

                // Stars hidden behind clouds, moon disc, and near the horizon.
                float3 stars = ComputeStars(dir);
                col += stars * (1.0 - moonDiscMask) * saturate(1.0 - cloudAlpha * 1.5);

                // Blend clouds on top.
                col = lerp(col, cloudCol, cloudAlpha);

                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
}
