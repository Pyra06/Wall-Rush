// Theme (4) Event Horizon — Animated Black Hole Vortex Sprite Shader:
// Keeps the black event-horizon core, bottom curved road exit stub, and outer spike silhouette 100% locked
// in place while gently flowing the painted icy-blue/cyan spiral stripes INWARD into the black hole.
Shader "WallRush/Black Hole Sprite"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
        }
        Cull Off
        Lighting Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            fixed4 _Color;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color * _Color;
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                half4 orig = tex2D(_MainTex, i.uv);
                if (orig.a < 0.004) return half4(0, 0, 0, 0);

                // Exact measured Group 386.png black-hole core ellipse & bottom road exit stub
                const float2 coreCenter = float2(0.4727, 0.5645);
                const float2 coreSemi   = float2(0.1778, 0.1459);

                float2 ep = (i.uv - coreCenter) / coreSemi;
                float er = length(ep);
                float ang = atan2(ep.y, ep.x);

                // Approximate sRGB luminance/chroma ONLY for clean mask thresholds (project uses Linear color space)
                float3 srgb = sqrt(max(orig.rgb, 0.0));
                float origLum = dot(srgb, float3(0.299, 0.587, 0.114));
                float isBlue = smoothstep(0.16, 0.34, origLum) * smoothstep(-0.02, 0.08, srgb.b - srgb.r * 0.82);

                float outsideCore = smoothstep(0.99, 1.13, er);
                float2 roadDelta = max(abs(i.uv - float2(0.470, 0.376)) - float2(0.112, 0.048), 0.0);
                float notRoad = smoothstep(0.005, 0.036, length(roadDelta));
                float swirlMask = outsideCore * notRoad * isBlue;

                // 1) Gentle dual-phase spiral UV advection strictly inside the painted blue stripes:
                //    Painted arms curve CCW + inward (measured pitch 0.35), so sampling upstream (+outward + CW)
                //    pulls the painted blue/cyan bands smoothly inward along their own curves with zero edge blur.
                float2 rad = ep / max(er, 0.0001);
                float2 cw = float2(rad.y, -rad.x);
                float2 upUV = (rad * 0.50 + cw * 0.866) * coreSemi;

                float interior = smoothstep(0.75, 0.98, orig.a) * swirlMask * (1.0 - smoothstep(2.45, 3.05, er));
                float t = _Time.y;
                float speed = 0.26;
                float ph0 = frac(t * speed);
                float ph1 = frac(t * speed + 0.5);
                float blend = abs(ph0 * 2.0 - 1.0);
                float amp = 0.115 * interior;

                half4 c0 = tex2D(_MainTex, i.uv + upUV * ((ph0 - 0.5) * amp));
                half4 c1 = tex2D(_MainTex, i.uv + upUV * ((ph1 - 0.5) * amp));

                float3 s0 = sqrt(max(c0.rgb, 0.0));
                float3 s1 = sqrt(max(c1.rgb, 0.0));
                float ok0 = smoothstep(0.55, 0.92, c0.a) * smoothstep(0.16, 0.30, dot(s0, float3(0.299, 0.587, 0.114)));
                float ok1 = smoothstep(0.55, 0.92, c1.a) * smoothstep(0.16, 0.30, dot(s1, float3(0.299, 0.587, 0.114)));

                half3 rgb0 = lerp(orig.rgb, c0.rgb, ok0);
                half3 rgb1 = lerp(orig.rgb, c1.rgb, ok1);
                half3 advRgb = lerp(rgb0, rgb1, blend);

                // 2) Continuous seamless logarithmic-spiral inward energy currents aligned to exact stripe pitch
                //    (integer angular harmonics -> zero seam at +-PI; infinite smooth inward drain into the core)
                float logr = log(max(er, 0.25));
                float w1 = 0.5 + 0.5 * sin(3.0 * ang + 8.6  * logr + t * 2.0);
                float w2 = 0.5 + 0.5 * sin(5.0 * ang + 14.3 * logr + t * 2.9 + 1.7);
                float w3 = 0.5 + 0.5 * sin(2.0 * ang + 10.4 * logr + t * 2.5 + 0.8);
                float flow = w1 * 0.50 + w2 * 0.30 + w3 * 0.20;

                float contrast = 1.0 + swirlMask * (flow - 0.50) * 0.44;
                float streak = pow(saturate(flow), 2.8) * swirlMask * (0.14 + 0.14 * smoothstep(2.15, 1.08, er));

                half3 finalRgb = advRgb * contrast + streak * half3(0.18, 0.72, 1.0);
                return half4(finalRgb * i.color.rgb, orig.a * i.color.a);
            }
            ENDCG
        }
    }
}
