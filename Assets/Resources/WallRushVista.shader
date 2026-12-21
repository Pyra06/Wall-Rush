Shader "WallRush/Vista"
{
    Properties { _Mist ("Haze", Color) = (0,0,0,1) _Haze ("Haze weight", Float) = 1 _Grain ("Surface rock grain", Float) = 0 }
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
            float _Seconds, _Haze, _Grain;
            half3 _Mist;
            struct v2f { float4 pos : SV_POSITION; half3 tint : COLOR; float3 obj : TEXCOORD0; };
            float hash3(float3 p)
            {
                p = frac(p * 0.3183099 + 0.1);
                p *= 17.0;
                return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
            }
            float vnoise(float3 x)
            {
                float3 i = floor(x), f = frac(x);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(lerp(hash3(i), hash3(i + float3(1, 0, 0)), f.x), lerp(hash3(i + float3(0, 1, 0)), hash3(i + float3(1, 1, 0)), f.x), f.y),
                            lerp(lerp(hash3(i + float3(0, 0, 1)), hash3(i + float3(1, 0, 1)), f.x), lerp(hash3(i + float3(0, 1, 1)), hash3(i + float3(1, 1, 1)), f.x), f.y), f.z);
            }
            v2f vert(float4 v : POSITION, float4 c : COLOR, float2 flex : TEXCOORD0)
            {
                // PropMesh.Quad writes flex weights into TEXCOORD0.x (Float32; Color.a is clamped to 0..1 by UNorm8).
                // flex.x > 1.0 = fish tail/fin wag; 0 < flex.x <= 1.0 = articulated bird/butterfly/bat wing flap & glide.
                float seed = unity_ObjectToWorld._m03 * 0.31 + unity_ObjectToWorld._m13 * 1.17;
                float phase = _Seconds * 2.6 + seed;
                if (flex.x > 1.0)
                {
                    v.z += (flex.x - 1.0) * 0.43 * sin(phase * 3.7 + v.x * 2.0);
                }
                else if (flex.x > 0.001)
                {
                    // Natural flap-and-soar rhythm: ~3-4 fluid articulated wingbeats followed by an effortless thermal glide.
                    float cycle = frac((_Seconds + seed * 1.7) * 0.21);
                    float flapping = smoothstep(0.0, 0.11, cycle) * (1.0 - smoothstep(0.54, 0.68, cycle));
                    float beat = _Seconds * 7.4 + seed * 2.9;
                    // Outer wingtips lag the inner shoulder slightly for a curved, organic wing stroke.
                    float stroke = sin(beat - flex.x * 1.25);
                    float glideLift = 0.16 * flex.x + 0.07 * flex.x * sin(_Seconds * 1.7 + seed);
                    float dy = flex.x * flapping * 0.64 * stroke + (1.0 - flapping) * glideLift;
                    v.y += dy;
                    // Keep wing length constant by tucking Z slightly at peak vertical excursion.
                    v.z -= sign(v.z) * flex.x * flex.x * flapping * 0.15 * stroke * stroke;
                }
                float3 world = mul(unity_ObjectToWorld, v).xyz;
                float z = world.z - _WorldSpaceCameraPos.z;
                float fog = _Haze * (0.68 * smoothstep(194, 845, z) + 0.12 * (1-smoothstep(0,23,world.y)));
                half glow = saturate(c.a);
                v2f o;
                o.pos = UnityWorldToClipPos(world);
                o.obj = v.xyz;
                o.tint = lerp(c.rgb * (1 + glow * (0.31 + 0.11*sin(phase + v.x))), _Mist, fog*(1-glow*0.57));
                return o;
            }
            half4 frag(v2f i) : SV_Target
            {
                half3 col = i.tint;
                if (_Grain > 0.001)
                {
                    // Object-space volcanic rock mineral mottling & chiseled strata grain (Theme 4 flying boulders)
                    float3 q = i.obj;
                    half mottle = vnoise(q * 1.65) * 0.62 + vnoise(q * 4.4 + 5.7) * 0.38;
                    half speck  = vnoise(q * 12.8 + 2.3);
                    half strata = sin(q.y * 4.2 + mottle * 3.4) * 0.5;
                    col *= 1.0 + ((mottle - 0.5) * 0.85 + (speck - 0.5) * 0.42 + strata * 0.24) * _Grain;
                }
                return half4(col, 1);
            }
            ENDCG
        }
    }
}
