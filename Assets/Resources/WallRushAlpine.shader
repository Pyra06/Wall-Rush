// Theme (2) Alpine snow & winter atmosphere.
// _Mode 0: pillowy fresh snowdrifts banking over the outer road curbs + subtle frozen ice-glaze sparkle (clean playable lanes).
// _Mode 1: cool silvery-blue winter sky light shafts outside the lanes.
Shader "WallRush/Alpine Atmosphere"
{
    Properties
    {
        _Tint ("Fresh powder snow", Color) = (0.96, 0.99, 1.0, 1)
        _MidTint ("Glacier snow shadow", Color) = (0.78, 0.87, 0.96, 1)
        _IceTint ("Frost ice sheen", Color) = (0.68, 0.90, 1.0, 1)
        _Strength ("Strength", Float) = 0.65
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

            half4 _Tint, _MidTint, _IceTint;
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
                p.y -= 216.0 * floor(p.y / 216.0);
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
                return vnoise2(p) * 0.55 + vnoise2(p * 2.0 + 5.7) * 0.30 + vnoise2(p * 4.0 + 11.3) * 0.15;
            }

            v2f vert(float4 v : POSITION, float2 uv : TEXCOORD0, float4 seed : TEXCOORD1)
            {
                float3 w = mul(unity_ObjectToWorld, v).xyz;
                float fade = 1;
                if (_Mode > 0.5)
                {
                    float z = 72.0 - frac((72.0 - seed.x + _Travel) / 96.0) * 96.0;
                    float t = _Time.y * 0.24 + seed.y;
                    w.z += z;
                    w.x += uv.y * (0.75 * sin(t) + 0.35 * cos(t * 1.5));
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
                    half down = smoothstep(0.14, 0.54, i.uv.y) * (1.0 - smoothstep(0.82, 1.0, i.uv.y));
                    half shimmer = 0.85 + 0.15 * sin(_Time.y * 1.2 + i.world.x * 0.6 + i.uv.y * 4.5);
                    return half4(_Tint.rgb, _Strength * across * across * down * shimmer * i.fade);
                }

                // _Mode 0: Soft scalloped powder snowdrifts along the outer road curbs + subtle frozen rime-frost shimmer
                float x = i.world.x;
                float ax = abs(x);
                float z = i.world.z + _Travel;
                float camDist = i.world.z - _WorldSpaceCameraPos.z;
                half dist = (1.0 - smoothstep(14.0, 88.0, i.world.z)) * smoothstep(-51.0, -40.0, i.world.z);
                half nearDetail = 1.0 - smoothstep(14.0, 50.0, camDist);

                // Pillowy scalloped snowdrifts banking gently onto the outer edges of the road (|x| = 2.25 .. 3.22)
                float tongue = fbm(float2(z * 0.1666667, x * 0.55));
                half curbSnow = smoothstep(2.18 + tongue * 0.72, 3.16, ax);

                // Soft wind-rippled snow crest & subtle frosty ice patch rime near road shoulders
                float rPhase = x * 2.4 + z * 1.3962634 + 0.6 * sin(z * 0.4363323 + x);
                half crest = smoothstep(0.08, 0.94, sin(rPhase + 0.35 * sin(rPhase)));
                float frostPatch = smoothstep(0.58, 0.86, fbm(float2(z * 0.25, x * 0.75 + 2.1))) * smoothstep(0.6, 2.5, ax);

                // Crisp pinpoint ice sparkles on the snow curb and rime patches
                float2 cell = floor(float2(x * 7.5, z * 7.0));
                float h = hash2(cell);
                float2 f = frac(float2(x * 7.5, z * 7.0)) - (0.25 + 0.5 * float2(h, frac(h * 19.1)));
                half sparkle = smoothstep(0.18, 0.02, length(f)) * pow(saturate(sin(_Time.y * 4.6 + h * 53.0 + _WorldSpaceCameraPos.x * 2.6)), 14.0) * step(0.66, h) * nearDetail;

                half3 snowCol = lerp(_MidTint.rgb, _Tint.rgb, saturate(crest * 0.65 + 0.28));
                half3 finalCol = lerp(_IceTint.rgb, snowCol, saturate(curbSnow * 1.5)) + half3(0.45, 0.65, 0.85) * sparkle;
                half alpha = saturate((curbSnow * (0.64 + 0.18 * crest) + frostPatch * 0.15 + sparkle * 0.45 * saturate(curbSnow + frostPatch)) * _Strength * dist);
                return half4(finalCol, alpha);
            }
            ENDCG
        }
    }
}
