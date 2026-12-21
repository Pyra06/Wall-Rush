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
                // Mode 3: Living 3D Pleated Canyon Aurora Borealis Curtains rippling right through the alien atmosphere!
                // Mode 4: Horizon Valley Fog Bank + Live Spaceship Landing Downwash Wind-Burst Shockwaves (hides horizon gap seamlessly!)
                if (_Mode > 3.5)
                {
                    float2 uv = i.uv;
                    float t = _Time.y;
                    // Smooth horizontal & vertical soft envelope -> ZERO hard quad border lines ever!
                    float edgeX = smoothstep(0.0, 0.16, uv.x) * (1.0 - smoothstep(0.84, 1.0, uv.x));
                    float baseFade = smoothstep(0.0, 0.22, uv.y);
                    float topFade  = 1.0 - smoothstep(0.46, 0.98, uv.y);

                    // 1) Continuous silky drifting emerald-obsidian valley fog hugging the horizon seam
                    float fogDrift1 = vnoise(float2(uv.x * 9.5 + t * 0.14, uv.y * 4.2 - t * 0.08));
                    float fogDrift2 = vnoise(float2(uv.x * 18.0 - t * 0.22, uv.y * 7.5 + 3.1));
                    float fogCloud  = (0.48 + 0.52 * fogDrift1) * (0.65 + 0.35 * fogDrift2);
                    float seamBand  = baseFade * (1.0 - smoothstep(0.32, 0.78, uv.y)) * fogCloud;

                    // 2) Live Spaceship Tractor-Beam Landing Downwash Plume & Radial Outward Wind-Burst Waves!
                    //    Tracks _BeamX live as the Mothership sweeps left & right across the horizon!
                    float beamU = 0.5 + _BeamX * 0.125;
                    float dx = uv.x - beamU;
                    float adx = abs(dx);
                    float sgn = dx >= 0.0 ? 1.0 : -1.0;

                    // Pressurized mist billowing OUTWARD left & right away from the touchdown point!
                    float outFlow1 = vnoise(float2(adx * 22.0 - t * 1.45, uv.y * 6.5 - t * 0.24));
                    float outFlow2 = vnoise(float2(adx * 36.0 - t * 2.10, uv.y * 11.0 + 1.7));
                    float plumeEnv = exp(-adx * adx * 42.0) * smoothstep(0.02, 0.26, uv.y) * topFade;
                    float downwash = plumeEnv * (0.42 + 0.58 * outFlow1) * (0.62 + 0.38 * outFlow2);

                    // Concentric expanding ground-skimming wind-burst shockwave crests racing outward from the landing beam!
                    float wavePhase = frac(adx * 5.2 - t * 0.52);
                    float burstCrest = exp(-pow((wavePhase - 0.32) * 7.5, 2.0)) * smoothstep(0.01, 0.05, adx) * exp(-adx * 6.5);
                    float burstY = exp(-pow((uv.y - 0.24 - adx * 0.28) * 6.0, 2.0));
                    float windBurst = burstCrest * burstY * (0.55 + 0.45 * outFlow1);

                    // Soft luminous center touchdown hotspot where the emerald beam strikes the valley mist
                    float touchdown = exp(-adx * adx * 95.0) * exp(-pow((uv.y - 0.22) * 5.0, 2.0));

                    half3 fogCol   = lerp(half3(0.04, 0.22, 0.17), _Tint.rgb * 0.52, fogDrift1 * 0.55);
                    half3 plumeCol = lerp(_Tint.rgb * 0.85, _Accent.rgb, smoothstep(0.0, 0.55, uv.y) * 0.55);
                    half3 col = fogCol * seamBand * 0.72
                              + plumeCol * (downwash * 0.92 + windBurst * 1.15)
                              + half3(0.76, 1.0, 0.90) * touchdown * 0.58;
                    half alpha = (seamBand * 0.64 + downwash * 0.72 + windBurst * 0.68 + touchdown * 0.52) * edgeX * _Strength * (0.94 + 0.08 * _Beat);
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
                    float shimmer = 0.62 + 0.38 * vnoise(float2(uv.x * 9.0 - t * 0.22, uv.y * 4.5 - t * 0.36));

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
                    float rayNoise = vnoise(float2(u * 13.0 + sin(v * 2.8 + t * 0.40) * 0.34, v * 2.8 - t * 0.95));
                    float rays = smoothstep(0.28, 0.86, rayNoise) * 0.44;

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
                float zFlow = (w.z + _Travel * 0.42) * 0.075;
                float n1 = vnoise(float2(w.x * 0.42 + sin(zFlow * 1.4 + t * 0.35) * 0.65, zFlow));
                float n2 = vnoise(float2(w.x * 0.68 - cos(zFlow * 1.1 - t * 0.28) * 0.55, zFlow * 1.35 + 4.1));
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
