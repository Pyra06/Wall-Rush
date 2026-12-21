Shader "WallRush/Valley"
{
    Properties { _Seconds ("Sky time", Float) = 0  _Rolling ("Rolling hills", Float) = 0  _DepthScale ("Range", Float) = 1 }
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
            #include "CitadelDistance.cginc"

            float _Seconds, _Rolling, _DepthScale;
            struct v2f { float4 pos : SV_POSITION; half3 tint : COLOR; float3 world : TEXCOORD0; };

            v2f vert(float4 v : POSITION, half4 color : COLOR, float2 cloth : TEXCOORD0)
            {
                v2f o;
                float wind = cloth.x;
                if (wind > 0.001)
                {
                    // Calm, majestic moonlit breeze on the Citadel spire banner (slowed ~48% from earlier rapid flutter).
                    float flex = wind * (0.35 + 0.65 * wind);
                    float wave = _Seconds * 2.45 - wind * 3.4;
                    float ripple = sin(wave) + 0.22 * sin(wave * 1.65);
                    v.y += flex * 0.36 * ripple;
                    v.z += flex * 0.28 * ripple;
                    color.rgb *= 1.0 + flex * 0.20 * cos(wave);
                }
                color.a = saturate(color.a);
                float3 world = mul(unity_ObjectToWorld, v).xyz;
                world.y -= _Rolling * BankDrop(world.z);
                o.pos = UnityWorldToClipPos(world);
                float3 view = (world - _WorldSpaceCameraPos) / _DepthScale;
                o.world = (world - float3(0,4.36,-50.5)) / _DepthScale + float3(0,4.36,-50.5);
                float air = smoothstep(60, 340, view.z);
                float mist = 1.0 - smoothstep(0, 10, o.world.y);
                half3 haze = half3(0.154, 0.052, 0.32);
                half fog = (0.74 * air + 0.07 * mist) * (1 - color.a);
                o.tint = lerp(color.rgb * (1 + 0.13 * color.a), haze, fog);
                o.tint = lerp(o.tint, half3(0.051,0.017,0.126), _Rolling * smoothstep(52,108,view.z) * 0.84);
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                float drift = i.world.x * 0.126 - _Seconds * 0.57;
                float veil = i.world.y - 2.7 - 1.45 * sin(drift) - 0.77 * sin(drift * 1.9 + i.world.z * 0.062);
                float wisps = exp2(-veil * veil * 0.31) * smoothstep(0, 65, i.world.z);
                return half4(i.tint + half3(0.041,0.026,0.096) * wisps, 1);
            }
            ENDCG
        }
    }
}
