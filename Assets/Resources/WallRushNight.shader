Shader "WallRush/Night"
{
    Properties { _Seconds ("Sky time", Float) = 0  _MainTex ("Lunar surface", 2D) = "gray" {} }
    SubShader
    {
        Tags { "Queue"="Geometry+490" "RenderType"="Opaque" }
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            float _Seconds;
            sampler2D _MainTex;
            struct v2f { float4 pos : SV_POSITION; float3 ray : TEXCOORD0; };
            v2f vert(float4 v : POSITION)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v);
                o.ray = mul(unity_ObjectToWorld, v).xyz - _WorldSpaceCameraPos;
                return o;
            }

            half starfield(float2 ray, float density, float flicker)
            {
                float2 cell = ray * density;
                float3 p = frac(floor(cell).xyx * float3(0.1031, 0.1030, 0.0973));
                p += dot(p, p.yzx + 33.33);
                float3 seed = frac((p.xxy + p.yzz) * p.zyx);
                float2 q = frac(cell) - 0.5 + 0.74 * (seed.xy - 0.5);
                float r = dot(q, q);
                float sparkle = saturate(1 - 970 * r);
                sparkle += saturate(1 - 65 * r - 80 * min(abs(q.x), abs(q.y))) * step(0.92, seed.z);
                float twinkle = saturate(sin(flicker * (0.6 + seed.y) + seed.x * 35));
                return sparkle * seed.z * seed.z * seed.z * (0.48 + 0.52 * twinkle * twinkle);
            }

            half4 frag(v2f i) : SV_Target
            {
                float3 ray = normalize(i.ray);
                float2 p = ray.xy;
                float t = _Seconds * 0.23;
                half3 sky = lerp(half3(0.003,0.002,0.023), half3(0.041,0.016,0.168), 1 - smoothstep(0.05,0.277,p.y));
                sky += half3(0.116,0.031,0.177) * exp2(-106 * (p.y - 0.025) * (p.y - 0.025));
                float fold = sin(10*p.x + t) + 0.33*sin(27*p.x - 1.4*t);
                float curtain = p.y - 0.136 - 0.044 * fold;
                float silk = exp2(-abs(curtain) * (curtain > 0 ? 18 : 98));
                float streak = sin(p.x*223 + t + fold) * sin(p.x*127 - t);
                half intensity = silk * (0.84 + 0.16 * streak) * (0.6 + 0.4 * sin(12*p.x - t));
                sky += half3(0.021,0.091,0.202) * intensity;
                float wisp = p.y - 0.061 - 0.018 * sin(11 * p.x - 1.9 * t) - 0.009 * cos(26 * p.x + t);
                sky += half3(0.048,0.022,0.073) * exp2(-abs(wisp)*94) * (0.55+0.45*cos(p.x*13-3.2*t));
                sky += half3(0.029,0.008,0.041) * exp2(-185 * dot(p - float2(-0.16,0.07), p - float2(-0.16,0.07)));
                float2 drift = _Seconds * float2(0.0027, -0.00062);
                sky += half3(0.74,0.76,1) * (starfield(p + drift, 25, t*5) + 0.38 * starfield(p + 1.16 + drift * 0.43, 49, t*7))
                    * smoothstep(0.014,0.13,p.y);

                // Keep the moon clear of the RUSH bar as the vertical FOV widens.
                float widen = saturate((rcp(abs(UNITY_MATRIX_P._m11)) - 0.57735) * 5.0);
                float2 centre = float2(0.124 + 0.052*widen, 0.173 + 0.085*widen);
                float3 view = mul((float3x3)UNITY_MATRIX_V, ray);
                float3 viewCentre = mul((float3x3)UNITY_MATRIX_V, float3(centre, sqrt(1 - dot(centre, centre))));
                float2 moon = (view.xy / -view.z - viewCentre.xy / -viewCentre.z) * (-viewCentre.z / 0.047);
                float r2 = dot(moon, moon);
                sky += half3(0.101,0.065,0.24) * exp2(-r2 * 0.45);
                sky += half3(0.113,0.076,0.215) * exp2(-abs(1-r2) * 4.1) * saturate(moon.x - moon.y * 0.55);
                if (r2 < 1.05)
                {
                    float3 n = float3(moon, sqrt(saturate(1-r2)));
                    float nl = dot(n, normalize(float3(0.77,-0.41,-0.71)));
                    float2 uv = moon * (0.31 - 0.086*n.z) + 0.51;
                    half noise = tex2Dlod(_MainTex, float4(uv,0,0)).r * 0.69
                        + tex2Dlod(_MainTex, float4(uv*3.72,0,0)).r * 0.31;
                    half earth = saturate(dot(n, normalize(float3(-0.2,0.44,0.83))));
                    half3 shadow = half3(0.049,0.034,0.131) + half3(0.038,0.025,0.087)*earth;
                    half3 light = lerp(half3(0.42,0.35,0.82),half3(1,0.971,1),smoothstep(0,0.68,nl));
                    half lit = smoothstep(-0.047,0.055,nl + (noise-0.5)*0.044);
                    half3 sphere = lerp(shadow, light, lit) * (0.86 + noise*0.25);
                    sphere += half3(0.18,0.155,0.27) * exp2(-abs(1-r2)*23) * (0.25 + 0.75*lit);
                    sky = lerp(sky, sphere, 1 - smoothstep(0.985,1.015,r2));
                }
                float vapor = p.y - 0.131 - 0.008 * sin(25*p.x + t*1.9) + 0.039 * p.x;
                half cloud = exp2(-abs(vapor)*224) * (0.5+0.5*cos(32*p.x+t*3.2));
                sky = lerp(sky, half3(0.33,0.26,0.56), cloud*0.27);
                float passTime = frac((_Seconds + 4.45) / 7.25) * 7.25;
                float2 meteor = p - float2(0.016 - passTime * 0.19, 0.275 - passTime * 0.079);
                float trail = saturate(1 - meteor.x * 8.0) * saturate(1 + meteor.x * 480);
                float fade = smoothstep(0.0, 0.28, passTime) * (1 - smoothstep(1.08, 1.49, passTime));
                float tail = exp2(-abs(meteor.y - 0.416 * meteor.x) * 1640) * trail * trail;
                sky += half3(0.68,0.79,1) * fade * (tail + exp2(-dot(meteor,meteor) * 198000)) * smoothstep(1.0,1.03,r2);
                return half4(sky, 1);
            }
            ENDCG
        }
    }
}
