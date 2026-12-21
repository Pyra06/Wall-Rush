// Theme (4) Event Horizon — Cosmic Midnight Starfield & 3 Varied-Size Live Working Sky Clocks in the Corners:
//   - Deep calm velvet starry night sky + subtle indigo-teal cosmic nebula & warm crimson horizon dusk.
//   - NO cluttered giant clock sitting behind the Black Hole or BEST/Score HUD!
//   - Instead, 3 distinct, different-sized translucent live working celestial clocks placed gracefully around
//     the open starry sky corners & upper-middle flanks (Large upper-left corner-mid, Medium right corner-mid,
//     Small delicate upper-right accent) — each with upright Roman numerals, subtle turning escapement ticks,
//     and independent live working Hour, Minute, and electric-cyan ticking Second hands!
Shader "WallRush/Orbit Sky"
{
    Properties
    {
        _Seconds ("Sky time", Float) = 0
        _ParallaxX ("Parallax X", Float) = 0
        _Beat ("Beat pulse", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Geometry+490" "RenderType"="Opaque" }
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            float _Seconds, _ParallaxX, _Beat;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 ray : TEXCOORD0;
            };

            v2f vert(float4 v : POSITION)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v);
                o.ray = mul(unity_ObjectToWorld, v).xyz - _WorldSpaceCameraPos;
                return o;
            }

            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float vnoise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(hash21(i), hash21(i + float2(1, 0)), f.x),
                            lerp(hash21(i + float2(0, 1)), hash21(i + float2(1, 1)), f.x), f.y);
            }

            float fbm(float2 p)
            {
                float s = 0.0, a = 0.5;
                for (int k = 0; k < 4; k++)
                {
                    s += a * vnoise(p);
                    p = p * 2.06 + float2(3.1, 1.7);
                    a *= 0.5;
                }
                return s;
            }

            half3 ACESFilm(half3 x)
            {
                return saturate((x * (2.51 * x + 0.03)) / (x * (2.43 * x + 0.59) + 0.14));
            }

            half starfield(float2 uv, float density, float t)
            {
                float2 cell = uv * density;
                float3 p = frac(floor(cell).xyx * float3(0.1031, 0.1030, 0.0973));
                p += dot(p, p.yzx + 33.33);
                float3 seed = frac((p.xxy + p.yzz) * p.zyx);
                float2 q = frac(cell) - 0.5 + 0.72 * (seed.xy - 0.5);
                float r = dot(q, q);
                float core = saturate(1.0 - 1100.0 * r);
                core += saturate(1.0 - 105.0 * r - 135.0 * min(abs(q.x), abs(q.y))) * step(0.95, seed.z);
                float twinkle = 0.60 + 0.40 * sin(t * (0.85 + seed.y * 1.3) + seed.x * 38.0);
                return core * seed.z * seed.z * twinkle;
            }

            float segDist(float2 p, float2 a, float2 b)
            {
                float2 pa = p - a, ba = b - a;
                float h = saturate(dot(pa, ba) / max(1e-5, dot(ba, ba)));
                return length(pa - ba * h);
            }

            float glyphI(float2 p, float x0)
            {
                float d = segDist(p, float2(x0, -0.54), float2(x0, 0.54));
                d = min(d, segDist(p, float2(x0 - 0.13, 0.54), float2(x0 + 0.13, 0.54)));
                d = min(d, segDist(p, float2(x0 - 0.13, -0.54), float2(x0 + 0.13, -0.54)));
                return d;
            }
            float glyphV(float2 p, float x0)
            {
                float d = segDist(p, float2(x0 - 0.23, 0.54), float2(x0, -0.54));
                d = min(d, segDist(p, float2(x0 + 0.23, 0.54), float2(x0, -0.54)));
                return d;
            }
            float glyphX(float2 p, float x0)
            {
                float d = segDist(p, float2(x0 - 0.23, 0.54), float2(x0 + 0.23, -0.54));
                d = min(d, segDist(p, float2(x0 + 0.23, 0.54), float2(x0 - 0.23, -0.54)));
                return d;
            }

            float romanHourDist(float2 q, int h)
            {
                float d = 10.0;
                if (h == 0)       { d = min(glyphX(q, -0.35), min(glyphI(q, 0.14), glyphI(q, 0.43))); }
                else if (h == 1)  { d = glyphI(q, 0.0); }
                else if (h == 2)  { d = min(glyphI(q, -0.17), glyphI(q, 0.17)); }
                else if (h == 3)  { d = min(glyphI(q, -0.29), min(glyphI(q, 0.0), glyphI(q, 0.29))); }
                else if (h == 4)  { d = min(glyphI(q, -0.27), glyphV(q, 0.14)); }
                else if (h == 5)  { d = glyphV(q, 0.0); }
                else if (h == 6)  { d = min(glyphV(q, -0.14), glyphI(q, 0.27)); }
                else if (h == 7)  { d = min(glyphV(q, -0.27), min(glyphI(q, 0.12), glyphI(q, 0.37))); }
                else if (h == 8)  { d = min(glyphV(q, -0.37), min(glyphI(q, -0.02), min(glyphI(q, 0.22), glyphI(q, 0.45)))); }
                else if (h == 9)  { d = min(glyphI(q, -0.27), glyphX(q, 0.14)); }
                else if (h == 10) { d = glyphX(q, 0.0); }
                else              { d = min(glyphX(q, -0.16), glyphI(q, 0.27)); }
                return d;
            }

            half clockHand(float2 cp, float cwAngle, float len, float halfW)
            {
                float s = sin(cwAngle), c = cos(cwAngle);
                float2 lh = float2(cp.x * c - cp.y * s, cp.x * s + cp.y * c);
                if (lh.y < -0.04 || lh.y > len + 0.06) return 0.0;
                float u = saturate(lh.y / max(1e-4, len));
                float w = halfW * lerp(1.1, 0.18, u) * smoothstep(0.0, 0.08, u) * (1.0 - smoothstep(0.92, 1.0, u));
                return smoothstep(w + 0.012, max(0.0, w - 0.008), abs(lh.x));
            }

            half secondHand(float2 cp, float cwAngle, float len)
            {
                float s = sin(cwAngle), c = cos(cwAngle);
                float2 lh = float2(cp.x * c - cp.y * s, cp.x * s + cp.y * c);
                if (lh.y < -0.24 || lh.y > len + 0.06) return 0.0;
                float body = exp(-abs(lh.x) * 110.0) * smoothstep(-0.22, -0.16, lh.y) * (1.0 - smoothstep(len - 0.02, len + 0.02, lh.y));
                float tip = exp(-length(lh - float2(0.0, len)) * 34.0) * 0.85;
                return saturate(body + tip);
            }

            // Renders one crisp, translucent, live working celestial clock in the starry sky!
            half3 renderSkyClock(float2 p, float2 center, float rad, float t, float speedMul, float phaseOff, float alpha, bool showNumerals)
            {
                float2 clk = (p - center) / rad;
                float rClk = length(clk);
                if (rClk > 1.28) return half3(0, 0, 0);

                float cwClk = atan2(clk.x, clk.y);
                if (cwClk < 0.0) cwClk += 6.2831853;

                // Subtle soft astral halo behind the timepiece
                half3 outCol = half3(0.030, 0.075, 0.115) * exp(-abs(rClk - 0.96) * 4.5) * 0.38 * alpha;

                float tickPhase = t * (1.3333 * speedMul) + phaseOff * 7.0;
                float tickStep = floor(tickPhase) + smoothstep(0.0, 0.20, frac(tickPhase));
                float tickFlash = exp(-frac(tickPhase) * 7.5);
                float secCw = fmod(phaseOff * 6.2831853 + tickStep * (6.2831853 / 36.0), 6.2831853);
                float minCw = fmod(phaseOff * 4.1 + 1.2 + t * 0.12 * speedMul, 6.2831853);
                float hrCw  = fmod(phaseOff * 2.7 + 4.4 + t * 0.024 * speedMul, 6.2831853);

                float secDiff = abs(cwClk - secCw);
                secDiff = min(secDiff, 6.2831853 - secDiff);
                half secHighlight = exp(-secDiff * secDiff * 20.0) * (0.55 + 0.50 * tickFlash);

                // Crisp architectural double rim + inner ring + central pinion hub
                half ringInk = 0.0;
                ringInk += exp(-abs(rClk - 1.03) * 52.0) * 0.92;
                ringInk += exp(-abs(rClk - 0.96) * 62.0) * 0.52;
                ringInk += exp(-abs(rClk - 0.72) * 58.0) * 0.65;
                ringInk += smoothstep(0.085, 0.045, rClk) * 0.78;

                // 12 crisp hour markers (plus subtle Roman numerals on large/medium clocks)
                float hrFrac = frac((cwClk / 6.2831853) * 12.0 + 0.5) - 0.5;
                half hrTicks = exp(-abs(hrFrac) * 20.0) * smoothstep(0.73, 0.76, rClk) * smoothstep(0.95, 0.92, rClk);
                float minFrac = frac((cwClk / 6.2831853) * 36.0 + 0.5) - 0.5;
                ringInk += exp(-abs(minFrac) * 18.0) * smoothstep(0.96, 0.98, rClk) * smoothstep(1.035, 1.01, rClk) * (0.55 + 0.65 * secHighlight);

                // Subtle rotating inner escapement ring
                float escAng = cwClk - tickStep * (6.2831853 / 48.0);
                float escFrac = frac((escAng / 6.2831853) * 24.0 + 0.5) - 0.5;
                ringInk += exp(-abs(escFrac) * 16.0) * smoothstep(0.60, 0.63, rClk) * smoothstep(0.71, 0.68, rClk) * 0.36;

                half romanInk = 0.0;
                if (showNumerals && rClk > 0.74 && rClk < 0.95)
                {
                    float sectorF = (cwClk / 6.2831853) * 12.0;
                    int hourIdx = ((int)floor(sectorF + 0.5)) % 12;
                    float secCenter = hourIdx * (6.2831853 / 12.0);
                    float dAng = cwClk - secCenter;
                    if (dAng > 3.1415926) dAng -= 6.2831853;
                    if (dAng < -3.1415926) dAng += 6.2831853;
                    float2 glyphUV = float2(dAng * 0.845 / 0.098, (rClk - 0.845) / 0.098);
                    if (hourIdx >= 4 && hourIdx <= 8) glyphUV = -glyphUV;
                    if (abs(glyphUV.x) < 1.15 && abs(glyphUV.y) < 0.95)
                    {
                        float gd = romanHourDist(glyphUV, hourIdx);
                        romanInk = smoothstep(0.145, 0.042, gd);
                    }
                }
                else if (!showNumerals)
                {
                    ringInk += hrTicks * 0.72;
                }

                // Live working Hour, Minute, and electric-cyan ticking Second hands!
                half hHand = clockHand(clk, hrCw, 0.56, 0.036);
                half mHand = clockHand(clk, minCw, 0.82, 0.025);
                half sHand = secondHand(clk, secCw, 0.94);

                half3 lunarSilver  = half3(0.70, 0.85, 0.96);
                half3 brightPewter = half3(0.88, 0.94, 1.00);
                half3 electricCyan = half3(0.30, 0.92, 1.00);

                outCol += lunarSilver * saturate(ringInk) * 0.50 * alpha;
                outCol += lerp(lunarSilver, brightPewter, 0.5) * romanInk * (0.58 + 0.30 * secHighlight) * alpha;
                outCol += brightPewter * saturate(hHand * 0.92 + mHand * 0.98) * 0.74 * alpha;
                outCol += lerp(electricCyan, half3(0.94, 1.00, 1.00), 0.38) * sHand * (0.92 + 0.30 * tickFlash) * alpha;
                return outCol;
            }

            half4 frag(v2f i) : SV_Target
            {
                float3 ray = normalize(i.ray);
                float2 p = ray.xy;
                float t = _Seconds;

                // 1) Deep calm velvet cosmic night sky + subtle indigo-teal nebula + warm crimson horizon dusk
                half skyGrad = smoothstep(-0.10, 0.28, p.y);
                half3 horizonBase = half3(0.026, 0.013, 0.026);
                half3 zenithCol   = half3(0.002, 0.005, 0.016);
                half3 sky = lerp(horizonBase, zenithCol, skyGrad);

                half outerHorizon = exp(-pow((p.y + 0.048) * 10.5, 2.0)) * smoothstep(0.06, 0.30, abs(p.x));
                sky += half3(0.062, 0.018, 0.026) * outerHorizon;

                float neb1 = fbm(p * float2(4.4, 6.2) + float2(t * 0.006, -t * 0.003));
                float neb2 = fbm(p * float2(8.6, 10.6) - float2(t * 0.009, 2.7));
                half nebUp = smoothstep(-0.02, 0.25, p.y);
                sky += half3(0.006, 0.030, 0.056) * smoothstep(0.38, 0.82, neb1) * nebUp * (0.55 + 0.45 * neb2);
                sky += half3(0.024, 0.008, 0.020) * smoothstep(0.46, 0.84, neb2) * smoothstep(-0.04, 0.16, p.y) * 0.42;

                // Crisp twinkling cosmic starfield
                float2 starP = p + float2(_ParallaxX * 0.028, 0.0);
                half stars = starfield(starP, 32.0, t * 1.9) + 0.48 * starfield(starP + 1.37, 68.0, t * 2.6);
                sky += half3(0.86, 0.94, 1.00) * stars * smoothstep(-0.03, 0.08, p.y);

                // Subtle deep-cyan atmospheric halo behind the road-welded Black Hole vortex
                float widen = saturate((rcp(abs(UNITY_MATRIX_P._m11)) - 0.57735) * 3.5);
                float2 vortexCenter = float2(_ParallaxX * 0.045, 0.024 + 0.010 * widen);
                float rVortex = length(p - vortexCenter);
                sky += half3(0.038, 0.22, 0.38) * exp(-rVortex * 6.4) * (0.38 + 0.08 * _Beat);

                // 2) THREE DISTINCT, DIFFERENT-SIZED LIVE WORKING SKY CLOCKS IN THE CORNERS & CORNER-MIDDLE
                //    (Zero clock clutter behind the Black Hole or Score/BEST! Spreads gracefully on wide shop preview too!)
                float pxOff = _ParallaxX * 0.040;
                float drift1 = 0.003 * sin(t * 0.55);
                float drift2 = 0.003 * cos(t * 0.48 + 1.4);
                float drift3 = 0.002 * sin(t * 0.65 + 2.8);

                // Clock 1 (Large — Upper-Left corner-middle, cleanly clear below Pause || and outside Black Hole swirls)
                sky += renderSkyClock(p, float2(-0.184 - 0.14 * widen + pxOff, 0.158 + drift1), 0.047, t, 1.00, 0.18, 0.76, true);
                // Clock 2 (Medium — Right corner-middle, cleanly clear below diamond counter & outside right Black Hole swirls)
                sky += renderSkyClock(p, float2( 0.206 + 0.15 * widen + pxOff, 0.148 + drift2), 0.041, t, 0.78, 0.62, 0.68, true);
                // Clock 3 (Small — Upper-Right corner-mid accent, tucked cleanly between BEST 32 and diamond counter)
                sky += renderSkyClock(p, float2( 0.118 + 0.08 * widen + pxOff, 0.222 + drift3), 0.025, t, 1.35, 0.87, 0.60, false);

                sky = ACESFilm(sky * 1.10);
                return half4(sky, 1.0);
            }
            ENDCG
        }
    }
}
