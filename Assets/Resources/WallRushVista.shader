Shader "WallRush/Vista"
{
    Properties { _Mist ("Haze", Color) = (0,0,0,1) _Haze ("Haze weight", Float) = 1 }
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
            float _Seconds, _Haze;
            half3 _Mist;
            struct v2f { float4 pos : SV_POSITION; half3 tint : COLOR; };
            v2f vert(float4 v : POSITION, float4 c : COLOR)
            {
                // Negative alpha is a signed flex weight, painted only on the moving tips.
                float phase = _Seconds * 2.6 + unity_ObjectToWorld._m13 * 1.17;
                if (c.a < -1.0)
                    v.z += (-1 - c.a) * 0.43 * sin(phase * 3.7 + v.x * 2);
                else if (c.a < 0)
                    v.y += (-c.a) * sin(phase - abs(v.z) * 0.78);
                float3 world = mul(unity_ObjectToWorld, v).xyz;
                float z = world.z - _WorldSpaceCameraPos.z;
                float fog = _Haze * (0.68 * smoothstep(194, 845, z) + 0.12 * (1-smoothstep(0,23,world.y)));
                half glow = saturate(c.a);
                v2f o;
                o.pos = UnityWorldToClipPos(world);
                o.tint = lerp(c.rgb * (1 + glow * (0.31 + 0.11*sin(phase + v.x))), _Mist, fog*(1-glow*0.57));
                return o;
            }
            half4 frag(v2f i) : SV_Target { return half4(i.tint, 1); }
            ENDCG
        }
    }
}
