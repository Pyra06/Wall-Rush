Shader "WallRush/Causeway"
{
    Properties
    {
        _Landscape ("Surface", Float) = 0
        _Travel ("Lantern phase", Float) = 0
        _Mist ("Distance", Vector) = (0.051,0.017,0.126,1)
        _FarTint ("Horizon transition", Vector) = (0,0,0,0)
        _Lamp ("Light pool", Vector) = (0.39,0.154,0.034,1)
        _LampX ("Lamp distance from centre", Float) = 3.72
        _Trim ("Edge", Vector) = (0.46,0.31,1,1)
    }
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
            half _Landscape;
            half3 _Mist, _Lamp, _Trim;
            float _LampX;
            half4 _FarTint;
            float _Travel;
            float4 _Flow;
            float _Seconds;
            struct v2f { float4 pos : SV_POSITION; half3 tint : COLOR; float3 world : TEXCOORD0; };
            v2f vert(float4 vertex : POSITION, half4 color : COLOR, float4 bend : TEXCOORD1)
            {
                v2f o;
                // Negative vertex alpha marks the free edge of the pennant fabric.
                float wind = saturate(-color.a);
                vertex.x += wind * 0.052 * sin(2.4 * _Seconds + vertex.x * 2.9);
                vertex.z += wind * 0.26 * sin(3.1 * _Seconds + vertex.x * 4.3);
                float phase = 1.62 * _Seconds + bend.y;
                float gust = sin(phase) + 0.22 * sin(2.37 * phase);
                vertex.x += bend.x * gust;
                vertex.y += bend.z * gust;
                float shimmer = saturate(sin(phase * 1.47 + vertex.y * 2.5));
                color.rgb *= 1 + step(0.001,abs(bend.y)) * bend.w * shimmer * shimmer * shimmer;
                if (color.a > 0.7)
                    color.rgb *= 0.94 + 0.09 * sin(_Seconds*5.7 + vertex.z*3.1);
                float3 w = mul(unity_ObjectToWorld, vertex).xyz;
                if (_Landscape < 1.5) w.y -= BankDrop(w.z);
                float z = w.z - _WorldSpaceCameraPos.z;
                o.pos = UnityWorldToClipPos(w);
                o.world = w;
                half3 tint = color.rgb * (1.0 + saturate(color.a) * 0.32);
                float fog = smoothstep(24, 100, z);
                o.tint = lerp(tint, _Mist, fog * (0.89 + 0.11 * smoothstep(69, 100, z)));
                o.tint = lerp(o.tint, _FarTint.rgb, _FarTint.a * smoothstep(756, 864, w.z));
                return o;
            }
            half4 frag(v2f i) : SV_Target
            {
                float3 w = i.world;
                half3 color = i.tint;
                if (_Landscape > 0.5)
                {
                    // A stationary hill and a moving path share the same pool of warm light.
                    float dz = w.z + 52.0 + _Travel - (w.x < 0 ? 1.5 : 4.5);
                    dz -= 12.0 * floor(dz / 12.0 + 0.5);
                    float2 r = float2((abs(w.x) - _LampX) * 1.23, dz * 0.74);
                    // Theme (1) sets _LampX = 3.6 and has no light pool on the ground: only the lanterns glow.
                    half light = _LampX < 3.7 ? 0 : saturate(1.0 - 0.35 * dot(r,r));
                    half ground = 1 - smoothstep(-0.78, -0.53, w.y);
                    color += _Lamp * light * light * ground * saturate(1.0 - (w.z + 34.0) / 34.0);
                    // Only the raised inner bevel catches the travelling pulse.
                    half edge = saturate(1.0 - 12 * abs(abs(w.x) - 3.155)) * smoothstep(-0.94, -0.86, w.y);
                    float head = frac((w.z + 52.0 + _Flow.x + 1.0) / 12.0);
                    half sweep = saturate(1.0 - head * (7.0 - _Flow.y * 3.0));
                    half3 glint = lerp(_Trim, half3(0.59, 0.8, 1.0), _Flow.z);
                    color += glint * edge * sweep * _Flow.w * saturate((-w.z - 6.0) * 0.06);
                }
                return half4(color, 1);
            }
            ENDCG
        }
    }
}
