// Theme (6) underwater light. _Mode 0: caustic ripples on the road and seabed (world-space, scroll with the road).
// _Mode 1: slanted light shafts from the surface that sway, drift past with the road and fade near the camera.
Shader "WallRush/Underwater Light"
{
    Properties
    {
        _Tint ("Light", Color) = (0.62, 1, 0.95, 1)
        _Strength ("Strength", Float) = 0.2
        _Mode ("Mode", Float) = 0
        _Travel ("Travel", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent-10" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha One
        ZWrite Off
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            half4 _Tint;
            float _Strength, _Mode, _Travel;
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float2 uv : TEXCOORD1; float fade : TEXCOORD2; };

            v2f vert(float4 v : POSITION, float2 uv : TEXCOORD0, float4 seed : TEXCOORD1)
            {
                float3 w = mul(unity_ObjectToWorld, v).xyz;
                float fade = 1;
                if (_Mode > 0.5)
                {
                    // seed.x = start z, seed.y = sway phase. Shafts loop every 96 units and lean with a slow sway.
                    float z = 70 - frac((70 - seed.x + _Travel) / 96.0) * 96.0;
                    float t = _Time.y * 0.35 + seed.y;
                    w.z += z;
                    w.x += (uv.y) * (1.6 * sin(t) + 0.8 * sin(t * 1.7));
                    fade = smoothstep(-48, -30, w.z) * (1 - smoothstep(40, 70, w.z));
                }
                v2f o;
                o.pos = UnityWorldToClipPos(w);
                o.world = w;
                o.uv = uv;
                o.fade = fade;
                return o;
            }

            // Warped light web: bright wavy lines where the warped grid crosses zero, dark cells between.
            float caustic(float2 p, float t)
            {
                float2 q = p;
                q += 0.9 * float2(sin(q.y * 1.7 + t), cos(q.x * 1.3 - t * 0.8));
                q += 0.55 * float2(sin(q.y * 2.3 - t * 1.1), cos(q.x * 2.1 + t * 0.9));
                float a = abs(sin(q.x) * sin(q.y));
                float b = abs(sin(q.x * 1.7 + 1.3) * sin(q.y * 1.7 - 0.7));
                return pow(saturate(1 - a * 3.0), 5) * 0.75 + pow(saturate(1 - b * 3.5), 6) * 0.45;
            }

            half4 frag(v2f i) : SV_Target
            {
                if (_Mode > 0.5)
                {
                    // Bright at the surface, fading toward the seabed; soft edges across the beam.
                    half across = 1 - abs(i.uv.x * 2 - 1);
                    half down = smoothstep(0.0, 0.45, i.uv.y) * (1 - smoothstep(0.75, 1.0, i.uv.y));
                    half flicker = 0.8 + 0.2 * sin(_Time.y * 1.3 + i.world.x * 0.7);
                    return half4(_Tint.rgb, _Strength * across * across * down * flicker * i.fade);
                }
                float2 p = float2(i.world.x, i.world.z + _Travel) * 0.55;
                half c = caustic(p, _Time.y * 0.55);
                // Fade with distance (fog) and right under the camera.
                half dist = (1 - smoothstep(10, 100, i.world.z)) * smoothstep(-50, -38, i.world.z);
                return half4(_Tint.rgb, saturate(c) * _Strength * dist);
            }
            ENDCG
        }
    }
}
