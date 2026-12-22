Shader "WallRush/Face"
{
    Properties
    {
        _Low ("Low Tint", Vector) = (0.105, 0.034, 0.39, 1)
        _High ("High Tint", Vector) = (0.45, 0.31, 0.96, 1)
        _Visibility ("Visibility", Vector) = (1, 1, 0, 0)
        _Mono ("Monochrome", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent-10" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Offset -2, -2
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float4 _Edges[5];
            float4 _Visibility;
            float4 _Low, _High;
            float _Mono;
            struct v2f { float4 pos : SV_POSITION; float4 sides : TEXCOORD0; float4 cap : TEXCOORD1; };
            v2f vert(float4 vertex : POSITION, float2 uv : TEXCOORD0)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(vertex);
                float3 p = float3(vertex.xy * 100.0, 1.0);
                o.sides = float4(dot(_Edges[0].xyz, p), dot(_Edges[1].xyz, p),
                                 dot(_Edges[2].xyz, p), dot(_Edges[3].xyz, p));
                o.cap = float4(dot(_Edges[4].xyz, p), p.y, uv.x, p.x);
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                clip(i.cap.z - 0.5);
                float2 sides = min(i.sides.xy, i.sides.zw);
                float d = min(min(sides.x, sides.y), i.cap.x);
                float aa = max(0.001, fwidth(d) * 0.62);
                half stroke = smoothstep(0.022-aa, 0.022+aa, d) * (1-smoothstep(0.103-aa, 0.103+aa, d));
                half fill = smoothstep(0.11, 0.21, d);
                half3 glass = lerp(_Low.rgb, _High.rgb, saturate(i.cap.y * 0.7 + 0.5));
                half2 p = i.cap.wy;
                glass *= 0.64 + 0.27 * step(abs(p.x), abs(p.y)) + 0.23 * step(0, p.x);
                half3 darkInk = lerp(half3(0.006, 0.004, 0.033), half3(0.014, 0.014, 0.014), _Mono);
                half3 ink = lerp(darkInk, glass, fill);
                half3 ice = lerp(half3(0.74, 0.76, 1), half3(1, 0.98, 1), saturate(0.65+i.cap.y));
                ice = lerp(ice, half3(0.95, 0.95, 0.95), _Mono);
                half alpha = lerp(1, 0.89 * _Visibility.y, fill);
                return half4(lerp(ink, ice, stroke), alpha * _Visibility.x);
            }
            ENDCG
        }
    }
}
