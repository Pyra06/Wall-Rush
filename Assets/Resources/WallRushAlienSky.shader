// Theme (5) Alien World (Xeno Sanctuary / First Contact) — Full Procedural Cosmic Alien Night Sky:
//   - Deep multi-depth twinkling cosmos (3 parallax star scales + subtle diffraction hero stars + occasional shooting meteors)
//   - Lush flowing emerald-teal & cosmic-indigo nebula rifts
//   - Luminous ringed turquoise-violet alien gas-giant planet (upper-left open sky, cleanly clear of HUD & Mothership)
//     and smaller glowing crescent alien moon (upper-right open sky)
//   - Silky undulating multi-curtain emerald-cyan-violet Aurora Borealis draping seamlessly across the night sky
//     behind the restored Background(5) parallax jungle silhouettes, spiral sanctuary huts & 3D Alien Mothership!
Shader "WallRush/Alien Sky"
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
                p = frac(p * float2(0.3183099, 0.3678794) + 0.1);
                p += dot(p, p.yx + 19.19);
                return frac(p.x * p.y);
            }

            // C-infinity smooth organic noise: ZERO floor(), ZERO frac(), ZERO integer grid ->
            // completely eliminates rectangular checkerboard blocks in the Alien Aurora & Nebula on mobile GPUs!
            float smoothWave(float2 p)
            {
                float a = sin(p.x * 1.13 + sin(p.y * 0.87 + 0.6)) * cos(p.y * 1.07 + cos(p.x * 0.79 - 0.4));
                float b = sin((p.x * 0.80 - p.y * 0.60) * 1.41 + 1.7) * cos((p.x * 0.60 + p.y * 0.80) * 1.33 - 1.1);
                return 0.5 + 0.30 * a + 0.20 * b;
            }

            float fbm(float2 p)
            {
                const float2x2 rot = float2x2(0.80, -0.60, 0.60, 0.80);
                float s = smoothWave(p) * 0.54;
                p = mul(rot, p) * 1.92 + float2(3.1, 1.7);
                s += smoothWave(p) * 0.28;
                p = mul(rot, p) * 2.04 + float2(1.9, 4.3);
                s += smoothWave(p) * 0.145;
                p = mul(rot, p) * 2.11 + float2(5.2, 2.6);
                s += smoothWave(p) * 0.07;
                return saturate(s / 1.035);
            }

            half3 ACESFilm(half3 x)
            {
                return saturate((x * (2.51 * x + 0.03)) / (x * (2.43 * x + 0.59) + 0.14));
            }

            half3 starLayer(float2 uv, float density, float t)
            {
                float2 cell = uv * density;
                float3 p = frac(floor(cell).xyx * float3(0.1031, 0.1030, 0.0973));
                p += dot(p, p.yzx + 33.33);
                float3 seed = frac((p.xxy + p.yzz) * p.zyx);
                float2 q = frac(cell) - 0.5 + 0.74 * (seed.xy - 0.5);
                float r = dot(q, q);
                float core = saturate(1.0 - 1050.0 * r);
                // Delicate 4-point sparkle on the brightest ~7% hero stars
                float flare = saturate(1.0 - 85.0 * r - 125.0 * min(abs(q.x), abs(q.y))) * step(0.935, seed.z);
                float twinkle = 0.56 + 0.44 * sin(t * (1.2 + seed.y * 2.1) + seed.x * 42.0);
                float bri = (core * 1.35 + flare * 1.10) * seed.z * seed.z * twinkle;
                // Natural star temperature variation: crisp aqua-white, pale ice-blue, occasional warm gold
                half3 tint = lerp(half3(0.72, 0.96, 1.00), half3(1.00, 0.95, 0.78), step(0.76, seed.x));
                tint = lerp(tint, half3(0.68, 1.00, 0.86), step(0.86, seed.y));
                return tint * bri;
            }

            // Shooting star streaking softly across the upper sky every ~5.5 seconds
            half shootingStar(float2 p, float t)
            {
                float cyc = floor(t / 5.5);
                float ft  = frac(t / 5.5);
                if (ft > 0.22) return 0.0;
                float u = ft / 0.22;
                float s1 = hash21(float2(cyc, 1.7));
                float s2 = hash21(float2(cyc, 9.3));
                float dirX = s1 > 0.5 ? 1.0 : -1.0;
                float2 start = float2((s1 - 0.5) * 0.42 - dirX * 0.12, 0.24 + s2 * 0.12);
                float2 vel = float2(dirX * 0.24, -0.09);
                float2 head = start + vel * u;
                float2 tail = head - vel * 0.18;
                float2 pa = p - tail, ba = head - tail;
                float h = saturate(dot(pa, ba) / max(1e-5, dot(ba, ba)));
                float d = length(pa - ba * h);
                float env = smoothstep(0.0, 0.15, u) * (1.0 - smoothstep(0.55, 1.0, u));
                return exp(-d * 520.0) * pow(h, 2.2) * env * 1.35;
            }

            // Luminous banded alien gas-giant planet with tilted icy-gold rings (cleanly layered front & back!)
            half3 renderRingedPlanet(float2 p, float2 center, float rad, float t, half3 skyBg, out half occ)
            {
                float2 d = p - center;
                float r = length(d) / rad;
                occ = 0.0;
                if (r > 3.2) return half3(0, 0, 0);

                // Tilt rings by -22 degrees so they sweep gracefully across the sky
                float ca = 0.9272, sa = -0.3746;
                float2 rp = float2(d.x * ca - d.y * sa, d.x * sa + d.y * ca) / rad;
                float2 ringEll = float2(rp.x, rp.y * 3.45);
                float rr = length(ringEll);

                // Multi-band planetary rings with subtle Cassini-style gap (alien emerald-aqua to subtle violet)
                float ringBand = smoothstep(1.26, 1.36, rr) * (1.0 - smoothstep(2.26, 2.40, rr));
                float gap = 1.0 - 0.62 * exp(-pow((rr - 1.84) * 18.0, 2.0));
                float striations = 0.65 + 0.35 * sin(rr * 34.0) * cos(rr * 13.0);
                half3 ringCol = lerp(half3(0.24, 0.96, 0.68), half3(0.68, 0.44, 0.96), smoothstep(1.52, 2.30, rr) * 0.62);
                half ringAlpha = ringBand * gap * striations * 0.54;

                // Planet sphere with atmospheric bands, deep night terminator & bright cyan-lime sunlit crescent rim
                half3 outCol = half3(0, 0, 0);
                half atmosHalo = exp(-max(0.0, r - 0.96) * 5.2) * 0.24;
                outCol += half3(0.14, 0.72, 0.78) * atmosHalo;

                // Back half of ring (rp.y > 0 lies behind the planet upper hemisphere)
                if (rp.y > 0.0)
                {
                    float backFade = smoothstep(0.96, 1.04, r);
                    outCol += ringCol * ringAlpha * backFade;
                }

                if (r < 1.02)
                {
                    float aa = smoothstep(1.02, 0.96, r);
                    float z = sqrt(max(0.0, 1.0 - min(r * r, 0.999)));
                    float3 n = float3(d / rad, z);
                    float3 lightDir = normalize(float3(0.62, 0.48, 0.62));
                    float ndl = saturate(dot(n, lightDir));
                    // Atmospheric cloud bands along tilted latitude
                    float lat = rp.y * 5.5 + 0.32 * fbm(rp * 3.8 + float2(t * 0.015, 0.0));
                    float band = 0.5 + 0.5 * sin(lat * 3.8);
                    half3 dayCol = lerp(half3(0.06, 0.46, 0.38), half3(0.22, 0.94, 0.66), band);
                    dayCol = lerp(dayCol, half3(0.14, 0.72, 0.52), smoothstep(0.55, 0.96, abs(rp.y)) * 0.42);
                    half3 nightCol = skyBg * 0.72 + half3(0.010, 0.036, 0.056);
                    float fresnel = pow(1.0 - z, 3.0);
                    half3 surf = lerp(nightCol, dayCol, smoothstep(0.02, 0.78, ndl));
                    surf += half3(0.38, 0.98, 0.92) * fresnel * (0.24 + 0.76 * ndl);
                    outCol = lerp(outCol, surf, aa);
                    occ = aa * 0.88;
                }

                // Front half of ring (rp.y <= 0 sweeps cleanly across the front of the planet!)
                if (rp.y <= 0.0)
                {
                    // Subtle planet shadow on the far-left ring edge
                    float shadow = smoothstep(-1.15, -0.25, rp.x);
                    outCol += ringCol * ringAlpha * (0.38 + 0.62 * shadow);
                }

                return outCol;
            }

            // Delicate glowing crescent alien moon in upper-right open sky
            half3 renderCrescentMoon(float2 p, float2 center, float rad, half3 skyBg, out half occ)
            {
                float2 d = (p - center) / rad;
                float r = length(d);
                occ = 0.0;
                if (r > 2.4) return half3(0, 0, 0);
                half halo = exp(-max(0.0, r - 0.92) * 4.5) * 0.22;
                half3 outCol = half3(0.46, 0.94, 0.76) * halo;
                if (r < 1.04)
                {
                    float aa = smoothstep(1.04, 0.95, r);
                    float z = sqrt(max(0.0, 1.0 - min(r * r, 0.999)));
                    float3 n = float3(d, z);
                    float ndl = saturate(dot(n, normalize(float3(-0.88, 0.34, 0.28))));
                    float craters = fbm(d * 5.2 + 2.3);
                    half3 lit = lerp(half3(0.56, 0.96, 0.88), half3(0.94, 1.00, 0.90), craters) * (0.90 + 0.10 * ndl);
                    half3 dark = skyBg * 0.92;
                    half3 surf = lerp(dark, lit, smoothstep(0.32, 0.62, ndl));
                    surf += half3(0.54, 1.00, 0.88) * pow(1.0 - z, 3.4) * (0.04 + 0.86 * smoothstep(0.28, 0.62, ndl));
                    outCol = lerp(outCol, surf, aa);
                    occ = aa * 0.92;
                }
                return outCol;
            }

            half4 frag(v2f i) : SV_Target
            {
                float3 ray = normalize(i.ray);
                float2 p = ray.xy;
                float t = _Seconds;

                // 1) Deep velvety Obsidian-Black & Nocturnal Emerald cosmic sky (dark, crisp, unmistakable emerald-alien mood!)
                half3 horizonCol = half3(0.008, 0.058, 0.052);
                half3 midCol     = half3(0.003, 0.022, 0.032);
                half3 zenithCol  = half3(0.002, 0.006, 0.012);
                half3 sky = lerp(horizonCol, midCol, smoothstep(-0.06, 0.13, p.y));
                sky = lerp(sky, zenithCol, smoothstep(0.11, 0.34, p.y));

                // 2) Flowing pure emerald-teal cosmic nebula rifts (ZERO purple!)
                float2 nebUV = p + float2(_ParallaxX * 0.016, 0.0);
                float n1 = fbm(nebUV * float2(3.8, 5.2) + float2(t * 0.005, -t * 0.002));
                float n2 = fbm(nebUV * float2(7.4, 9.6) - float2(t * 0.008, 3.4));
                half nebMask = smoothstep(-0.02, 0.28, p.y);
                sky += half3(0.008, 0.072, 0.048) * smoothstep(0.34, 0.78, n1) * nebMask * (0.55 + 0.45 * n2);
                sky += half3(0.012, 0.056, 0.054) * smoothstep(0.48, 0.88, n2) * smoothstep(0.10, 0.34, p.y) * 0.45;

                // 3) Crisp multi-scale twinkling cosmic starfield + occasional shooting star
                float2 starP = p + float2(_ParallaxX * 0.024, 0.0);
                half3 stars = starLayer(starP, 28.0, t * 1.4)
                            + 0.72 * starLayer(starP + 1.43, 60.0, t * 2.1)
                            + 0.38 * starLayer(starP + 3.17, 112.0, t * 2.8);
                half starUp = smoothstep(-0.02, 0.08, p.y);
                sky += stars * starUp * 1.32;
                sky += half3(0.80, 1.00, 0.94) * shootingStar(starP, t) * starUp;

                // 4) Ringed Alien Gas Giant (upper-left) & Sharp Crescent Moon (upper-right) — cleanly BELOW Pause/Diamonds HUD!
                float widen = saturate((rcp(abs(UNITY_MATRIX_P._m11)) - 0.57735) * 3.5);
                float pxOff = _ParallaxX * 0.032;
                half pOcc, mOcc;
                half3 planetCol = renderRingedPlanet(p, float2(-0.148 - 0.14 * widen + pxOff, 0.168), 0.031, t, sky, pOcc);
                sky = sky * (1.0 - pOcc) + planetCol;
                half3 moonCol = renderCrescentMoon(p, float2(0.162 + 0.14 * widen + pxOff, 0.172), 0.017, sky, mOcc);
                sky = sky * (1.0 - mOcc) + moonCol;

                // 5) Silky Pure Alien Emerald-Green & Electric Mint Aurora Borealis soaring high ABOVE the huts & Mothership!
                float ax = p.x + _ParallaxX * 0.028;
                float aEdge = 1.0 - smoothstep(0.44, 0.74, abs(ax));
                float aBand = smoothstep(0.09, 0.16, p.y) * (1.0 - smoothstep(0.31, 0.42, p.y));

                // Curtain 1: vivid alien emerald-lime -> electric mint-aqua ribbon
                float c1Y = 0.145 + 0.028 * sin(ax * 5.8 + t * 0.28) + 0.014 * cos(ax * 12.0 - t * 0.36);
                float d1 = p.y - c1Y;
                float drape1 = smoothstep(-0.014, 0.006, d1) * exp(-max(0.0, d1) * 20.5);
                float pleats1 = 0.28 + 0.72 * pow(0.5 + 0.5 * sin(ax * 42.0 + sin(ax * 9.5 + t * 0.34) * 2.4 - t * 0.58), 2.4);
                float fine1 = 0.62 + 0.38 * fbm(float2(ax * 18.0 - t * 0.24, p.y * 11.0 - t * 0.16));
                float a1 = drape1 * pleats1 * fine1;

                // Curtain 2: higher secondary emerald-jade -> soft aqua aurora veil (ZERO purple!)
                float c2Y = 0.205 + 0.024 * cos(ax * 4.8 - t * 0.24 + 1.6) + 0.012 * sin(ax * 10.5 + t * 0.30);
                float d2 = p.y - c2Y;
                float drape2 = smoothstep(-0.012, 0.006, d2) * exp(-max(0.0, d2) * 22.0);
                float pleats2 = 0.24 + 0.76 * pow(0.5 + 0.5 * sin(ax * 36.0 - cos(ax * 8.0 - t * 0.30) * 2.0 + t * 0.50), 2.4);
                float a2 = drape2 * pleats2 * 0.72;

                // 100% Pure Alien Emerald-Green -> Electric Mint -> Soft Sea-Jade Aurora Borealis!
                half3 aCol1 = lerp(half3(0.22, 1.00, 0.42), half3(0.10, 0.94, 0.72), smoothstep(0.0, 0.055, d1));
                aCol1 = lerp(aCol1, half3(0.16, 0.78, 0.68), smoothstep(0.055, 0.115, d1) * 0.70);
                half3 aCol2 = lerp(half3(0.28, 0.98, 0.56), half3(0.10, 0.82, 0.74), smoothstep(0.020, 0.075, d2) * 0.80);
                sky += (aCol1 * a1 + aCol2 * a2) * aEdge * aBand * (0.44 + 0.05 * _Beat);

                // 6) Clean subtle emerald horizon atmosphere behind the Mothership & sanctuary huts (never washes out the huts!)
                float2 ufoCenter = float2(_ParallaxX * 0.035, 0.055);
                float rUfo = length((p - ufoCenter) * float2(1.0, 1.35));
                sky += half3(0.06, 0.28, 0.18) * exp(-rUfo * 7.8) * (0.20 + 0.04 * _Beat);

                sky = ACESFilm(sky * 1.12);
                return half4(sky, 1.0);
            }
            ENDCG
        }
    }
}
