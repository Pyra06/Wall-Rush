// Extra materials on the player body.
// Pass order: material 1 = this shader: a slightly larger copy drawn behind the body, so only its rim shows.
Shader "WallRush/Outline"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _Center ("Body Center (world)", Vector) = (0,0,0,0)
        _Width ("Width", Float) = 0.1
    }
    SubShader
    {
        Tags { "Queue"="Geometry+10" "RenderType"="Opaque" }
        Cull Front
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Color; float4 _Center; float _Width;
            float4 vert (float4 v : POSITION) : SV_POSITION
            {
                float3 w = mul(unity_ObjectToWorld, v).xyz;
                return UnityWorldToClipPos(_Center.xyz + (w - _Center.xyz) * (1 + _Width));
            }
            fixed4 frag () : SV_Target { return _Color; }
            ENDCG
        }
    }
}
