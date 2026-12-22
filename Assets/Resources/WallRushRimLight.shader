// Extra material on the player body: lights the faces that look at the camera, strongest along their outer edge.
Shader "WallRush/RimLight"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _Center ("Body Center (world)", Vector) = (0,0,0,0)
        _Radius ("Body Radius", Float) = 1
        _Fill ("Fill", Float) = 0.2
    }
    SubShader
    {
        Tags { "Queue"="Transparent-10" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Offset -1, -1
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Color; float4 _Center; float _Radius, _Fill;
            struct v2f { float4 pos : SV_POSITION; float3 w : TEXCOORD0; };
            v2f vert (float4 v : POSITION)
            {
                v2f o;
                o.w = mul(unity_ObjectToWorld, v).xyz;
                o.pos = UnityWorldToClipPos(o.w);
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                float3 n = normalize(cross(ddx(i.w), ddy(i.w)));
                float facing = saturate(abs(dot(n, normalize(_WorldSpaceCameraPos - i.w))));
                float r = saturate(length(i.w.xy - _Center.xy) / _Radius);
                return fixed4(_Color.rgb, _Color.a * facing * (_Fill + (1 - _Fill) * r * r));
            }
            ENDCG
        }
    }
}
