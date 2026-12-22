Shader "WallRush/Festival Air"
{
    Properties { _Tint ("Streaks", Color) = (0,0,0,0) }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "DisableBatching"="True" }
        Blend SrcAlpha One
        ZWrite Off
        ZTest Always
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 _Flow; // normalized distance, speed, RUSH, gate pulse
            half4 _Tint;
            struct v2f { float4 pos : SV_POSITION; half2 uv : TEXCOORD0; half4 color : COLOR; float2 screen : TEXCOORD1; };
            v2f vert(float4 v : POSITION, float4 seed : TEXCOORD0)
            {
                float speed = _Flow.y;
                float lift = _Flow.z;
                float pulse = _Flow.w;
                // Integer cycle counts keep all groups continuous over the causeway wrap.
                float t = frac(seed.x + _Flow.x * (6.0 + 2.0 * floor(seed.w * 3.0)));
                float extent = 0.18 + speed * 0.18 + pulse * 0.11 + lift * 0.13;
                float reach = lerp(0.52, 1.34, t * t) + v.y * extent;
                float width = (0.0045 + 0.003 * speed + 0.001 * lift) * (0.65 + seed.w);
                float2 delta = float2(v.z, seed.y);
                float2 p = float2(0, 0.318) + reach * delta;
                p += float2(-delta.y, delta.x) * width * v.x;
                v2f o;
                o.pos = float4(p.x, p.y * _ProjectionParams.x, 0.5, 1);
                o.uv = v.xy;
                o.screen = p;
                float fade = smoothstep(0.02, 0.45, t) * (1 - smoothstep(0.74, 1.0, t));
                float amount = saturate((0.32 + speed * 0.41 + pulse * 0.31 + lift * 0.14 - seed.z) * 12);
                half3 tint = lerp(half3(0.56,0.36,1), half3(0.61,0.81,1), saturate(seed.w + lift * 0.55));
                tint = lerp(tint, lerp(_Tint.rgb, 1.0, seed.w * 0.5), _Tint.a);
                o.color = half4(tint, amount * fade * (0.23 + speed * 0.17 + lift * 0.17 + pulse * 0.17));
                return o;
            }
            half4 frag(v2f i) : SV_Target
            {
                half across = saturate(1.0 - abs(i.uv.x));
                half along = smoothstep(0.0,0.8,i.uv.y) * (1 - smoothstep(0.8,1.0,i.uv.y));
                // Streaks live only at the left and right edges; never across the play area in the middle.
                half edge = smoothstep(0.5, 0.85, abs(i.screen.x));
                return half4(i.color.rgb, i.color.a * across * across * along * edge);
            }
            ENDCG
        }
    }
}
