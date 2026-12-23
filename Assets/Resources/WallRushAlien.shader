// Theme (5) Alien World — Signature Living Emerald-Green & Violet Aurora Borealis Shader:
//   _Mode == 0 : Obsidian-Emerald Aurora Highway VFX (ZERO moving road circle!):
//                - Silky dominant emerald-green & aqua Aurora Borealis reflections with subtle violet shimmer
//                - Live Mothership-tracked far horizon tractor-beam bounce light (_BeamX)
//                - Sleek glowing alien emerald-green curb conduit rails with subtle violet pulses
//   _Mode == 2 : Volumetric Alien Emerald-Green Tractor Beam with delicate violet outer rim & rising plasma waves
//   _Mode == 3 : Living 3D Pleated Canyon Aurora Borealis Curtains undulating right through the 3D canyon airspace!
Shader "WallRush/Alien Atmosphere"
{
    Properties
    {
        _Tint ("Primary alien emerald tint", Color) = (0.20, 1.0, 0.52, 1)
        _Accent ("Secondary violet/aqua accent", Color) = (0.56, 0.28, 1.0, 1)
        _Violet ("Upper aurora shimmer accent", Color) = (0.16, 0.95, 0.86, 1)
        _Strength ("Strength", Float) = 0.30
        _Travel ("Travel", Float) = 0
        _Beat ("Beat pulse", Float) = 0
        _BeamX ("Mothership beam X (-1..1)", Float) = 0
        _Mode ("Mode (0=road aurora, 2=tractor beam, 3=3D canyon aurora curtains)", Float) = 0
        [HideInInspector] _SrcBlend ("SrcBlend", Float) = 5
        [HideInInspector] _DstBlend ("DstBlend", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend [_SrcBlend] [_DstBlend]
        ZWrite Off
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            half4 _Tint, _Accent, _Violet;
            float _Strength, _Travel, _Beat, _BeamX, _Mode;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                float2 uv : TEXCOORD1;
                half3 normalW : TEXCOORD2;
            };

            float hash11(float p)
            {
                p = frac(p * 0.1031);
                p *= p + 33.33;
                p *= p + p;
                return frac(p);
            }

            // C-infinity smooth organic wave noise: ZERO floor(), ZERO frac(), ZERO integer lattice ->
            // completely eliminates mobile Vulkan/Adreno rectangular smoke cards and grid blocks!
            float smoothWave(float2 p)
            {
                float a = sin(p.x * 1.13 + sin(p.y * 0.87 + 0.6)) * cos(p.y * 1.07 + cos(p.x * 0.79 - 0.4));
                float b = sin((p.x * 0.80 - p.y * 0.60) * 1.41 + 1.7) * cos((p.x * 0.60 + p.y * 0.80) * 1.33 - 1.1);
                return 0.5 + 0.30 * a + 0.20 * b;
            }

            float organicFbm(float2 p)
            {
                const float2x2 rot = float2x2(0.80, -0.60, 0.60, 0.80);
                float s = smoothWave(p) * 0.55;
                p = mul(rot, p) * 1.94 + float2(3.1, 1.7);
                s += smoothWave(p) * 0.29;
                p = mul(rot, p) * 2.05 + float2(1.9, 4.3);
                s += smoothWave(p) * 0.16;
                return saturate(s);
            }

            v2f vert(float4 v : POSITION, float2 uv : TEXCOORD0, float3 n : NORMAL)
            {
                v2f o;
                float3 w = mul(unity_ObjectToWorld, v).xyz;
                o.pos = UnityWorldToClipPos(w);
                o.world = w;
                o.uv = uv;
                o.normalW = normalize(mul((float3x3)unity_ObjectToWorld, n));
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                // Mode 4: Silky C-Infinity Horizon Valley Mist & Live Spaceship Landing Downwash (ZERO rectangular cards!)
                if (_Mode > 3.5)
                {
                    float2 uv = i.uv;
                    float t = _Time.y;
                    // Generous feathered quad borders so edges are 100% invisible
                    float edgeX = smoothstep(0.04, 0.24, uv.x) * (1.0 - smoothstep(0.76, 0.96, uv.x));
                    float baseFade = smoothstep(0.03, 0.30, uv.y);
                    float topFade  = 1.0 - smoothstep(0.38, 0.92, uv.y);

                    // 1) Continuous silky drifting emerald-obsidian valley fog hugging the horizon seam
                    float2 fUV = float2(uv.x * 14.0 + t * 0.22, uv.y * 6.5 - t * 0.12);
                    float fogDrift1 = organicFbm(fUV);
                    float fogDrift2 = organicFbm(float2(uv.x * 22.0 - t * 0.30, uv.y * 10.0 + 3.1) + (fogDrift1 - 0.5) * 1.1);
                    float fogCloud  = (0.50 + 0.50 * fogDrift1) * (0.68 + 0.32 * fogDrift2);
                    float seamBand  = baseFade * (1.0 - smoothstep(0.32, 0.76, uv.y)) * fogCloud;

                    // 2) Live Spaceship Tractor-Beam Landing Downwash Plume & Smooth Radial Outward Mist Waves!
                    float beamU = 0.5 + _BeamX * 0.125;
                    float dx = uv.x - beamU;
                    // Smooth radial distance avoids any sharp vertical kink directly under the UFO beam
                    float adx = sqrt(dx * dx + 0.0012);

                    // Silky domain-warped mist billowing smoothly outward left & right away from the touchdown point
                    float2 flowP = float2(adx * 24.0 - t * 1.85, uv.y * 8.5 - t * 0.32);
                    float warp = (organicFbm(flowP * 0.65 + float2(2.3, 1.1)) - 0.5) * 1.45;
                    float outFlow1 = organicFbm(flowP + float2(warp, warp * 0.65));
                    float outFlow2 = smoothWave(float2(adx * 34.0 - t * 2.55, uv.y * 12.0 + 1.7) + warp);
                    float plumeEnv = exp(-dx * dx * 40.0) * smoothstep(0.03, 0.28, uv.y) * topFade;
                    float downwash = plumeEnv * (0.46 + 0.54 * outFlow1) * (0.68 + 0.32 * outFlow2);

                    // Smooth, soft expanding ground-skimming wind-burst mist ripples racing outward from the beam
                    float wavePhase = 0.5 + 0.5 * sin(adx * 28.0 - t * 3.1 + warp * 1.6);
                    float burstCrest = pow(wavePhase, 2.2) * smoothstep(0.015, 0.075, adx) * exp(-adx * 6.8);
                    float burstY = exp(-pow((uv.y - 0.28 - adx * 0.24) * 5.2, 2.0)) * baseFade * topFade;
                    float windBurst = burstCrest * burstY * (0.55 + 0.45 * outFlow1) * 0.75;

                    // Soft luminous center touchdown hotspot where the emerald beam strikes the valley mist
                    float touchdown = exp(-dx * dx * 90.0) * exp(-pow((uv.y - 0.26) * 4.8, 2.0)) * baseFade * topFade;

                    half3 fogCol   = lerp(half3(0.04, 0.22, 0.17), _Tint.rgb * 0.52, fogDrift1 * 0.55);
                    half3 plumeCol = lerp(_Tint.rgb * 0.85, _Accent.rgb, smoothstep(0.0, 0.55, uv.y) * 0.55);
                    half3 col = fogCol * seamBand * 0.72
                              + plumeCol * (downwash * 0.90 + windBurst * 1.05)
                              + half3(0.76, 1.0, 0.90) * touchdown * 0.54;
                    half alpha = (seamBand * 0.62 + downwash * 0.70 + windBurst * 0.58 + touchdown * 0.50) * edgeX * _Strength * (0.94 + 0.08 * _Beat);
                    return half4(col, saturate(alpha));
                }

                // Mode 3: High-altitude sky-canopy Aurora Borealis drapes (strictly ABOVE ground & huts, pure emerald-lime -> mint-aqua!)
                if (_Mode > 2.5)
                {
                    float2 uv = i.uv;
                    float t = _Time.y;
                    float seed = i.world.x * 0.37 + i.world.z * 0.13;

                    // Mathematical ground-clearance guard: completely zero below world Y = 5.5 so curtains NEVER cut the terrain!
                    half skyClear = smoothstep(5.5, 9.5, i.world.y);
                    float edgeX = smoothstep(0.0, 0.28, uv.x) * (1.0 - smoothstep(0.72, 1.0, uv.x));
                    float hemY = 0.28 + 0.09 * sin(uv.x * 6.0 + t * 0.68 + seed) + 0.04 * cos(uv.x * 11.0 - t * 0.48);
                    float d = uv.y - hemY;
                    float drape = smoothstep(-0.04, 0.14, d) * exp(-max(0.0, d) * 3.4) * smoothstep(0.0, 0.28, uv.y) * (1.0 - smoothstep(0.82, 1.0, uv.y));

                    float pleats = 0.35 + 0.65 * pow(0.5 + 0.5 * sin(uv.x * 20.0 + sin(uv.x * 5.5 + t * 0.50 + seed) * 2.0 - t * 1.05), 1.8);
                    float shimmer = 0.62 + 0.38 * organicFbm(float2(uv.x * 10.0 - t * 0.28, uv.y * 5.5 - t * 0.42));

                    // Pure Alien Emerald-Green -> Electric Mint -> Luminous Aqua-Teal (ZERO purple!)
                    half3 col = lerp(_Tint.rgb, _Accent.rgb, smoothstep(0.02, 0.28, d));
                    col = lerp(col, _Violet.rgb, smoothstep(0.22, 0.54, d) * 0.72);
                    half alpha = drape * pleats * shimmer * edgeX * skyClear * _Strength * (0.92 + 0.08 * _Beat);
                    return half4(col, saturate(alpha));
                }

                // Mode 2: Pure Alien Emerald-Green Volumetric Tractor Beam with silky mint-aqua edge (ZERO purple!)
                if (_Mode > 1.5)
                {
                    float u = i.uv.x;
                    float v = i.uv.y;
                    float t = _Time.y;

                    float3 viewDir = normalize(_WorldSpaceCameraPos - i.world);
                    float ndv = abs(dot(normalize(i.normalW), viewDir));
                    float fresnel = pow(saturate(ndv), 1.48);

                    float vertFade = smoothstep(0.0, 0.28, v) * (1.0 - smoothstep(0.92, 1.0, v));
                    float coreBoost = smoothstep(0.46, 0.95, v) * 0.62;

                    float ringPhase = v * 3.6 - t * 1.08;
                    float rings = pow(0.5 + 0.5 * sin(ringPhase * 6.2831853), 3.0) * 0.22;
                    float rayNoise = smoothWave(float2(u * 18.84955 + sin(v * 2.8 + t * 0.40) * 0.45, v * 4.2 - t * 1.25));
                    float rays = smoothstep(0.26, 0.86, rayNoise) * 0.44;

                    float edgeSoft = smoothstep(0.68, 0.14, ndv);
                    half3 col = lerp(_Tint.rgb, _Accent.rgb, saturate(edgeSoft * 0.38));
                    col = lerp(col, half3(0.88, 1.0, 0.94), coreBoost * 0.52 + rings * 0.24);
                    half alpha = fresnel * vertFade * (0.34 + coreBoost * 0.42 + rings + rays * 0.34) * _Strength;
                    return half4(col, saturate(alpha));
                }

                // Mode 0: Obsidian-Emerald Aurora Highway VFX (ZERO moving road circle! Dominant emerald-aqua aurora + subtle violet shimmer!)
                float3 w = i.world;
                half edgeFade = 1.0 - smoothstep(2.90, 3.12, abs(w.x));
                half nearFade = smoothstep(-51.0, -43.5, w.z);
                half farFade  = 1.0 - smoothstep(10.0, 16.5, w.z);
                half mask = edgeFade * nearFade * farFade;
                if (mask < 0.002) return half4(0, 0, 0, 0);

                float t = _Time.y;

                // 1) Live Mothership Tractor-Beam Reflection gliding left/right across the far horizon!
                float beamTrackX = _BeamX * 1.95;
                float dxBeam = w.x - beamTrackX;
                half horizonGlow = smoothstep(-16.0, 10.5, w.z) * exp(-dxBeam * dxBeam * 0.22) * 0.82;

                // 2) Flowing Emerald-Green & Aqua Aurora Borealis sheen reflecting softly across the obsidian road!
                float zFlow = (w.z + _Travel * 0.42) * 0.095;
                float n1 = organicFbm(float2(w.x * 0.55 + sin(zFlow * 1.4 + t * 0.35) * 0.65, zFlow));
                float n2 = organicFbm(float2(w.x * 0.88 - cos(zFlow * 1.1 - t * 0.28) * 0.55, zFlow * 1.35 + 4.1));
                half centerRoad = exp(-w.x * w.x * 0.14);
                half auroraGreen  = smoothstep(0.42, 0.84, n1) * centerRoad * 0.70;
                half auroraViolet = smoothstep(0.56, 0.92, n2) * centerRoad * 0.32;

                // 3) Sleek Alien Emerald-Green Star-Conduit Rails (with subtle violet accent pulses) hugging ONLY outer curbs!
                half shoulderBand = smoothstep(2.62, 2.86, abs(w.x)) * (1.0 - smoothstep(3.01, 3.12, abs(w.x)));
                half conduit = 0.0;
                half conduitMix = 0.0;
                if (shoulderBand > 0.01)
                {
                    float rail = exp(-pow((abs(w.x) - 2.94) * 19.0, 2.0));
                    float subRail = exp(-pow((abs(w.x) - 2.79) * 22.0, 2.0)) * 0.55;
                    float zPacket = (w.z + _Travel) * 0.14;
                    float seg = floor(zPacket);
                    float fz = frac(zPacket);
                    float pulse = smoothstep(0.0, 0.25, fz) * (1.0 - smoothstep(0.58, 1.0, fz)) * (0.48 + 0.52 * step(0.32, hash11(seg * 3.17)));
                    conduitMix = smoothstep(0.45, 0.95, 0.5 + 0.5 * sin(zPacket * 1.2 - t * 1.6));
                    conduit = shoulderBand * (rail * (0.34 + 0.66 * pulse) + subRail * pulse);
                }

                half3 horizonCol = lerp(_Tint.rgb, _Violet.rgb, smoothstep(0.4, 2.4, abs(dxBeam)) * 0.45);
                half3 conduitCol = lerp(_Tint.rgb, _Accent.rgb, conduitMix * 0.36);
                half3 col = horizonCol * horizonGlow
                          + lerp(_Tint.rgb, _Violet.rgb, 0.32) * auroraGreen * 0.86
                          + _Accent.rgb * auroraViolet * 0.72
                          + conduitCol * conduit * 0.94;
                half alpha = (horizonGlow + (auroraGreen + auroraViolet) * 0.66 + conduit * 0.88) * _Strength * (0.94 + 0.08 * _Beat) * mask;
                return half4(col, saturate(alpha));
            }
            ENDCG
        }
    }
}
