// Cheap unlit transparent shader used by every runtime effect (particles, road markings, glows).
// _DstBlend: 1 (One) = additive glow for dark themes, 10 (OneMinusSrcAlpha) = normal blend for light themes.
Shader "WallRush/Fx"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _DstBlend ("Dst Blend", Float) = 1
        _FadeNear ("Fade Start Distance", Float) = 0
        _FadeFar ("Fade End Distance (0 = off)", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha [_DstBlend]
        ZWrite Off
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;
            float _FadeNear, _FadeFar;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.color = v.color * _Color;
                if (_FadeFar > 0)
                {
                    float depth = -UnityObjectToViewPos(v.vertex).z;
                    o.color.a *= saturate((_FadeFar - depth) / max(0.001, _FadeFar - _FadeNear));
                }
                return o;
            }

            fixed4 frag (v2f i) : SV_Target { return tex2D(_MainTex, i.uv) * i.color; }
            ENDCG
        }
    }
}
