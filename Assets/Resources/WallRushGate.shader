Shader "WallRush/Castle Gate"
{
    Properties
    {
        _MainTex ("Amethyst enamel", 2D) = "white" {}
        _Color ("Accent", Color) = (1,1,1,1)
        _Opening ("Solid / Opening / Lip", Float) = 0
        _WallStyle ("Wall design", Float) = 5
        _GatePulse ("Pass pulse", Float) = 0
        _Tile ("Panel pair scale and offset", Vector) = (1,1,0,0)
        _Light ("Aperture tint", Color) = (0,0,0,0)
        _Contrast ("Pale road keyline", Float) = 0
        [HideInInspector] _SrcBlend ("Source blend", Float) = 1
        [HideInInspector] _DstBlend ("Destination blend", Float) = 0
        [HideInInspector] _ZWrite ("Depth write", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" "DisableBatching"="True" }
        Cull Off
        Blend [_SrcBlend] [_DstBlend]
        ZWrite [_ZWrite]
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            half4 _Color, _Light;
            float4 _Tile;
            half _Opening, _WallStyle, _GatePulse, _Contrast;
            struct v2f { float4 pos : SV_POSITION; float3 local : TEXCOORD0; float x : TEXCOORD1; float lip : TEXCOORD2; };
            v2f vert(float4 v : POSITION, float2 uv : TEXCOORD0)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v);
                o.local = -v.xyz * 100.0;
                o.x = mul(unity_ObjectToWorld, v).x;
                o.lip = uv.x;
                return o;
            }
            half4 frag(v2f i) : SV_Target
            {
                float2 p = i.local.xy;
                if (_Opening > 1.5)
                {
                    // A single highlight runs around the actual polygon, not the outer panel.
                    float a = atan2(p.y,p.x) + _Time.y * 2.55;
                    float wave = pow(saturate(0.5 + 0.5 * cos(a)), 15.0);
                    if (i.lip > 1.0)
                    {
                        clip(_WallStyle - 4.5);
                        half dist = i.lip - 1.0;
                        half falloff = exp2(-6.0 * dist) * (1.0 - dist);
                        half3 silver = lerp(half3(0.33,0.13,1),half3(0.68,0.65,1),falloff);
                        silver = lerp(silver, lerp(_Light.rgb, 1.0, 0.42*falloff), _Light.a);
                        half key = _Contrast * (1 - smoothstep(0.14,0.28,dist));
                        return half4(lerp(silver, half3(0.02,0.008,0.045), key),
                            saturate(key + falloff * (0.76 + wave * 0.58 + _GatePulse * 1.15)));
                    }
                    half3 rim = lerp(half3(0.57,0.49,0.96), half3(1,1,1), 0.26 + 0.74 * wave);
                    if (_WallStyle > 4.5) rim = lerp(half3(0.84,0.79,1), half3(1,1,1),wave);
                    rim = lerp(rim, lerp(_Light.rgb, 1.0, 0.77 + wave*0.23), _Light.a);
                    rim = lerp(rim, half3(0.018,0.008,0.04), _Contrast * (1 - smoothstep(0.19,0.34,i.lip)));
                    return half4(rim + half3(0.18,0.16,0.32) * _GatePulse, 1);
                }
                // The physical inside faces of the aperture, sides and unit-cube debris.
                if (abs(abs(i.local.z) - 1.0) > 0.0008)
                    return half4(_Color.rgb * (0.52 - 0.26 * _Opening), 1);

                half2 edge = 1.0 - abs(p);
                half inset = min(edge.x, edge.y);
                half light = saturate(p.y * 0.5 + 0.5);
                half3 color;
                if (_WallStyle < 1.5)
                {
                    // Matte slate with a shallow chamfer cut into the stone.
                    half3 base = lerp(half3(0.043,0.033,0.083), half3(0.21,0.11,0.48), _Opening);
                    color = base * (0.62 + light * 0.58);
                    half bevel = edge.x < edge.y ? (p.x < 0 ? 0.84 : 0.52) : (p.y > 0 ? 1.74 : 0.34);
                    color *= lerp(bevel, 1.0, smoothstep(0.052,0.067,inset));
                    color *= lerp(0.35,1.0,smoothstep(0.002,0.014,inset));
                }
                else if (_WallStyle < 2.5)
                {
                    // No vertical join: cap and body span all three physical wall segments.
                    color = lerp(half3(0.014,0.009,0.037),half3(0.064,0.052,0.118),light);
                    color += _Opening * half3(0.15,0.082,0.37) * exp2(-3.1*dot(p,p));
                    color = lerp(color,half3(0.39,0.35,0.61),1-smoothstep(0.038,0.054,1-p.y));
                    color *= 0.7 + 0.3 * smoothstep(0.072,0.11,1+p.y);
                }
                else if (_WallStyle < 3.5)
                {
                    // Broad reflections in smoked glass run uninterrupted across the solids.
                    float slope = i.x - 0.72 * p.y;
                    half3 glass = lerp(half3(0.021,0.023,0.064),half3(0.093,0.074,0.186),light);
                    glass *= 0.81 + 0.33*step(-0.2,slope) + 0.44*step(1.7,slope);
                    glass += half3(0.054,0.052,0.097) * (step(-1.8,slope) - step(-0.96,slope));
                    color = lerp(glass,half3(0.26,0.18,0.57) + half3(0.11,0.09,0.15)*step(0.15,p.x-p.y),_Opening);
                    color *= 0.53 + 0.47*smoothstep(0.008,0.028,inset);
                }
                else if (_WallStyle < 4.5)
                {
                    half recess = smoothstep(0.11,0.145,inset);
                    color = lerp(half3(0.078,0.055,0.145),half3(0.017,0.009,0.045), _Opening);
                    color *= 0.69 + light * 0.43;
                    color *= 0.49 + 0.51*smoothstep(0.017,0.036,inset);
                    if (_Opening > 0.5)
                    {
                        color += (1 - recess) * half3(0.104,0.062,0.27);
                        half marks = (1 - smoothstep(0.03,0.046,abs(inset - 0.115))) *
                            (1 - smoothstep(0.26,0.31,min(abs(p.x),abs(p.y))));
                        color = lerp(color,half3(0.58,0.52,0.97),marks);
                    }
                }
                else
                {
                    float2 uv = p * float2(0.248,0.496) + float2(0.25 + _Opening * 0.5, 0.5);
                    color = tex2D(_MainTex, uv * _Tile.xy + _Tile.zw).rgb;
                    half pearl = smoothstep(0.14,0.63,color.g);
                    half glint = pow(saturate(0.5 + 0.5 * cos(_Time.y * 2.0 - i.x * 2.0 - p.y)), 12);
                    color += half3(0.17,0.19,0.29) * glint * pearl;
                }
                return half4(color,1);
            }
            ENDCG
        }
    }
}
