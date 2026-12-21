// Theme (8) Sugarheart Grove — Dreamy Fairytale Candy Wonderland Atmosphere:
//   _Mode == 0 : Delicate Frosted Sugar-Crystal Road-Curb Shimmer (strictly along outer curbs, scrolling 1:1 with _Travel)
//   _Mode == 1 : Clean Static-Dot Removal Mask on Layer1 1.png (preserves 100% of foreground bushes & twin trees, strips static white sky dots!)
//   _Mode == 2 : Luminous Breathing Heart-Tree Doorway & Heart-Canopy Glow on Layer2 1.png!
//   _Mode == 3 : Dreamy Warm Cream-Gold Fairytale Sunbeams outside the playable lanes
//   _Mode == 4 : Living Illustrated Gossamer Fairytale Butterflies (smooth GPU sinusoidal wing-hinge flap!)
//   _Mode == 5 : Soft Translucent Pastel Fairytale Sugar-Rainbow Arch behind the Giant Heart Tree canopy
Shader "WallRush/Candy Atmosphere"
{
    Properties
    {
        _MainTex ("Sprite Texture", 2D) = "white" {}
        _Tint ("Primary pastel cream/rose tint", Color) = (1.0, 0.94, 0.86, 1)
        _Accent ("Secondary sakura-gold glow", Color) = (1.0, 0.72, 0.88, 1)
        _Strength ("Strength", Float) = 0.45
        _Travel ("Travel", Float) = 0
        _Beat ("Beat pulse", Float) = 0
        _Mode ("Mode (0=curb frost, 1=dot mask, 2=heart tree glow, 3=sunbeams, 4=butterflies, 5=pastel rainbow, 6=horizon cloud fog)", Float) = 0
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

            sampler2D _MainTex;
            half4 _Tint, _Accent;
            float _Strength, _Travel, _Beat, _Mode;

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
                p = frac(p * float2(127.1, 311.7));
                p += dot(p, p + 41.3);
                return frac(p.x * p.y);
            }

            float vnoise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(hash21(i), hash21(i + float2(1, 0)), f.x),
                            lerp(hash21(i + float2(0, 1)), hash21(i + float2(1, 1)), f.x), f.y);
            }

            v2f vert(float4 v : POSITION, float2 uv : TEXCOORD0, float4 data : TEXCOORD1, half4 color : COLOR)
            {
                v2f o;
                float3 local = v.xyz;
                float fade = 1.0;

                // Mode 4: Illustrated Hinged Gossamer Fairytale Butterfly Wing-Beat!
                // data.x = wingSide (-1 left, +1 right), data.y = phase, data.z = flapFreq
                if (_Mode > 3.5 && _Mode < 4.5)
                {
                    float side = data.x;
                    float span = uv.x; // 0 at body hinge -> 1 at outer wingtip
                    float flap = sin(_Time.y * data.z + data.y - span * 0.45) * 0.88 + 0.16;
                    float angle = flap * side;
                    float s = sin(angle), c = cos(angle);
                    // Rotate wing around local Z spine axis (wing extends along X = side * span, Y = front-back, Z = lift)
                    float rx = local.x * c - local.z * s;
                    float rz = local.x * s + local.z * c;
                    local.x = rx;
                    local.z = rz;
                }

                float3 w = mul(unity_ObjectToWorld, float4(local, 1.0)).xyz;
                if (_Mode > 2.5 && _Mode < 3.5)
                {
                    float z = 68.0 - frac((68.0 - data.x + _Travel) / 96.0) * 96.0;
                    float wt = _Time.y * 0.25 + data.y;
                    w.z += z;
                    w.x += uv.y * (0.75 * sin(wt) + 0.35 * cos(wt * 1.5));
                    fade = smoothstep(-48.0, -26.0, w.z) * (1.0 - smoothstep(28.0, 62.0, w.z));
                }
                o.pos = UnityWorldToClipPos(w);
                o.world = w;
                o.uv = uv;
                o.extra = float4(data.y, fade, 0, 0);
                o.tint = color;
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                float t = _Time.y;

                // Mode 6: Billowy Whitish-Pink Cotton-Candy Horizon Cloud Fog (hides the 3D land <-> 2D background seam dreamily!)
                if (_Mode > 5.5)
                {
                    float n1 = vnoise(float2(i.uv.x * 9.0 + t * 0.08, i.uv.y * 3.5));
                    float n2 = vnoise(float2(i.uv.x * 18.0 - t * 0.12, i.uv.y * 6.0 + 1.7));
                    float billows = n1 * 0.65 + n2 * 0.35;
                    float crest = 0.56 + 0.24 * billows;
                    float vertical = smoothstep(0.02, 0.26, i.uv.y) * (1.0 - smoothstep(crest - 0.24, crest + 0.14, i.uv.y));
                    float sideFade = smoothstep(0.0, 0.10, i.uv.x) * (1.0 - smoothstep(0.90, 1.0, i.uv.x));
                    half3 col = lerp(_Accent.rgb, _Tint.rgb, saturate(0.45 + 0.55 * billows));
                    half alpha = saturate(vertical * sideFade * (0.72 + 0.28 * billows) * _Strength);
                    return half4(col, alpha);
                }

                // Mode 5: Soft Translucent Pastel Fairytale Sugar-Rainbow Arch behind the Giant Heart Tree!
                if (_Mode > 4.5)
                {
                    // uv.x in [0..1] across wide sky, uv.y in [0..1] bottom to top
                    float2 p = float2((i.uv.x - 0.5) * 2.0, i.uv.y * 1.28);
                    float r = length(p);
                    // Soft curved rainbow ribbon between radius 0.66 and 0.90
                    float bandT = (r - 0.66) / 0.24;
                    float inArch = smoothstep(0.0, 0.16, bandT) * (1.0 - smoothstep(0.84, 1.0, bandT));
                    // Feather cleanly down toward the horizon clouds so ends dissolve dreamily!
                    float heightFade = smoothstep(0.08, 0.42, i.uv.y);
                    // Gentle dreamy shimmer ripple along the rainbow arc
                    float shimmer = 0.88 + 0.12 * sin(atan2(p.y, p.x) * 6.0 - t * 0.75);

                    // 6 soft pastel cotton-candy rainbow stops (inner lavender -> mint -> buttercream -> peach -> sakura-rose)
                    half3 cLav   = half3(0.84, 0.74, 1.00);
                    half3 cSky   = half3(0.76, 0.94, 1.00);
                    half3 cMint  = half3(0.82, 0.98, 0.90);
                    half3 cLemon = half3(1.00, 0.98, 0.82);
                    half3 cPeach = half3(1.00, 0.84, 0.78);
                    half3 cRose  = half3(1.00, 0.76, 0.90);

                    half3 col = lerp(cLav, cSky, smoothstep(0.02, 0.22, bandT));
                    col = lerp(col, cMint,  smoothstep(0.22, 0.42, bandT));
                    col = lerp(col, cLemon, smoothstep(0.42, 0.60, bandT));
                    col = lerp(col, cPeach, smoothstep(0.60, 0.78, bandT));
                    col = lerp(col, cRose,  smoothstep(0.78, 0.96, bandT));

                    half alpha = saturate(inArch * heightFade * shimmer * _Strength * (0.94 + 0.06 * _Beat));
                    return half4(col, alpha);
                }

                // Mode 4: Living Illustrated Gossamer Fairytale Butterflies!
                if (_Mode > 3.5)
                {
                    half4 tex = tex2D(_MainTex, i.uv);
                    if (tex.a < 0.02) discard;
                    float iridescence = 0.90 + 0.12 * sin(t * 3.2 + i.extra.x + i.uv.x * 4.5);
                    half3 col = saturate(tex.rgb * i.tint.rgb * iridescence);
                    return half4(col, tex.a * i.tint.a);
                }

                // Mode 3: Dreamy Warm Cream-Gold Fairytale Sunbeams outside the road lanes
                if (_Mode > 2.5)
                {
                    half across = 1.0 - abs(i.uv.x * 2.0 - 1.0);
                    across = across * across * (3.0 - 2.0 * across);
                    half down = smoothstep(0.14, 0.50, i.uv.y) * (1.0 - smoothstep(0.76, 1.0, i.uv.y));
                    half shimmer = 0.82 + 0.18 * vnoise(float2(i.uv.x * 3.0 + t * 0.12, i.uv.y * 4.2 - t * 0.15 + i.extra.x));
                    half3 col = lerp(_Tint.rgb, _Accent.rgb, smoothstep(0.20, 0.85, i.uv.y));
                    return half4(col, saturate(_Strength * across * down * shimmer * i.extra.y * (0.95 + 0.05 * _Beat)));
                }

                // Mode 2: Luminous Breathing Heart-Tree Doorway & Heart-Canopy Shimmer on Layer2 1.png (6286x1709, aspect 3.678)!
                if (_Mode > 1.5)
                {
                    half4 tex = tex2D(_MainTex, i.uv) * i.tint;
                    if (tex.a < 0.01) return tex;

                    float breath = 0.82 + 0.14 * sin(t * 2.1) + 0.04 * sin(t * 4.7 + 0.8);

                    // 1) Measured exact Heart Doorway core: UV (0.4999, 0.1673)
                    float2 dDoor = float2((i.uv.x - 0.500) * 3.678, i.uv.y - 0.167);
                    float doorCore = exp(-dot(dDoor * float2(2.6, 1.8), dDoor * float2(2.6, 1.8)) * 95.0);
                    float doorHalo = exp(-dot(dDoor * float2(1.4, 1.2), dDoor * float2(1.4, 1.2)) * 22.0) * 0.30;

                    // 2) Giant carved Heart emblem inside the pink tree crown: UV (0.500, 0.775)
                    float2 dCanopy = float2((i.uv.x - 0.500) * 3.678, i.uv.y - 0.775);
                    float canopyGlow = exp(-dot(dCanopy, dCanopy) * 28.0) * (0.65 + 0.35 * sin(t * 1.6 + 1.2)) * 0.22;

                    half3 pearl = half3(1.00, 0.96, 0.92);
                    half3 rose  = half3(1.00, 0.76, 0.90);
                    half3 addGlow = (pearl * (doorCore * 0.40 + canopyGlow * 0.55) + rose * (doorHalo + canopyGlow * 0.45)) * breath * (0.94 + 0.06 * _Beat);
                    return half4(saturate(tex.rgb + addGlow * tex.a), tex.a);
                }

                // Mode 1: Clean Static-Dot Removal Mask on Layer1 1.png!
                // Preserves 100% of ALL bottom pink scalloped foreground bushes (v <= 0.225) & BOTH foreground pink blossom trees,
                // while cleanly stripping every static painted white sky dot floating above them!
                if (_Mode > 0.5)
                {
                    half4 tex = tex2D(_MainTex, i.uv) * i.tint;
                    float2 uv = i.uv;

                    // Bottom scalloped foreground bushes reach up to v = 0.215 cleanly across left & right!
                    float bushes = 1.0 - smoothstep(0.215, 0.245, uv.y);

                    // Two cute foreground pink blossom trees measured at u=[0.268..0.386] & [0.614..0.732], v=[0.0..0.57]
                    float2 dL = (uv - float2(0.326, 0.34)) / float2(0.066, 0.245);
                    float2 dR = (uv - float2(0.674, 0.34)) / float2(0.066, 0.245);
                    float treeL = 1.0 - smoothstep(0.88, 1.04, length(dL));
                    float treeR = 1.0 - smoothstep(0.88, 1.04, length(dR));

                    float keep = saturate(max(bushes, max(treeL, treeR)));
                    return half4(tex.rgb, tex.a * keep);
                }

                // Mode 0: Delicate Frosted Sugar-Crystal Road-Curb Shimmer (strictly along outer curbs, ZERO center glare!)
                float x = i.world.x;
                float ax = abs(x);
                float z = i.world.z + _Travel;
                float dist = smoothstep(-50.0, -41.0, i.world.z) * (1.0 - smoothstep(10.0, 68.0, i.world.z));

                float edgeWave = vnoise(float2(z * 0.28, x * 0.9)) * 0.42;
                float curbFrost = smoothstep(2.46 + edgeWave, 3.16, ax);

                float2 cell = floor(float2(x * 5.8, z * 5.8));
                float h = hash21(cell);
                float2 f = frac(float2(x * 5.8, z * 5.8)) - (0.25 + 0.5 * float2(h, frac(h * 19.3)));
                float grain = smoothstep(0.20, 0.02, length(f)) * step(0.62, h);
                float twinkle = pow(saturate(sin(t * 4.5 + h * 51.0)), 6.0);

                half3 frostCol = lerp(_Accent.rgb, _Tint.rgb, saturate(0.55 + 0.45 * grain * twinkle));
                half alpha = saturate((curbFrost * 0.34 + curbFrost * grain * twinkle * 0.62) * _Strength * dist);
                return half4(frostCol, alpha);
            }
            ENDCG
        }
    }
}
