// Theme (7) desert sand & atmosphere.
// _Mode 0: clean, subtle golden dune-sand drifting softly onto the outer road curbs (never dark/black, never glossy white).
// _Mode 1: additive warm golden desert sunbeams outside the lanes.
Shader "WallRush/Desert Atmosphere"
{
    Properties
    {
        _Tint ("Sunlit dune sand", Color) = (0.97, 0.78, 0.50, 1)
        _MidTint ("Dune sand body", Color) = (0.93, 0.69, 0.42, 1)
        _Strength ("Strength", Float) = 0.55
        _Mode ("Mode", Float) = 0
        _Travel ("Travel", Float) = 0
        [HideInInspector] _SrcBlend ("SrcBlend", Float) = 5
        [HideInInspector] _DstBlend ("DstBlend", Float) = 10
    }
    SubShader
    {
        Tags { "Queue"="Transparent-10" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend [_SrcBlend] [_DstBlend]
        ZWrite Off
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            half4 _Tint, _MidTint;
            float _Strength, _Mode, _Travel;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                float2 uv : TEXCOORD1;
                float fade : TEXCOORD2;
            };

            float hash2(float2 p)
            {
                p = frac(p * float2(0.3183099, 0.3678794) + 0.1);
                p += dot(p, p.yx + 19.19);
                return frac(p.x * p.y);
            }

            float vnoise2(float2 x)
            {
                float2 i = floor(x), f = frac(x);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(hash2(i), hash2(i + float2(1, 0)), f.x),
                            lerp(hash2(i + float2(0, 1)), hash2(i + float2(1, 1)), f.x), f.y);
            }

            float fbm(float2 p)
            {
                return vnoise2(p) * 0.55 + vnoise2(p * 2.13 + 5.7) * 0.30 + vnoise2(p * 4.41 + 11.3) * 0.15;
            }

            v2f vert(float4 v : POSITION, float2 uv : TEXCOORD0, float4 seed : TEXCOORD1)
            {
                float3 w = mul(unity_ObjectToWorld, v).xyz;
                float fade = 1;
                if (_Mode > 0.5)
                {
                    float z = 70.0 - frac((70.0 - seed.x + _Travel) / 96.0) * 96.0;
                    float t = _Time.y * 0.28 + seed.y;
                    w.z += z;
                    w.x += uv.y * (0.9 * sin(t) + 0.45 * cos(t * 1.6));
                    fade = smoothstep(-48.0, -28.0, w.z) * (1.0 - smoothstep(36.0, 68.0, w.z));
                }
                v2f o;
                o.pos = UnityWorldToClipPos(w);
                o.world = w;
                o.uv = uv;
                o.fade = fade;
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                if (_Mode > 0.5)
                {
                    half across = 1.0 - abs(i.uv.x * 2.0 - 1.0);
                    half down = smoothstep(0.14, 0.54, i.uv.y) * (1.0 - smoothstep(0.80, 1.0, i.uv.y));
                    half dust = 0.85 + 0.15 * sin(_Time.y * 1.1 + i.world.x * 0.5 + i.uv.y * 4.0);
                    return half4(_Tint.rgb, _Strength * across * across * down * dust * i.fade);
                }

                // _Mode 0: Keep the playable road surface clean; only drift natural golden dune-sand (#f0b26a..#f7c782)
                // gently over the outer road curbs, plus faint warm sand-grain shimmer in the wind (never dark/black!).
                float x = i.world.x;
                float ax = abs(x);
                float z = i.world.z + _Travel;
                float camDist = i.world.z - _WorldSpaceCameraPos.z;
                half dist = (1.0 - smoothstep(12.0, 86.0, i.world.z)) * smoothstep(-51.0, -40.0, i.world.z);
                half nearDetail = 1.0 - smoothstep(16.0, 52.0, camDist);

                // Soft scalloped sand drift along the outer curb edge only (|x| = 2.30 .. 3.22)
                float tongue = fbm(float2(z * 0.18, x * 0.6));
                half curbSand = smoothstep(2.25 + tongue * 0.65, 3.18, ax);

                // Subtle ripple & fine sand grain inside the curb drift
                float rPhase = (x * 2.2 + z * 1.35 + 0.5 * sin(z * 0.5 + x)) * 2.8;
                half crest = smoothstep(0.1, 0.95, sin(rPhase + 0.4 * sin(rPhase)));
                half grit = (vnoise2(float2(x, z) * 28.0) - 0.5) * 0.35 * nearDetail;

                half3 sandCol = lerp(_MidTint.rgb, _Tint.rgb, saturate(crest * 0.65 + 0.25 + grit));
                half alpha = saturate(curbSand * (0.55 + 0.20 * crest) * _Strength * dist);
                return half4(sandCol, alpha);
            }
            ENDCG
        }
    }
}
