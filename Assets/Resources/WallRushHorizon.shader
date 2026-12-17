Shader "WallRush/Horizon"
{
    Properties { _Mist ("Distance tint", Color) = (0,0,0,1) }
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" "DisableBatching"="True" }
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _Seconds;
            half3 _Mist;
            struct v2f { float4 pos:SV_POSITION; float height:TEXCOORD0; half3 rgb:COLOR; };
            v2f vert(float4 v:POSITION, half4 c:COLOR)
            {
                v2f o;
                o.pos=UnityObjectToClipPos(v);
                o.height=mul(unity_ObjectToWorld,v).y + 30;
                o.rgb=c.rgb*(1 + saturate(c.a)*(0.22+0.08*sin(_Seconds*2.1+v.x)));
                return o;
            }
            half4 frag(v2f i):SV_Target
            {
                float ground=1-smoothstep(-3,15,i.height);
                return half4(lerp(i.rgb,_Mist,saturate(0.10+ground*0.97)),1);
            }
            ENDCG
        }
    }
}
