// Theme (9) Film Noir Gothic Horror V4 — Strict Pure Black-and-White Monochrome Cinema Atmosphere:
//   _Mode == 0 : Curved Rain-Slick Gothic Cobblestone Avenue (applies BankDrop(w.z) so it bends 1:1 with the highway —
//                crisp staggered wet obsidian cobblestones + silver moonlight glints, ZERO horizontal bars, ZERO hanging horizon!)
//   _Mode == 1 : Pure Black-and-White Chiaroscuro Grayscale Converter (hills, pines, dead trees, Track & Floor Gradient)
//   _Mode == 2 : Razor-Clean Circular Cratered Silver-White Full Moon (ZERO polygonal tight-mesh rim, ZERO freckles!)
//   _Mode == 3 : Haunted Victorian Manor Noir Shader (pitch-black silhouette + eerie flickering ghost-white windows)
//   _Mode == 4 : Unmistakable Ink-Black Sculpted Gothic Vampire Bats & Ragged Ravens (smooth dynamic scalloped wingbeat!)
//   _Mode == 5 : Dramatic Film-Noir Distant Storm Sky Lightning (stark silver-white sheet flash & crisp forked bolts)
//   _Mode == 8 : Brooding Midnight Storm Sky with Silky Infinite-Radius Circular Lunar Halo behind the Full Moon!
//   _Mode == 9 : Seamless Full-Sky Procedural Gothic Storm Clouds gliding continuously across the Moon & sky (ZERO box clipping!)
Shader "WallRush/Noir Atmosphere"
{
    Properties
    {
        _MainTex ("Sprite Texture", 2D) = "white" {}
        _Tint ("Primary monochrome silver/white tint", Color) = (0.94, 0.94, 0.96, 1)
        _Accent ("Secondary charcoal/ash tint", Color) = (0.62, 0.62, 0.65, 1)
        _Strength ("Strength", Float) = 0.65
        _Contrast ("Chiaroscuro contrast", Float) = 1.15
        _Brightness ("Brightness multiplier", Float) = 1.0
        _Travel ("Travel", Float) = 0
        _Beat ("Beat pulse", Float) = 0
        _Mode ("Mode (0..9)", Float) = 0
        [HideInInspector] _SrcBlend ("SrcBlend", Float) = 5
        [HideInInspector] _DstBlend ("DstBlend", Float) = 10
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
            half4 _Tint, _Accent;
            float _Strength, _Contrast, _Brightness, _Travel, _Beat, _Mode;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                float2 uv : TEXCOORD1;
                float4 extra : TEXCOORD2;
                half4 tint : TEXCOORD3;
            };

            float hash21(float2 p)
            {
                p = frac(p * float2(0.3183099, 0.3678794) + 0.1);
                p += dot(p, p.yx + 19.19);
                return frac(p.x * p.y);
            }

            // C-infinity smooth organic wave noise: ZERO floor(), ZERO frac(), ZERO integer lattice ->
            // mathematically immune to mobile Vulkan/Adreno/Mali blocky grid artifacts and Mach-band seams!
            float smoothWave(float2 p)
            {
                float a = sin(p.x * 1.13 + sin(p.y * 0.87 + 0.6)) * cos(p.y * 1.07 + cos(p.x * 0.79 - 0.4));
                float b = sin((p.x * 0.80 - p.y * 0.60) * 1.41 + 1.7) * cos((p.x * 0.60 + p.y * 0.80) * 1.33 - 1.1);
                return 0.5 + 0.30 * a + 0.20 * b;
            }

            float organicFbm(float2 p)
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

            float jnoise(float x, float seed)
            {
                return 0.5 + 0.32 * sin(x * 1.7 + seed * 2.3) + 0.18 * cos(x * 3.1 - seed * 1.4);
            }

            v2f vert(float4 v : POSITION, float2 uv : TEXCOORD0, float4 data : TEXCOORD1, half4 color : COLOR)
            {
                v2f o;
                float3 local = v.xyz;

                // Mode 4: Living Ink-Black Sculpted Gothic Vampire Bats & Ragged Ravens!
                // Local space: +/-X = wide horizontal scalloped wingspan, +Y = up/head, +Z = nose/tail thickness;
                // uv.x = normalized distance along wingspan (0 on body -> 1 at wingtip), data.y = phase, data.z = freq.
                if (_Mode > 3.5 && _Mode < 4.5)
                {
                    float span = uv.x;
                    if (span > 0.01)
                    {
                        float cyc = _Time.y * data.z + data.y - span * 0.65;
                        float flap = sin(cyc) * 0.78 + 0.14 * sin(cyc * 2.0 - 0.45);
                        float arch = span * (0.30 + 0.70 * span);
                        // Graceful classic horizontal Dracula bat-wing beat along +Y/-Y with natural wingtip tuck!
                        local.y += arch * flap * 0.96;
                        local.x *= (1.0 - 0.16 * arch * flap * flap);
                        local.z += arch * flap * 0.14;
                    }
                    local.y -= sin(_Time.y * data.z + data.y) * 0.08;
                }

                float3 w = mul(unity_ObjectToWorld, float4(local, 1.0)).xyz;

                // Mode 0: Bend our wet Gothic cobblestone road 1:1 with the curved highway (ZERO floating flat road at horizon!)
                if (_Mode < 0.5)
                {
                    w.y -= BankDrop(w.z);
                }

                o.pos = UnityWorldToClipPos(w);
                o.world = w;
                o.uv = uv;
                float viewZ = w.z - _WorldSpaceCameraPos.z;
                o.extra = float4(data.x, 1.0, viewZ, data.z);
                o.tint = color;
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                float t = _Time.y;

                // Mode 9: Seamless Full-Sky Silky C-Infinity Film-Noir Storm Clouds (ZERO grid blocks, ZERO Moon cut line!)
                if (_Mode > 8.5)
                {
                    float2 uv = i.uv;
                    // Generous smooth vertical envelope well above even 21:9 + RUSH FOV (screen top is uv.y <= 0.54)
                    float vertMask = smoothstep(0.05, 0.20, uv.y) * (1.0 - smoothstep(0.86, 1.00, uv.y));
                    if (vertMask < 0.004) return half4(0, 0, 0, 0);

                    // 2D domain-warped organic storm clouds (warped smoothly in BOTH X and Y — ZERO horizontal lines!)
                    float2 pA = float2(uv.x * 16.0 - t * 0.095, uv.y * 14.0);
                    float2 warpA = float2(
                        organicFbm(pA * 0.72 + float2(1.4, 2.7)) - 0.5,
                        organicFbm(pA * 0.72 + float2(5.1, 1.3)) - 0.5
                    );
                    float wA = organicFbm(pA + warpA * float2(1.65, 1.40));
                    float bandA = smoothstep(0.45, 0.75, wA);

                    // Faster upper misty wisps drifting gracefully across the storm sky
                    float2 pB = float2(uv.x * 24.0 - t * 0.165 + 4.2, uv.y * 20.0 + 1.3);
                    float wB = organicFbm(pB + float2(warpA.y * 0.90, warpA.x * 0.80));
                    float bandB = smoothstep(0.51, 0.79, wB) * 0.64;

                    // Exact Full Moon center on cloudMesh (yBot=45, yTop=700, z=916 -> uv=(0.500, 0.290)):
                    // Gently thin clouds directly over the luminous Moon face so delicate silver wisps pass over
                    // without ever cutting the Moon in half or dimming it into a flat grey block!
                    float2 dm = float2((uv.x - 0.500) * 2.6, (uv.y - 0.290) * 1.6);
                    float nearMoon = exp(-dot(dm, dm) * 16.0);
                    float moonClear = lerp(1.0, 0.42, nearMoon);

                    float cloudA = saturate(max(bandA * 0.78, bandB * 0.62)) * vertMask * moonClear;
                    if (cloudA < 0.005) return half4(0, 0, 0, 0);

                    float thinRim = smoothstep(0.14, 0.48, cloudA) * (1.0 - smoothstep(0.48, 0.86, cloudA));
                    half baseG = lerp(0.24, 0.09, smoothstep(0.18, 0.78, bandA));
                    half moonEdge = (nearMoon * 0.32 + thinRim * nearMoon * 0.24);
                    half g = saturate(baseG + moonEdge + _Beat * 0.025);
                    return half4(g, g, g, saturate(cloudA * _Strength));
                }

                // Mode 8: Brooding Film-Noir Midnight Storm Sky + Silky Infinite-Radius Circular Lunar Halo behind Moon!
                if (_Mode > 7.5)
                {
                    float2 uv = i.uv;
                    // Deep moody obsidian zenith fading into atmospheric smoky silver-grey horizon haze behind the Manor
                    float zenith = lerp(0.24, 0.045, smoothstep(0.14, 0.94, uv.y));
                    float horizMist = exp(-pow((uv.y - 0.28) / 0.24, 2.0)) * 0.20;

                    // Perfectly circular silky Gaussian lunar atmospheric glow strictly behind the Full Moon
                    // (ZERO polygonal edges because it renders on the full continuous sky plane!)
                    float2 dm = float2((uv.x - 0.500) * 2.824, uv.y - 0.735);
                    float r2 = dot(dm, dm);
                    float breath = 0.96 + 0.04 * sin(t * 1.1);
                    float moonHalo = (exp(-r2 * 10.5) * 0.34 + exp(-r2 * 3.0) * 0.22 + exp(-r2 * 0.95) * 0.08) * breath;

                    // Subtle drifting smoky depth behind everything (smooth C-infinity wave FBM)
                    float skySmoke = (organicFbm(float2(uv.x * 11.0 - t * 0.055, uv.y * 6.5)) - 0.48) * 0.07 * smoothstep(0.14, 0.72, uv.y);

                    half g = saturate(zenith + horizMist + moonHalo + skySmoke);
                    return half4(g, g, g, 1.0);
                }

                // Mode 5: Dramatic Film-Noir Distant Storm Sky Lightning (stark silver-white sheet flash & crisp forked bolts!)
                if (_Mode > 4.5)
                {
                    float2 uv = i.uv;
                    const float period = 5.6;
                    float cyc = (t + 1.9) / period;
                    float cid = floor(cyc);
                    float localT = frac(cyc) * period;
                    if (localT > 0.56) return half4(0, 0, 0, 0);

                    float p1 = exp(-pow((localT - 0.05) / 0.032, 2.0));
                    float p2 = exp(-pow((localT - 0.155) / 0.046, 2.0)) * 0.78;
                    float tail = smoothstep(0.56, 0.15, localT) * smoothstep(0.0, 0.04, localT) * 0.24;
                    float flash = saturate(p1 + p2 + tail);
                    if (flash < 0.004) return half4(0, 0, 0, 0);

                    float rSide = hash21(float2(cid, 3.9));
                    float strikeU = (fmod(cid, 2.0) < 0.5) ? lerp(0.32, 0.42, rSide) : lerp(0.58, 0.68, rSide);
                    float cloudV = lerp(0.48, 0.74, hash21(float2(cid, 8.1)));

                    float2 dCloud = float2((uv.x - strikeU) * 2.8, uv.y - cloudV);
                    float cloudNoise = 0.64 + 0.36 * organicFbm(float2(uv.x * 16.0 + cid * 2.7, uv.y * 10.5));
                    float skyClip = smoothstep(0.14, 0.28, uv.y) * (1.0 - smoothstep(0.88, 1.0, uv.y));

                    float sheetCore = exp(-dot(dCloud * float2(1.15, 1.9), dCloud * float2(1.15, 1.9)) * 3.0);
                    float sheetWide = exp(-dot(dCloud * float2(0.65, 1.2), dCloud * float2(0.65, 1.2)) * 1.15) * 0.42;
                    float sheet = (sheetCore * 0.60 + sheetWide * 0.38) * cloudNoise * flash * skyClip;

                    float bolt = 0.0;
                    if (localT < 0.24)
                    {
                        float boltEnv = saturate(exp(-pow((localT - 0.05) / 0.028, 2.0)) + exp(-pow((localT - 0.145) / 0.028, 2.0)) * 0.70);
                        float ySpan = smoothstep(0.22, 0.28, uv.y) * (1.0 - smoothstep(0.84, 0.94, uv.y));
                        float j1 = (jnoise(uv.y * 11.0, cid * 7.1 + 1.3) - 0.5) * 0.048;
                        float j2 = (jnoise(uv.y * 27.0, cid * 13.3 + 4.7) - 0.5) * 0.019;
                        float j3 = (jnoise(uv.y * 64.0, cid * 19.7 + 8.1) - 0.5) * 0.007;
                        float slant = (uv.y - 0.55) * (fmod(cid, 2.0) < 0.5 ? -0.042 : 0.042);
                        float boltX = strikeU + slant + j1 + j2 + j3;
                        float distB = abs(uv.x - boltX) * 2.8;
                        float mainBolt = exp(-distB * 240.0) * 1.40 + exp(-distB * 48.0) * 0.28;

                        float brMask = smoothstep(0.38, 0.44, uv.y) * (1.0 - smoothstep(0.64, 0.70, uv.y));
                        float brDir = fmod(cid, 2.0) < 0.5 ? -0.14 : 0.14;
                        float brX = boltX + (0.68 - uv.y) * brDir + (jnoise(uv.y * 24.0, cid * 5.3 + 2.9) - 0.5) * 0.015;
                        float distBr = abs(uv.x - brX) * 2.8;
                        float branch = (exp(-distBr * 290.0) * 0.85 + exp(-distBr * 64.0) * 0.15) * brMask;

                        bolt = (mainBolt + branch) * ySpan * boltEnv;
                    }

                    half val = saturate((sheet * 0.74 + bolt * 1.12) * _Strength);
                    return half4(val, val, val, saturate(val));
                }

                // Mode 4: Crisp Ink-Black Gothic Vampire Bats & Ragged Ravens (pure noir silhouette — ZERO white belly!)
                if (_Mode > 3.5)
                {
                    half g = 0.032 + smoothstep(0.55, 1.0, i.uv.x) * 0.025;
                    return half4(g, g, g, i.tint.a);
                }

                // Mode 3: Haunted Victorian Manor Noir Shader (Layer2.png — 5600x1982)!
                if (_Mode > 2.5)
                {
                    half4 tex = tex2D(_MainTex, i.uv) * i.tint;
                    if (tex.a < 0.01) return tex;

                    float luma = dot(tex.rgb, float3(0.299, 0.587, 0.114));
                    float warm = (tex.r + tex.g) * 0.5 - tex.b;
                    float winMask = smoothstep(0.08, 0.20, warm) * smoothstep(0.30, 0.52, luma);

                    float manorG = saturate(pow(max(luma, 0.001), 0.82) * 0.82);
                    manorG = lerp(manorG * 0.56, manorG * 1.16, smoothstep(0.10, 0.30, luma));

                    float winCell = hash21(floor(i.uv * float2(34.0, 14.0)));
                    float flicker = 0.82 + 0.14 * sin(t * (2.2 + winCell * 3.1) + winCell * 21.0)
                                  + 0.05 * sin(t * 9.3 + winCell * 43.0);
                    float ghostWin = saturate(0.95 * flicker + 0.05 * _Beat);

                    float2 dDoor = float2((i.uv.x - 0.498) * 2.825, i.uv.y - 0.165);
                    float doorMist = exp(-dot(dDoor, dDoor) * 280.0) * (0.10 + 0.02 * sin(t * 1.9));

                    float g = saturate(lerp(manorG, ghostWin, winMask) + doorMist);
                    return half4(g, g, g, tex.a);
                }

                // Mode 2: Razor-Clean Circular Cratered Silver-White Full Moon (Layer7.png)!
                // Strictly trims inside Unity's Tight polygon mesh (r < 0.214) — ZERO outer rim ring, ZERO freckles, ZERO polygonal points!
                // (The silky infinite circular moonlight halo renders cleanly behind it on Mode 8 Sky!)
                if (_Mode > 1.5)
                {
                    half4 tex = tex2D(_MainTex, i.uv) * i.tint;
                    // Exact Moon center on Layer7.png (5600x1983, aspect 2.824): UV (0.5612, 0.7567)
                    float2 dm = float2((i.uv.x - 0.5612) * 2.824, i.uv.y - 0.7567);
                    float r = length(dm);
                    // Tightly trims WELL INSIDE the polygonal tight-sprite contour (r=0.204..0.211) for a 100% razor-smooth perfect circle!
                    float cleanCircle = 1.0 - smoothstep(0.203, 0.211, r);
                    float alpha = tex.a * cleanCircle;
                    if (alpha < 0.004) return half4(0, 0, 0, 0);

                    float luma = dot(tex.rgb, float3(0.299, 0.587, 0.114));
                    // Subtle rich crater contrast + crisp luminous silver-white lunar face with natural gentle limb softening
                    float crater = saturate((luma - 0.56) * 1.75 + 0.84);
                    float limb = 1.0 - smoothstep(0.145, 0.208, r) * 0.09;
                    float moonG = saturate(crater * limb);
                    return half4(moonG, moonG, moonG, alpha);
                }

                // Mode 1: Pure Black-and-White Film-Noir Chiaroscuro Grayscale Converter (ZERO green!)
                if (_Mode > 0.5)
                {
                    half4 tex = tex2D(_MainTex, i.uv) * i.tint;
                    float luma = dot(tex.rgb, float3(0.299, 0.587, 0.114));
                    float g = saturate(pow(max(luma, 0.0001), _Contrast) * _Brightness);
                    return half4(g, g, g, tex.a);
                }

                // Mode 0: Sleek Rain-Slick Film-Noir Wet Asphalt Treatment over the original clean dark Track & crisp dashes!
                // ZERO brick rectangles, ZERO muddy grey FBM smears, ZERO horizontal lines — bends 1:1 with BankDrop(w.z)!
                float x = i.world.x;
                float ax = abs(x);
                float z = i.world.z + _Travel;
                float dist = smoothstep(-52.0, -44.0, i.world.z) * (1.0 - smoothstep(2.0, 20.0, i.world.z));
                if (dist < 0.004) return half4(0, 0, 0, 0);

                // 1) Delicate soft silver-moonlight wet curb mist strictly kissing the outer gutters (|x| > 2.38)
                float curbWisp = 0.72 + 0.28 * smoothWave(float2(x * 2.4, z * 0.42));
                float curbSheen = smoothstep(2.38, 3.12, ax) * curbWisp * 0.16;

                // 2) Very gentle subtle longitudinal moonlight sheen down the rain-damp center obsidian asphalt (ZERO O-rings / circles!)
                float softRoad = exp(-x * x * 0.52) * (0.048 + 0.022 * smoothWave(float2(x * 1.4, z * 0.28)));

                half g = 0.84;
                half alpha = saturate((curbSheen + softRoad) * _Strength * dist);
                return half4(g, g, g, alpha);
            }
            ENDCG
        }
    }
}
