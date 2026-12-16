// Roadside props: baked light in the vertex colour, vertex alpha = how much the part glows (pulses with the beat).
Shader "WallRush/Prop"
{
    Properties { _Beat ("Beat", Float) = 0  _Fog ("Distance Tint", Color) = (0,0,0,0.5) }
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _Beat; float4 _Fog;
            struct appdata { float4 vertex : POSITION; float4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float4 color : COLOR; };
            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                float depth = -UnityObjectToViewPos(v.vertex).z;
                float fog = saturate((depth - 25) / 50) * _Fog.a * (1 - v.color.a * 0.6);
                float3 c = v.color.rgb * (1 + v.color.a * (0.15 + _Beat * 0.55));
                o.color = float4(lerp(c, _Fog.rgb, fog), 1);
                return o;
            }
            fixed4 frag (v2f i) : SV_Target { return i.color; }
            ENDCG
        }
    }
}
