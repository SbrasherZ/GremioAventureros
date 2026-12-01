// Procedural isekai holographic window shader: gold outer line and blue inner line with bevelled ornate corners,
// corner diamonds and flourish curves, optional main-panel top arch, bottom diamond and faint octagram magic circle,
// reveal animation (_Line, _Frame, _Content), plus solid, class-rune, diamond-icon and box-outline utility modes.
Shader "Gremio/HoloPanel"
{
    Properties
    {
        _Line ("Line Reveal", Range(0, 1)) = 1
        _Frame ("Frame Reveal", Range(0, 1)) = 1
        _Content ("Content Reveal", Range(0, 1)) = 1
        _Accent ("Accent Color", Color) = (0.5608, 0.8157, 1.0, 1.0)
        _Gold ("Gold Color", Color) = (0.9137, 0.7843, 0.4667, 1.0)
        _Background ("Background Color", Color) = (0.0588, 0.1412, 0.2824, 0.93)
        _Aspect ("Quad Aspect", Float) = 1.625
        _Margin ("Margin Share of Quad Height", Float) = 0.032
        _TopArch ("Top Arch", Float) = 0
        _BottomDiamond ("Bottom Diamond", Float) = 0
        _MagicCircle ("Magic Circle", Float) = 0
        _Shape ("Shape Mode", Float) = 0
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest ("ZTest", Float) = 4
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "HoloPanelForward"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            ZTest [_ZTest]

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Accent;
                half4 _Gold;
                half4 _Background;
                float _Line;
                float _Frame;
                float _Content;
                float _Aspect;
                float _Margin;
                float _TopArch;
                float _BottomDiamond;
                float _MagicCircle;
                float _Shape;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionHCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            float AaStroke(float dist, float halfWidth)
            {
                float w = max(fwidth(dist), 0.0004);
                return 1.0 - smoothstep(halfWidth - w, halfWidth + w, abs(dist));
            }

            float AaFill(float dist)
            {
                float w = max(fwidth(dist), 0.0004);
                return 1.0 - smoothstep(-w, w, dist);
            }

            float SdBevelRect(float2 q, float2 halfSize, float bevel)
            {
                float dx = q.x - halfSize.x;
                float dy = q.y - halfSize.y;
                float db = (q.x + q.y - (halfSize.x + halfSize.y - bevel)) * 0.70710678;
                return max(max(dx, dy), db);
            }

            float SdSegment(float2 p, float2 a, float2 b)
            {
                float2 pa = p - a;
                float2 ba = b - a;
                float h = saturate(dot(pa, ba) / max(dot(ba, ba), 1e-6));
                return length(pa - ba * h);
            }

            float SdQuadBezier(float2 pos, float2 A, float2 B, float2 C)
            {
                float2 a = B - A;
                float2 b = A - 2.0 * B + C;
                float2 c = a * 2.0;
                float2 d = A - pos;
                float bb = dot(b, b);
                if (bb < 1e-7) return SdSegment(pos, A, C);
                float kk = 1.0 / bb;
                float kx = kk * dot(a, b);
                float ky = kk * (2.0 * dot(a, a) + dot(d, b)) / 3.0;
                float kz = kk * dot(d, a);
                float res = 0.0;
                float p = ky - kx * kx;
                float p3 = p * p * p;
                float q = kx * (2.0 * kx * kx - 3.0 * ky) + kz;
                float h = q * q + 4.0 * p3;
                if (h >= 0.0)
                {
                    h = sqrt(h);
                    float2 x = (float2(h, -h) - q) * 0.5;
                    float2 uv = sign(x) * pow(abs(x), float2(1.0 / 3.0, 1.0 / 3.0));
                    float t = saturate(uv.x + uv.y - kx);
                    float2 qv = d + (c + b * t) * t;
                    res = dot(qv, qv);
                }
                else
                {
                    float z = sqrt(-p);
                    float v = acos(clamp(q / (p * z * 2.0), -1.0, 1.0)) / 3.0;
                    float m = cos(v);
                    float n = sin(v) * 1.732050808;
                    float3 t = saturate(float3(m + m, -n - m, n - m) * z - kx);
                    float2 q1 = d + (c + b * t.x) * t.x;
                    float2 q2 = d + (c + b * t.y) * t.y;
                    res = min(dot(q1, q1), dot(q2, q2));
                }
                return sqrt(max(res, 0.0));
            }

            // Two rotated squares forming an octagram inscribed in a circle of radius r (never a 6-pointed star).
            float SdOctagram(float2 p, float r, float strokeW)
            {
                float sqHalf = r * 0.70710678;
                float dSq = max(abs(p.x), abs(p.y)) - sqHalf;
                float dDia = (abs(p.x) + abs(p.y)) * 0.70710678 - sqHalf;
                return max(AaStroke(dSq, strokeW), AaStroke(dDia, strokeW));
            }

            half4 RenderClassRune(float2 uv, float contentReveal)
            {
                float2 p = (uv - 0.5) * 2.0;
                float r = length(p);
                float angle = r > 0.001 ? atan2(p.y, p.x) : 0.0;

                float outerGold = AaStroke(r - 0.92, 0.019);
                float dashMask = smoothstep(-0.18, 0.18, cos(angle * 36.0));
                float dashedBlue = AaStroke(r - 0.83, 0.013) * dashMask;
                float solidBlue = AaStroke(r - 0.74, 0.014);
                float octagram = SdOctagram(p, 0.74, 0.012) * 0.62;

                float centerFillMask = AaFill(r - 0.41);
                float centerRim = AaStroke(r - 0.41, 0.018);

                half3 col = half3(0.0, 0.0, 0.0);
                float alpha = 0.0;

                // Subtle fill inside the outer blue ring.
                float ringGlow = AaFill(r - 0.92) * 0.14;
                col = _Background.rgb;
                alpha = ringGlow;

                float blueStr = saturate(max(max(dashedBlue, solidBlue), octagram));
                col = lerp(col, _Accent.rgb, blueStr);
                alpha = max(alpha, blueStr);

                col = lerp(col, _Background.rgb, centerFillMask);
                alpha = max(alpha, centerFillMask * _Background.a);

                float goldStr = saturate(max(outerGold, centerRim));
                col = lerp(col, _Gold.rgb, goldStr);
                alpha = max(alpha, goldStr);

                alpha *= contentReveal;
                clip(alpha - 0.002);
                return half4(col, saturate(alpha));
            }

            half4 RenderDiamondBox(float2 uv, float contentReveal)
            {
                float2 p = (uv - 0.5) * 2.0;
                float d = (abs(p.x) + abs(p.y)) * 0.70710678 - 0.62;
                float fill = AaFill(d);
                float border = AaStroke(d, 0.038);

                float radial = saturate(1.0 - length(p) * 1.15);
                half3 fillCol = lerp(_Background.rgb * 0.68, _Background.rgb * 1.45, radial);

                half3 col = fillCol;
                float alpha = fill * _Background.a;

                col = lerp(col, _Accent.rgb, border * _Accent.a);
                alpha = max(alpha, border * _Accent.a);

                alpha *= contentReveal;
                clip(alpha - 0.002);
                return half4(col, saturate(alpha));
            }

            half4 RenderBoxOutline(float2 uv, float contentReveal)
            {
                float aspect = max(_Aspect, 0.1);
                float2 p = float2((uv.x - 0.5) * aspect, uv.y - 0.5);
                float strokeHalf = clamp(_Margin, 0.01, 0.12);
                float2 halfSize = max(float2(0.5 * aspect - strokeHalf * 1.5, 0.5 - strokeHalf * 1.5), float2(0.02, 0.02));
                float d = max(abs(p.x) - halfSize.x, abs(p.y) - halfSize.y);

                float fill = AaFill(d);
                float border = AaStroke(d, strokeHalf);

                half3 col = _Background.rgb;
                float alpha = fill * _Background.a;

                col = lerp(col, _Accent.rgb, border * _Accent.a);
                alpha = max(alpha, border * _Accent.a);

                alpha *= contentReveal;
                clip(alpha - 0.002);
                return half4(col, saturate(alpha));
            }

            half4 frag(Varyings input) : SV_Target
            {
                float contentReveal = saturate(_Content);

                // Solid unlit mode for internal bars and divider rules, sharing the same _ZTest and two-sided setup.
                if (_Margin < 0.0)
                {
                    return half4(_Background.rgb, _Background.a * contentReveal);
                }
                if (_Shape > 2.5)
                {
                    return RenderBoxOutline(input.uv, contentReveal);
                }
                if (_Shape > 1.5)
                {
                    return RenderDiamondBox(input.uv, contentReveal);
                }
                if (_Shape > 0.5)
                {
                    return RenderClassRune(input.uv, contentReveal);
                }

                float aspect = max(_Aspect, 0.1);
                float u = max(_Margin, 0.002);

                // Isotropic coordinates centred on the quad: height is 1.0, width is aspect.
                float2 p = float2((input.uv.x - 0.5) * aspect, input.uv.y - 0.5);
                float2 q = abs(p);

                // Layout sub-panel rectangle fills (0.5 * aspect - u, 0.5 - u); keep the entire frame inside it.
                float2 rectHalf = max(float2(0.5 * aspect - u, 0.5 - u), float2(0.02, 0.02));
                float goldLineW = max(u * 0.065, 0.0018);
                float blueLineW = max(u * 0.034, 0.0011);
                float outerInset = goldLineW * 1.15;
                float bandGap = u * 0.36;
                float2 outerHalfFull = max(rectHalf - outerInset, float2(0.02, 0.02));
                float2 innerHalfFull = max(outerHalfFull - bandGap, float2(0.015, 0.015));

                float lineReveal = saturate(_Line);
                float frameReveal = saturate(_Frame);

                // Frame opens vertically from the horizontal light line.
                float openScaleY = max(0.002, frameReveal);
                float2 curOuter = float2(outerHalfFull.x, outerHalfFull.y * openScaleY);
                float2 curInner = float2(innerHalfFull.x, innerHalfFull.y * openScaleY);
                float bevelFull = min(u * 1.25, min(outerHalfFull.x, outerHalfFull.y) * 0.50);
                float bevelOuter = min(bevelFull, min(curOuter.x, curOuter.y) * 0.50) * smoothstep(0.12, 0.85, frameReveal);
                float bevelInner = max(0.001, bevelOuter - 0.5858 * bandGap);

                // Optional top raised arch on the main panel outer border (stays inside TopReserveShare).
                float archRaise = u * 0.44;
                float flatSpan = max(0.001, (curOuter.x - bevelOuter) * 0.72);
                float archOuterX = min(u * 6.5, flatSpan);
                float archInnerX = archOuterX * 0.62;
                float archFactor = (_TopArch > 0.5 && p.y > 0.0) ? smoothstep(0.25, 0.85, frameReveal) : 0.0;
                float archNorm = saturate((q.x - archInnerX) / max(archOuterX - archInnerX, 0.001));
                float archH = (1.0 - smoothstep(0.0, 1.0, archNorm));
                float archSlope = -6.0 * archNorm * (1.0 - archNorm) * (archRaise * archFactor) / max(archOuterX - archInnerX, 0.001);

                float topY = curOuter.y + archRaise * archH * archFactor;
                float dxOuter = q.x - curOuter.x;
                float dyOuter = (p.y > 0.0 && _TopArch > 0.5)
                    ? (p.y - topY) * rsqrt(1.0 + archSlope * archSlope)
                    : (q.y - curOuter.y);
                float dbOuter = (q.x + q.y - (curOuter.x + curOuter.y - bevelOuter)) * 0.70710678;
                float dOuter = max(max(dxOuter, dyOuter), dbOuter);
                float dInner = SdBevelRect(q, curInner, bevelInner);

                float frameVis = smoothstep(0.0, 0.08, frameReveal);

                // 1. Deep navy glass gradient filling all the way to the outer gold border, subtle scanlines and optional magic circle.
                float bgMask = AaFill(dOuter) * frameVis;
                float gradT = saturate(input.uv.y);
                half3 bgTop = _Background.rgb * half3(1.333, 1.333, 1.278);
                half3 bgBot = _Background.rgb * half3(0.667, 0.667, 0.722);
                half3 bgCol = lerp(bgBot, bgTop, gradT);

                float scanWave = 0.5 + 0.5 * sin((p.y * 220.0 - _Time.y * 2.2) * 3.14159265);
                bgCol += _Accent.rgb * (scanWave * 0.02);

                float dimScale = saturate(max(_Accent.r, max(_Accent.g, _Accent.b)));

                if (_MagicCircle > 0.5 && contentReveal > 0.002)
                {
                    float mcRadius = 0.27;
                    float2 mcCenter = float2(innerHalfFull.x - mcRadius * 1.08, -innerHalfFull.y + mcRadius * 1.02);
                    float2 mp = p - mcCenter;
                    float mr = length(mp);
                    float ma = mr > 0.001 ? atan2(mp.y, mp.x) : 0.0;
                    float mcW = 0.0016;
                    float mcC1 = AaStroke(mr - mcRadius, mcW);
                    float mcDash = smoothstep(-0.18, 0.18, cos(ma * 48.0));
                    float mcC2 = AaStroke(mr - mcRadius * 0.885, mcW) * mcDash;
                    float mcC3 = AaStroke(mr - mcRadius * 0.442, mcW);
                    float mcOct = SdOctagram(mp, mcRadius * 0.885, mcW);
                    float mcPat = max(max(mcC1, mcC2), max(mcC3, mcOct));
                    bgCol += half3(0.75, 0.90, 1.0) * dimScale * (mcPat * 0.11 * contentReveal);
                }

                float bgAlpha = _Background.a * contentReveal * bgMask;

                // 2. Subtle blue outer halo strictly inside the quad margin.
                float glowBand = min(u * 0.48, max(u - outerInset, 0.002));
                float outerDist = max(0.0, dOuter);
                float glowFalloff = exp(-outerDist / (glowBand * 0.32)) * (1.0 - smoothstep(0.0, glowBand, outerDist));
                float outerGlow = glowFalloff * 0.17 * frameVis * step(0.0, dOuter);

                // 3. Double thin borders: gold outer line and blue inner line.
                float outerLine = AaStroke(dOuter, goldLineW) * frameVis;
                float innerLine = AaStroke(dInner, blueLineW) * 0.78 * frameVis;

                // 4. Bevelled corner diamond + two smooth flourish curves per corner, plus optional bottom diamond.
                float ornamentVis = smoothstep(0.32, 0.90, frameReveal);
                float2 c = curOuter - q;
                float2 cs = c.x < c.y ? c.xy : c.yx; // cs.x <= cs.y for symmetry across each corner diagonal

                float basePx = bevelOuter / 32.0;
                float fitScale = saturate((min(curOuter.x, curOuter.y) * 0.44) / max(88.0 * basePx, 0.0001));
                float sPx = basePx * fitScale;

                // Corner diamond straddling the inner corner elbow.
                float2 diaCenter = float2(25.0 * sPx, 25.0 * sPx);
                float dCornerDia = (abs(c.x - diaCenter.x) + abs(c.y - diaCenter.y)) * 0.70710678 - 6.2 * sPx;
                float cornerDiaFill = AaFill(dCornerDia) * ornamentVis;
                float cornerDiaEdge = AaStroke(dCornerDia, goldLineW * 0.75) * ornamentVis;

                // Flourish 1: smooth arch from outer edge around the diamond to the other outer edge (C1 across diagonal).
                float f1 = min(
                    SdQuadBezier(cs, float2(0.0, 58.0) * sPx, float2(15.5, 54.5) * sPx, float2(20.0, 46.5) * sPx),
                    SdQuadBezier(cs, float2(20.0, 46.5) * sPx, float2(24.5, 38.5) * sPx, float2(31.5, 31.5) * sPx));

                // Flourish 2: smooth short S-wave along each side ending in a soft inward curl.
                float f2 = SdQuadBezier(cs, float2(16.0, 58.0) * sPx, float2(13.0, 65.0) * sPx, float2(16.0, 71.5) * sPx);
                f2 = min(f2, SdQuadBezier(cs, float2(16.0, 71.5) * sPx, float2(19.0, 78.0) * sPx, float2(16.5, 84.0) * sPx));
                f2 = min(f2, SdQuadBezier(cs, float2(16.5, 84.0) * sPx, float2(14.8, 87.4) * sPx, float2(12.0, 85.5) * sPx));

                float flourishDist = min(f1, f2);
                float flourishMask = AaStroke(flourishDist, goldLineW * 0.62) * ornamentVis * fitScale;

                // Optional bottom-centre diamond on main panel.
                float botDiaFill = 0.0;
                float botDiaEdge = 0.0;
                if (_BottomDiamond > 0.5 && p.y < 0.0)
                {
                    float dBotDia = (abs(p.x) + abs(p.y + curOuter.y)) * 0.70710678 - u * 0.25;
                    botDiaFill = AaFill(dBotDia) * ornamentVis;
                    botDiaEdge = AaStroke(dBotDia, goldLineW * 0.80) * ornamentVis;
                }

                // 5. Initial light line at y = 0 growing horizontally, fading as frame opens.
                float lineHalfW = outerHalfFull.x * lineReveal;
                float lineVis = smoothstep(0.0, 0.06, lineReveal) * saturate(1.0 - frameReveal * 1.45);
                float dxLine = max(0.0, q.x - lineHalfW);
                float distToLine = length(float2(dxLine, q.y));
                float lineCore = (1.0 - smoothstep(0.0018, 0.0055, distToLine)) * lineVis;
                float lineHalo = exp(-distToLine * 58.0) * (1.0 - smoothstep(outerHalfFull.x * 0.92, outerHalfFull.x * 1.04, q.x)) * 0.65 * lineVis;
                float tipGlow = exp(-length(float2(q.x - lineHalfW, q.y)) * 45.0) * 0.75 * lineVis * smoothstep(0.02, 0.15, lineReveal);

                // Composite glass background and soft blue halo.
                half3 col = bgCol;
                float alpha = bgAlpha;

                half3 haloCol = half3(0.22, 0.58, 1.0) * dimScale;
                float glowA = outerGlow * (1.0 - alpha);
                col = (col * alpha + haloCol * glowA) / max(alpha + glowA, 0.0001);
                alpha = saturate(alpha + glowA);

                // Composite blue inner border, pale-blue diamond fills, and gold outer frame & flourishes.
                half3 iceBlue = half3(0.749, 0.902, 1.0) * dimScale;
                float diaFill = max(cornerDiaFill, botDiaFill);
                float goldStroke = saturate(max(max(outerLine, flourishMask), max(cornerDiaEdge, botDiaEdge)));

                col = lerp(col, _Accent.rgb, innerLine);
                alpha = max(alpha, innerLine * 0.92);

                col = lerp(col, iceBlue, diaFill);
                alpha = max(alpha, diaFill * 0.95);

                col = lerp(col, _Gold.rgb, goldStroke);
                alpha = max(alpha, goldStroke * 0.98);

                // Composite initial beam on top.
                float beamStrength = saturate(lineCore + lineHalo + tipGlow);
                if (beamStrength > 0.001)
                {
                    half3 beamCol = lerp(_Accent.rgb, half3(1.0, 1.0, 1.0), saturate(lineCore * 0.88 + tipGlow * 0.6));
                    col = lerp(col, beamCol, saturate(beamStrength));
                    alpha = max(alpha, saturate(lineCore + lineHalo * 0.8 + tipGlow * 0.85));
                }

                clip(alpha - 0.002);
                return half4(col, saturate(alpha));
            }
            ENDHLSL
        }
    }
}
