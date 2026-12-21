// Theme (3) Pirate Cove — Twilight Harbor Atmosphere, Lighthouse Beam, Fire Torches, Jolly Roger Flags & Starry Sky:
//   _Mode == 1 : Volumetric Rotating Golden 3D Lighthouse Searchlight Cone (mounted dead-on lighthouse lantern room!)
//   _Mode == 2 : Seamless Twilight Coastal Sea-Mist & Harbor Fog Bank melting beach into ocean & Skull Cave base
//   _Mode == 3 : Live Animated Turbulent Pirate Boardwalk Fire Torch Flame (seated inside wrought-iron fire baskets!)
//   _Mode == 4 : GPU Cloth-Billowing Textured Tattered Jolly Roger Skull-and-Crossbones Pirate Flags!
//   _Mode == 5 : Living Multi-Depth Twinkling Twilight Starfield & Rare Shooting Star (layered cleanly behind Harvest Moon!)
//   _Mode == 6 : Clean Harvest Moon Mask (keeps 100% of 7@2x.png Moon & soft lunar halo, trims static pink sticker dots!)
//   _Mode == 7 : Glowing Skull Cave Archway Doorway Shine & Subtle Cavern Light Rays on 2@2x.png!
//   _Mode == 8 : Clean Island-Only Mask on Asset 31@2x.png (hides static ship so living ships sail freely across the sea!)
//   _Mode == 9 : Subtle Wet Road Raindrop Impact Ripples (tiny cool moonlit splash rings on dark road — ZERO light glare!)
//   _Mode == 10: Subtle Distant Sea Sheet-Lightning Glow & Occasional Forked Horizon Bolt behind mountains & ships!
Shader "WallRush/Pirate Atmosphere"
{
    Properties
    {
        _MainTex ("Flag / Moon Texture", 2D) = "white" {}
        _Tint ("Primary warm amber/gold tint", Color) = (1.0, 0.62, 0.22, 1)
        _Accent ("Secondary moonlit cream/fire accent", Color) = (1.0, 0.88, 0.56, 1)
        _MistColor ("Twilight sea-mist / distance fog color", Color) = (0.33, 0.14, 0.25, 1)
        _Strength ("Strength", Float) = 0.62
        _Travel ("Travel", Float) = 0
        _Beat ("Beat pulse", Float) = 0
        _ParallaxX ("Starfield parallax X", Float) = 0
        _Mode ("Mode (1=lighthouse, 2=sea-mist, 3=torch flame, 4=jolly roger flag, 5=twinkling stars, 6=moon mask)", Float) = 1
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
            #include "CitadelDistance.cginc"

            sampler2D _MainTex;
            half4 _Tint, _Accent, _MistColor;
            float _Strength, _Travel, _Beat, _ParallaxX, _Mode;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                float2 uv : TEXCOORD1;
                half3 normalW : TEXCOORD2;
                float4 extra : TEXCOORD3; // x = per-instance seed, y = cloth shade, z = fog factor, w = viewZ
            };

            float hash21(float2 p)
            {
                p = frac(p * float2(127.1, 311.7));
                p += dot(p, p + 41.3);
                return frac(p.x * p.y);
            }

            float2 hash22(float2 p)
            {
                float n = sin(dot(p, float2(41.0, 289.0)));
                return frac(float2(262144.0, 32768.0) * n);
            }

            float vnoise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(hash21(i), hash21(i + float2(1, 0)), f.x),
                            lerp(hash21(i + float2(0, 1)), hash21(i + float2(1, 1)), f.x), f.y);
            }

            // Sharp piecewise-linear jagged 1D noise for crisp forked lightning (no curvy S-bends!)
            float jnoise(float x, float seed)
            {
                float i = floor(x), f = frac(x);
                return lerp(hash21(float2(i, seed)), hash21(float2(i + 1.0, seed)), f);
            }

            // Crisp single-cell twinkling star layer (returns intensity + color warmth in y)
            float2 starLayer(float2 p, float scale, float density, float t, float speed, float sparkleCross)
            {
                float2 g = p * scale;
                float2 id = floor(g);
                float2 f = frac(g) - 0.5;
                float2 rnd = hash22(id);
                float keep = step(1.0 - density, rnd.x);
                if (keep < 0.5) return float2(0.0, 0.0);

                float2 offset = (rnd - 0.5) * 0.68;
                float2 d = f - offset;
                float dist = length(d);

                float phase = rnd.x * 62.83 + rnd.y * 19.4 + t * speed * (0.75 + 0.65 * rnd.y);
                float tw = 0.52 + 0.48 * sin(phase);
                tw = lerp(tw, tw * tw * tw, 0.45);

                float size = lerp(0.032, 0.072, frac(rnd.x * 13.7));
                float core = exp(-dist * dist / (size * size));
                float halo = exp(-dist * dist / (size * size * 8.0)) * 0.24;

                // Optional delicate 4-point diamond diffraction spikes on hero stars!
                float spikes = 0.0;
                if (sparkleCross > 0.01)
                {
                    float sH = exp(-abs(d.y) * 58.0) * exp(-abs(d.x) * 8.5);
                    float sV = exp(-abs(d.x) * 58.0) * exp(-abs(d.y) * 8.5);
                    spikes = (sH + sV) * sparkleCross * (0.45 + 0.55 * tw);
                }

                float bright = saturate(core + halo + spikes) * (0.48 + 0.52 * tw);
                return float2(bright, rnd.y);
            }

            v2f vert(float4 v : POSITION, float2 uv : TEXCOORD0, float3 n : NORMAL, half4 color : COLOR)
            {
                v2f o;
                float seed = color.r * 19.3 + v.z * 0.71 + v.x * 1.37;
                float shade = 1.0;

                // Mode 4: GPU cloth billowing wave on multi-segment tattered Jolly Roger flags (uv.x=0 pinned at pole -> 1 free tip!)
                if (_Mode > 3.5 && _Mode < 4.5)
                {
                    float wind = saturate(uv.x);
                    float flex = wind * (0.28 + 0.72 * wind);
                    float wave = _Time.y * 3.15 - wind * 4.2 + uv.y * 0.55 + color.r * 12.56;
                    float ripple = sin(wave) + 0.22 * sin(wave * 1.7 + 0.8);
                    float belly = sin(uv.y * 3.14159) * 0.14;
                    v.y += flex * 0.12 * ripple;
                    v.z += flex * (0.26 * ripple + belly * (0.65 + 0.35 * cos(wave * 0.85)));
                    v.x -= flex * flex * 0.06;
                    shade = 0.86 + 0.24 * cos(wave) + 0.10 * uv.y;
                }

                float3 w = mul(unity_ObjectToWorld, v).xyz;
                // Match WallRushCauseway BankDrop(w.z) on moving boardwalk torch flames (Mode 3) & roadside flags (Mode 4)!
                if (_Mode > 2.5 && _Mode < 4.5)
                    w.y -= BankDrop(w.z);

                o.pos = UnityWorldToClipPos(w);
                o.world = w;
                o.uv = uv;
                o.normalW = normalize(mul((float3x3)unity_ObjectToWorld, n));
                float viewZ = w.z - _WorldSpaceCameraPos.z;
                float fog = smoothstep(24.0, 100.0, viewZ);
                o.extra = float4(seed, shade, fog * (0.89 + 0.11 * smoothstep(69.0, 100.0, viewZ)), viewZ);
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                float t = _Time.y;

                // Mode 10: Subtle Distant Sea Sheet-Lightning Glow & Occasional Forked Horizon Bolt (strictly behind mountains & ships!)
                if (_Mode > 9.5)
                {
                    float2 uv = i.uv;
                    // Storm cycle every 6.2s, offset by +2.6s so ShopPreview (t~0.8s) stays serene & first gameplay flash hits at t~3.6s!
                    const float period = 6.2;
                    float cyc = (t + 2.6) / period;
                    float cid = floor(cyc);
                    float localT = frac(cyc) * period;

                    // Quiet dark sky for ~91% of each cycle (0 alpha outside active flash window!)
                    if (localT > 0.56) return half4(0, 0, 0, 0);

                    // Realistic double-flicker atmospheric storm flash envelope (crisp quick flash -> brief dip -> soft echo fade)
                    float p1 = exp(-pow((localT - 0.055) / 0.036, 2.0));
                    float p2 = exp(-pow((localT - 0.165) / 0.055, 2.0)) * 0.72;
                    float tail = smoothstep(0.56, 0.16, localT) * smoothstep(0.0, 0.05, localT) * 0.28;
                    float flash = saturate(p1 + p2 + tail);
                    if (flash < 0.004) return half4(0, 0, 0, 0);

                    // Alternate strike position cleanly across the visible portrait sea horizon (u: 0.36..0.64), dodging the Moon!
                    float rSide = hash21(float2(cid, 4.7));
                    float strikeU = (fmod(cid, 2.0) < 0.5)
                        ? lerp(0.37, 0.45, rSide)   // left sea behind lighthouse / ships
                        : lerp(0.54, 0.63, rSide);  // right sea behind islands / ships
                    float cloudV = lerp(0.36, 0.54, hash21(float2(cid, 9.3)));

                    // Aspect-corrected sky coordinates on stormMesh (1300 x 400 -> aspect 3.25)
                    float2 dCloud = float2((uv.x - strikeU) * 3.25, (uv.y - cloudV));
                    float cloudNoise = 0.68 + 0.32 * vnoise(float2(uv.x * 16.0 + cid * 3.1, uv.y * 8.0));
                    float horizonClip = smoothstep(0.14, 0.28, uv.y) * (1.0 - smoothstep(0.86, 0.98, uv.y));

                    // Soft atmospheric sheet-lightning scatter glowing behind the distant mountain clouds
                    float sheetCore = exp(-dot(dCloud * float2(1.30, 2.2), dCloud * float2(1.30, 2.2)) * 3.4);
                    float sheetWide = exp(-dot(dCloud * float2(0.72, 1.35), dCloud * float2(0.72, 1.35)) * 1.25) * 0.42;
                    float sheet = (sheetCore * 0.56 + sheetWide * 0.40) * cloudNoise * flash * horizonClip;

                    // Crisp jagged forked sea-lightning bolt on even cycles (brief 0.22s sharp zig-zag down to distant horizon!)
                    float bolt = 0.0;
                    if (fmod(cid, 2.0) < 0.5 && localT < 0.24)
                    {
                        float boltEnv = saturate(exp(-pow((localT - 0.055) / 0.032, 2.0)) + exp(-pow((localT - 0.145) / 0.030, 2.0)) * 0.65);
                        float ySpan = smoothstep(0.18, 0.23, uv.y) * (1.0 - smoothstep(0.76, 0.88, uv.y));
                        // Sharp piecewise-linear multi-octave zig-zag displacement (true electric angles, zero wavy curves!)
                        float j1 = (jnoise(uv.y * 12.0, cid * 7.3 + 1.1) - 0.5) * 0.044;
                        float j2 = (jnoise(uv.y * 28.0, cid * 13.7 + 4.3) - 0.5) * 0.018;
                        float j3 = (jnoise(uv.y * 62.0, cid * 19.1 + 8.9) - 0.5) * 0.006;
                        float slant = (uv.y - 0.5) * 0.022;
                        float boltX = strikeU + slant + j1 + j2 + j3;
                        float distB = abs(uv.x - boltX) * 3.25;
                        // Slightly crisper, finer electric core tapering subtly toward horizon
                        float coreWidth = lerp(280.0, 220.0, uv.y);
                        float mainBolt = exp(-distB * coreWidth) * 1.25 + exp(-distB * 58.0) * 0.24;

                        // Sharp side fork splitting cleanly off mid-bolt
                        float branchMask = smoothstep(0.32, 0.37, uv.y) * (1.0 - smoothstep(0.55, 0.61, uv.y));
                        float brX = boltX + (0.60 - uv.y) * 0.13 + (jnoise(uv.y * 26.0, cid * 5.7 + 2.3) - 0.5) * 0.014;
                        float distBr = abs(uv.x - brX) * 3.25;
                        float branch = (exp(-distBr * 320.0) * 0.78 + exp(-distBr * 72.0) * 0.14) * branchMask;

                        bolt = (mainBolt + branch) * ySpan * boltEnv;
                    }

                    half3 sheetCol = half3(0.76, 0.72, 1.00); // moody twilight violet-silver cloud glow
                    half3 boltCol  = half3(0.92, 0.94, 1.00); // crisp pale icy-white lightning core
                    half3 col = sheetCol * sheet + boltCol * bolt;
                    half alpha = saturate((sheet + bolt * 0.95) * _Strength);
                    return half4(col * _Strength, alpha);
                }

                // Mode 9: Tiny Delicate Wet Road Raindrop Impact Micro-Ripples on dark charcoal road (ZERO big hoops or glare!)
                if (_Mode > 8.5)
                {
                    float x = i.world.x;
                    float z = i.world.z + _Travel; // physically locked 1:1 to the moving road surface!
                    float edgeFade = (1.0 - smoothstep(2.65, 3.12, abs(x)))
                                   * smoothstep(-49.5, -42.5, i.world.z)
                                   * (1.0 - smoothstep(2.0, 20.0, i.world.z));
                    if (edgeFade < 0.005) return half4(0, 0, 0, 0);

                    // Two fine cellular ripple grids producing tiny crisp raindrop splash micro-rings
                    float rings = 0.0;
                    for (int layer = 0; layer < 2; layer++)
                    {
                        float cellSize = (layer == 0) ? 1.05 : 1.48;
                        float2 gp = float2(x, z) / cellSize + float2(layer * 3.7, layer * 5.3);
                        float2 cell = floor(gp);
                        float2 f = frac(gp);
                        float2 rnd = hash22(cell + layer * 17.3);

                        // Sparse micro-splashes (~34% of cells, crisp 0.34s pop -> tiny hairline expanding ring!)
                        if (rnd.x > 0.66)
                        {
                            float period = 1.55 + rnd.y * 0.95;
                            float phase = frac((t + rnd.x * 13.7 + rnd.y * 5.3) / period);
                            float life = phase / 0.22;
                            if (life < 1.0)
                            {
                                float2 center = float2(0.22 + 0.56 * rnd.x, 0.22 + 0.56 * rnd.y);
                                float d = length(f - center);
                                // Tiny realistic raindrop splash radius (max ~0.10m wide on road — NEVER big donuts!)
                                float rad = lerp(0.012, 0.088, sqrt(life));
                                float ring = exp(-pow((d - rad) / 0.010, 2.0));
                                float dotPop = exp(-d * d * 2400.0) * (1.0 - smoothstep(0.0, 0.26, life));
                                float env = sin(life * 3.14159) * (1.0 - life * 0.62);
                                rings += (ring * 0.72 + dotPop * 0.85) * env;
                            }
                        }
                    }

                    half3 dropCol = half3(0.76, 0.72, 0.90); // cool muted twilight-lilac water micro-splash (no glare!)
                    half alpha = saturate(rings * _Strength * edgeFade);
                    return half4(dropCol, alpha);
                }

                // Mode 8: Island-Only Mask on Asset 31@2x.png — cleanly hides the static left-half ship (u < 0.54)
                // so the right island strip stays anchored while 3 extracted pirate ships sail freely across the ocean!
                if (_Mode > 7.5)
                {
                    half4 tex = tex2D(_MainTex, i.uv);
                    float keepIsland = smoothstep(0.52, 0.56, i.uv.x);
                    return half4(tex.rgb, tex.a * keepIsland);
                }

                // Mode 7: Glowing Skull Cave Archway Shine on 2@2x.png — warm golden treasure/firelight pulsing
                // strictly INSIDE and right around the open cave doorway arch (keeps the carved dark Skull above 100% crisp!).
                if (_Mode > 6.5)
                {
                    half4 tex = tex2D(_MainTex, i.uv);
                    // Measured exact orange doorway core in 4145x2412 2@2x.png: UV (0.5037, 0.2765), aspect = 1.7185
                    float2 dc = float2((i.uv.x - 0.5037) * 1.7185, i.uv.y - 0.2765);
                    float r = length(dc);

                    // Strict vertical cap below the carved Skull chin so ZERO glow washes out the dark Skull face!
                    float belowSkull = 1.0 - smoothstep(0.052, 0.105, dc.y);
                    float aboveFloor = smoothstep(-0.072, -0.028, dc.y);
                    float doorMask = belowSkull * aboveFloor;

                    // Organic warm cavern firelight breathing + gentle treasure shimmer
                    float breath = 0.88 + 0.09 * sin(t * 2.8) + 0.03 * sin(t * 6.1 + 1.3);

                    // 1) Radiant golden-white hearth shining brightly from deep inside the arched doorway!
                    float archDist = length(dc * float2(1.48, 0.98) + float2(0.0, 0.014));
                    float doorCore  = exp(-archDist * archDist * 320.0) * doorMask;
                    float innerGlow = exp(-archDist * archDist * 135.0) * doorMask;

                    // 2) Delicate tight warm golden light rays fanning softly out of the doorway opening!
                    float ang = atan2(dc.y + 0.022, dc.x);
                    float rays = pow(0.5 + 0.5 * sin(ang * 7.0 + sin(t * 0.9) * 0.35), 2.4) * 0.65
                               + pow(0.5 + 0.5 * cos(ang * 11.0 - t * 0.45), 2.6) * 0.35;
                    float rayMask = smoothstep(-0.06, 0.015, dc.y) * smoothstep(0.012, 0.048, r) * exp(-r * 13.5) * belowSkull;
                    float rayGlow = rays * rayMask * 0.48;

                    // 3) Tight warm orange rim bounce hugging ONLY the immediate inner doorway arch stones
                    float archRim = exp(-r * r * 110.0) * doorMask * tex.a * 0.30;

                    half3 coreCol  = half3(1.00, 0.94, 0.62);
                    half3 warmCol  = half3(1.00, 0.54, 0.10);
                    half3 shineAdd = (coreCol * doorCore * 0.78 + warmCol * (innerGlow * 0.56 + rayGlow + archRim)) * breath;

                    half3 outRgb = tex.rgb + shineAdd;
                    half outA = saturate(max(tex.a, (rayGlow * 0.65 + innerGlow * 0.25) * breath));
                    return half4(outRgb, outA);
                }

                // Mode 6: Clean Harvest Moon Mask on 7@2x.png — preserves 100% of the beloved Harvest Moon & its soft lunar halo
                // while cleanly masking away the sparse static pink clipart dots outside the moon!
                if (_Mode > 5.5)
                {
                    half4 tex = tex2D(_MainTex, i.uv);
                    // Measured exact Moon center in 4145x2000 7@2x.png: UV (0.6133, 0.7720), aspect = 2.0725, solid r = 0.1415
                    float2 d = float2((i.uv.x - 0.6133) * 2.0725, i.uv.y - 0.7720);
                    float mask = 1.0 - smoothstep(0.185, 0.228, length(d));
                    return half4(tex.rgb, tex.a * mask);
                }

                // Mode 5: Calm, Refined Twinkling Twilight Starfield & Rare Distant Shooting Star!
                // Rendered strictly between Asset 24@2x sky (-8) and Harvest Moon 7@2x (-6), never touching ocean or moon!
                if (_Mode > 4.5)
                {
                    float2 uv = i.uv;
                    // Smooth vertical fade: tasteful sparse stars across upper deep twilight sky, fading softly above distant islands!
                    float skyMask = smoothstep(0.14, 0.50, uv.y) * (1.0 - smoothstep(0.96, 1.0, uv.y));
                    if (skyMask < 0.002) return half4(0, 0, 0, 0);

                    // Aspect-corrected sky coordinates (quad is 2300 x 330 -> aspect 6.97) so every star is a true crisp circle!
                    float2 p = float2((uv.x - 0.5) * 6.97 + _ParallaxX, uv.y);

                    // Restrained, serene twilight stars: subtle pinpoint star-dust + sparse gentle stars + rare delicate glints!
                    float2 sFar  = starLayer(p + float2(0.17, 0.31), 20.0, 0.11, t, 0.90, 0.0);
                    float2 sMid  = starLayer(p + float2(1.42, 0.73), 11.0, 0.10, t, 1.25, 0.0);
                    float2 sHero = starLayer(p + float2(2.85, 1.19),  6.2, 0.045, t, 1.05, 0.28);

                    // Whisper-subtle twilight sky glow
                    float dust = vnoise(p * float2(3.2, 5.2) + float2(t * 0.012, 0.0)) * vnoise(p * float2(7.0, 10.0) - 1.7);
                    half3 nebula = half3(0.55, 0.36, 0.74) * smoothstep(0.38, 0.82, dust) * 0.045 * smoothstep(0.32, 0.76, uv.y);

                    // Soft natural twilight star colors: pale moonlit ivory & faint warm cream
                    half3 cFar  = lerp(half3(0.86, 0.88, 1.00), half3(1.00, 0.90, 0.76), sFar.y);
                    half3 cMid  = lerp(half3(0.95, 0.96, 1.00), half3(1.00, 0.88, 0.68), sMid.y);
                    half3 cHero = lerp(half3(1.00, 0.97, 0.90), half3(1.00, 0.88, 0.66), sHero.y);

                    // Rare subtle distant shooting star gliding smoothly across the high sky every ~12 seconds!
                    float cycle = t / 12.0;
                    float cid = floor(cycle);
                    float cfrac = frac(cycle);
                    float meteor = 0.0;
                    if (cfrac < 0.11)
                    {
                        float prog = cfrac / 0.11;
                        float sx = lerp(-0.55, 0.35, hash21(float2(cid, 3.1)));
                        float sy = lerp(0.52, 0.72, hash21(float2(cid, 7.7)));
                        float2 dir = normalize(float2(0.92, -0.26));
                        float2 head = float2(sx, sy) + dir * (prog * 0.50);
                        float2 rel = p - head;
                        float along = dot(rel, -dir);
                        float perp = abs(dot(rel, float2(-dir.y, dir.x)));
                        float tailMask = smoothstep(0.0, 0.008, along) * (1.0 - smoothstep(0.01, 0.16, along));
                        float env = sin(prog * 3.14159);
                        meteor = (exp(-perp * 240.0) * tailMask + exp(-length(rel) * 130.0)) * env * 0.85;
                    }

                    half3 col = nebula
                              + cFar * sFar.x * 0.38
                              + cMid * sMid.x * 0.62
                              + cHero * sHero.x * 0.72
                              + half3(1.00, 0.96, 0.82) * meteor;
                    half alpha = saturate((sFar.x * 0.38 + sMid.x * 0.62 + sHero.x * 0.70 + meteor + 0.06) * skyMask * _Strength);
                    return half4(col * skyMask * _Strength, alpha);
                }

                // Mode 4: Crisp Textured Tattered Skull-and-Crossbones Jolly Roger Pirate Flag!
                if (_Mode > 3.5)
                {
                    half4 tex = tex2D(_MainTex, i.uv);
                    if (tex.a < 0.08) discard;
                    half3 lit = tex.rgb * i.extra.y;
                    half3 col = lerp(lit, _MistColor.rgb, i.extra.z);
                    return half4(col, tex.a);
                }

                // Mode 3: Live Animated Turbulent Pirate Boardwalk Fire Torch Flame!
                if (_Mode > 2.5)
                {
                    float2 uv = i.uv;
                    float seed = i.extra.x;
                    float ft = t * 4.8 + seed;
                    float cx = (uv.x - 0.5) * 2.0;

                    float breeze = (0.12 + 0.07 * sin(t * 1.4 + seed * 0.5)) * uv.y * uv.y;
                    float lick = (sin(uv.y * 5.8 - ft * 1.35) * 0.13 + sin(uv.y * 10.2 - ft * 2.15) * 0.065) * smoothstep(0.06, 0.72, uv.y);
                    float x = cx - breeze - lick;

                    float n1 = vnoise(float2(x * 2.3 + 3.1, uv.y * 3.4 - ft * 0.92));
                    float n2 = vnoise(float2(x * 5.0 - 1.7, uv.y * 6.4 - ft * 1.55));
                    float turb = (n1 * 0.64 + n2 * 0.36) - 0.5;

                    float yShape = smoothstep(0.0, 0.22, uv.y) * pow(saturate(1.0 - uv.y), 0.72);
                    float env = yShape * 0.88;
                    float distField = env - abs(x) * (1.05 + 0.35 * uv.y) + turb * (0.24 + 0.36 * uv.y);

                    float tongue = smoothstep(0.26, 0.92, uv.y) * smoothstep(0.05, 0.24, (0.34 * (1.0 - uv.y) - abs(x + 0.12 * sin(ft * 1.7)) + (n2 - 0.35) * 0.32));

                    float outer = saturate(smoothstep(0.02, 0.20, distField) + tongue * 0.78) * smoothstep(0.02, 0.14, uv.y) * (1.0 - smoothstep(0.84, 0.99, uv.y));
                    float mid   = smoothstep(0.16, 0.40, distField) * (1.0 - smoothstep(0.56, 0.88, uv.y));
                    float core  = smoothstep(0.32, 0.56, distField) * (1.0 - smoothstep(0.24, 0.58, uv.y));

                    float2 ac = float2(cx * 0.92, (uv.y - 0.34) * 1.35);
                    float aura = exp(-dot(ac, ac) * 4.4) * (0.42 + 0.08 * sin(ft * 2.3));

                    half3 fireCol = lerp(half3(0.98, 0.22, 0.02), half3(1.18, 0.58, 0.06), mid);
                    fireCol = lerp(fireCol, half3(1.42, 1.30, 0.76), core);
                    half3 auraCol = half3(1.05, 0.48, 0.08);

                    half3 col = lerp(auraCol, fireCol, saturate(outer * 1.25));
                    float farFade = 1.0 - smoothstep(46.0, 82.0, i.extra.w);
                    col = lerp(col, _MistColor.rgb, i.extra.z * 0.42);
                    half alpha = saturate(max(outer * 0.96, aura * 0.46)) * farFade * _Strength;
                    return half4(col, alpha);
                }

                // Mode 2: Seamless Twilight Coastal Sea-Mist & Harbor Fog Bank hugging the horizon seam
                if (_Mode > 1.5)
                {
                    float2 uv = i.uv;
                    float edgeX = smoothstep(0.0, 0.16, uv.x) * (1.0 - smoothstep(0.84, 1.0, uv.x));
                    float baseFade = smoothstep(0.0, 0.24, uv.y);
                    float topFade  = 1.0 - smoothstep(0.36, 0.94, uv.y);

                    float drift1 = vnoise(float2(uv.x * 7.5 + t * 0.12, uv.y * 3.8 - t * 0.05));
                    float drift2 = vnoise(float2(uv.x * 15.0 - t * 0.18, uv.y * 6.5 + 2.7));
                    float cloud  = (0.48 + 0.52 * drift1) * (0.68 + 0.32 * drift2);

                    float dxCenter = uv.x - 0.5;
                    float caveWarmth = exp(-dxCenter * dxCenter * 30.0) * (1.0 - smoothstep(0.28, 0.76, uv.y));
                    float flicker = 0.92 + 0.08 * sin(t * 4.3) * cos(t * 2.7);

                    half3 col = lerp(_MistColor.rgb, _Tint.rgb * 0.84, caveWarmth * 0.58 * flicker);
                    col += _Accent.rgb * caveWarmth * drift1 * 0.20 * flicker;
                    half alpha = baseFade * topFade * cloud * edgeX * _Strength * (0.95 + 0.05 * _Beat);
                    return half4(col, saturate(alpha));
                }

                // Mode 1: Rotating 3D Volumetric Golden Lighthouse Searchlight Cone
                float u = i.uv.x;
                float v = i.uv.y;

                float3 viewDir = normalize(_WorldSpaceCameraPos - i.world);
                float ndv = abs(dot(normalize(i.normalW), viewDir));
                float fresnel = pow(saturate(ndv), 1.65);

                float nearFade = smoothstep(0.0, 0.07, v);
                float farFade  = pow(saturate(1.0 - v), 1.42);
                float airMotes = 0.76 + 0.24 * vnoise(float2(u * 9.0 + t * 0.15, v * 5.0 - t * 0.22));

                half3 col = lerp(_Accent.rgb, _Tint.rgb, smoothstep(0.05, 0.72, v));
                half alpha = fresnel * nearFade * farFade * airMotes * _Strength * (0.94 + 0.06 * _Beat);
                return half4(col, saturate(alpha));
            }
            ENDCG
        }
    }
}
