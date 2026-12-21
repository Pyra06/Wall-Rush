// Theme (4) Event Horizon — Floating Hollow Translucent Clocks & Counter-Rotating Astrolabe Gear Echoes:
// Completely hollow interior so gameplay vision stays 100% unobstructed while live working hands tick in 3D space.
Shader "WallRush/Orbit Clock"
{
    Properties
    {
        _Tint ("Primary silver-blue tint", Color) = (0.62, 0.77, 0.85, 1)
        _Accent ("Secondary cyan tint", Color) = (0.30, 0.89, 1.0, 1)
        _Strength ("Strength", Float) = 0.34
        [HideInInspector] _SrcBlend ("SrcBlend", Float) = 5
        [HideInInspector] _DstBlend ("DstBlend", Float) = 1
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

            half4 _Tint, _Accent;
            float _Strength;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 col : COLOR;
            };

            float segDist(float2 p, float2 a, float2 b)
            {
                float2 pa = p - a, ba = b - a;
                float h = saturate(dot(pa, ba) / max(1e-5, dot(ba, ba)));
                return length(pa - ba * h);
            }

            v2f vert(float4 v : POSITION, float2 uv : TEXCOORD0, half4 color : COLOR)
            {
                float3 w = mul(unity_ObjectToWorld, v).xyz;
                v2f o;
                o.pos = UnityWorldToClipPos(w);
                o.uv = uv;
                o.col = color;
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                float2 q = i.uv * 2.0 - 1.0;
                float r = length(q);
                if (r > 1.02) return half4(0, 0, 0, 0);

                float phase = i.col.r * 6.2831853;
                float style = i.col.g; // < 0.5 = hollow skeleton clock with working hands; >= 0.5 = hollow gear ring
                float cyanMix = i.col.b;
                float alpha = i.col.a;
                float t = _Time.y;
                float ang = atan2(q.x, q.y);
                if (ang < 0.0) ang += 6.2831853;

                half goldInk = 0.0;
                half cyanInk = 0.0;

                if (style < 0.5)
                {
                    // HOLLOW SKELETON CLOCK FACE (completely transparent center — never blocks vision!)
                    goldInk += exp(-abs(r - 0.90) * 44.0) * 0.95;
                    goldInk += exp(-abs(r - 0.82) * 52.0) * 0.65;
                    goldInk += exp(-abs(r - 0.62) * 54.0) * 0.50;
                    goldInk += exp(-abs(r - 0.08) * 58.0) * 0.85;

                    // 12 crisp hour radial ticks + 48 delicate minute dashes
                    float hFrac = frac((ang / 6.2831853) * 12.0 + 0.5) - 0.5;
                    float mFrac = frac((ang / 6.2831853) * 48.0 + 0.5) - 0.5;
                    half hTicks = exp(-abs(hFrac) * 28.0) * smoothstep(0.62, 0.65, r) * smoothstep(0.82, 0.79, r);
                    half mTicks = exp(-abs(mFrac) * 18.0) * smoothstep(0.82, 0.84, r) * smoothstep(0.90, 0.88, r) * 0.58;
                    // 4 cardinal diamond accents at XII, III, VI, IX
                    float cFrac = frac((ang / 6.2831853) * 4.0 + 0.5) - 0.5;
                    half cardinals = exp(-abs(cFrac) * 18.0) * exp(-abs(r - 0.72) * 24.0) * 0.90;
                    goldInk += hTicks * 0.88 + mTicks + cardinals;

                    // Live working Hour, Minute, and Swiss-ticking Second hands!
                    float tickT = t * 1.5 + phase;
                    float tickStep = floor(tickT) + smoothstep(0.0, 0.22, frac(tickT));
                    float hrA  = phase * 1.3 + t * 0.22;
                    float minA = phase * 2.1 + t * 1.15;
                    float secA = phase * 0.7 + tickStep * 0.52;

                    half hrH  = exp(-segDist(q, float2(0, 0), float2(sin(hrA),  cos(hrA))  * 0.44) * 40.0) * 0.95;
                    half minH = exp(-segDist(q, float2(0, 0), float2(sin(minA), cos(minA)) * 0.64) * 50.0) * 0.92;
                    half secH = exp(-segDist(q, float2(0, 0), float2(sin(secA), cos(secA)) * 0.78) * 68.0) * 0.95;
                    goldInk += hrH + minH;
                    cyanInk += secH + exp(-abs(r - 0.62) * 48.0) * 0.35;

                    // Crisp thin rim sheen only (zero blurry haze — interior stays 100% crystal hollow!)
                    half rimHalo = exp(-abs(r - 0.86) * 24.0) * 0.14;
                    goldInk += rimHalo;
                }
                else
                {
                    // HOLLOW COUNTER-ROTATING CELESTIAL GEAR / ASTROLABE RING ECHO
                    float aSpin = ang + t * (0.45 + 0.25 * cyanMix) + phase;
                    float teeth = frac((aSpin / 6.2831853) * 16.0 + 0.5) - 0.5;
                    half toothBand = smoothstep(0.26, 0.12, abs(teeth)) * smoothstep(0.76, 0.79, r) * smoothstep(0.92, 0.89, r);
                    goldInk += toothBand * 0.85;
                    goldInk += exp(-abs(r - 0.77) * 48.0) * 0.92;
                    goldInk += exp(-abs(r - 0.66) * 56.0) * 0.55;
                    goldInk += exp(-abs(r - 0.20) * 54.0) * 0.78;
                    // 6 slender skeletal spokes
                    float spk = frac((aSpin / 6.2831853) * 6.0 + 0.5) - 0.5;
                    half spokes = exp(-abs(spk) * 34.0) * smoothstep(0.20, 0.23, r) * smoothstep(0.67, 0.64, r) * 0.78;
                    goldInk += spokes;
                    // Inner counter-rotating cyan astrolabe ring
                    float aRev = ang - t * 0.75 - phase;
                    float revDots = frac((aRev / 6.2831853) * 24.0 + 0.5) - 0.5;
                    cyanInk += exp(-abs(r - 0.46) * 56.0) * 0.65
                             + exp(-abs(revDots) * 16.0) * exp(-abs(r - 0.46) * 26.0) * 0.75;
                }

                half3 baseTint = lerp(_Tint.rgb, _Accent.rgb, cyanMix * 0.45);
                half3 col = baseTint * saturate(goldInk) + _Accent.rgb * saturate(cyanInk);
                half shimmer = 0.84 + 0.16 * sin(t * 2.4 + phase * 3.0);
                half outA = saturate((goldInk + cyanInk) * alpha * _Strength * shimmer);
                return half4(col, outA);
            }
            ENDCG
        }
    }
}
