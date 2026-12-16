// The moving ground on both sides of the road. One texture, seven looks (see SideMode in SideWorld.cs).
// Every tile size divides 96 so the scroll value can wrap at 96 units without a visible jump.
Shader "WallRush/Side"
{
    Properties
    {
        _MainTex ("Noise (R cloud, G cells, B streaks, A sparkles)", 2D) = "black" {}
        _ColA ("Deep", Color) = (0,0,0,1)
        _ColB ("Surface", Color) = (0.2,0.2,0.2,1)
        _ColC ("Glow", Color) = (1,1,1,1)
        _Mode ("Mode", Float) = 0
        _Scroll ("Scroll (0..96)", Float) = 0
        _T ("Time", Float) = 0
        _Beat ("Beat", Float) = 0
        _Wave ("Wave Height", Float) = 0.1
        _Sparkle ("Sparkle", Float) = 0.5
    }
    SubShader
    {
        Tags { "Queue"="Transparent-1" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _ColA, _ColB, _ColC;
            float _Mode, _Scroll, _T, _Beat, _Wave, _Sparkle;

            struct v2f { float4 pos : SV_POSITION; float2 p : TEXCOORD0; float depth : TEXCOORD1; };

            v2f vert (float4 v : POSITION)
            {
                v2f o;
                float3 w = mul(unity_ObjectToWorld, v).xyz;
                float away = saturate((abs(w.x) - 3.2) / 3);
                w.y += away * _Wave * (sin(w.x * 1.3 + _T * 1.7) + sin((w.z + _Scroll) * 0.785398 + _T * 1.1));
                o.pos = UnityWorldToClipPos(w);
                o.p = float2(w.x, w.z + _Scroll);
                o.depth = -UnityWorldToViewPos(w).z;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float2 p = i.p;
                float side = abs(p.x) - 3.2;
                float4 n1 = tex2D(_MainTex, p / 24 + float2(_T * 0.013, _T * 0.02));
                float4 n2 = tex2D(_MainTex, p / 16 + float2(-_T * 0.021, _T * 0.011) + n1.r * 0.15);
                float3 col; float glow;

                if (_Mode < 0.5)        // Water: two layers of caustics
                {
                    float c = tex2D(_MainTex, p / 12 + float2(_T * 0.03, -_T * 0.02) + n1.r * 0.2).g;
                    glow = pow(saturate(c * 0.55 + n2.g * 0.6), 3) * 0.9;
                    col = lerp(_ColA, _ColB, n1.r).rgb;
                }
                else if (_Mode < 1.5)   // Energy: a current running towards the camera
                {
                    float2 q = float2(p.x / 48 + (n1.r - 0.5) * 0.09, p.y / 48 + _T * 0.22);
                    float s = tex2D(_MainTex, q).b, s2 = tex2D(_MainTex, q * float2(2, 2) + float2(0.37, _T * 0.17)).b;
                    float vein = 1 - abs(s * 2 - 1);
                    glow = pow(vein, 9) * 0.8 + pow(1 - abs(s2 * 2 - 1), 14) * 0.3;
                    col = lerp(_ColA, _ColB, smoothstep(0.15, 0.85, s * 0.6 + n1.r * 0.4)).rgb;
                }
                else if (_Mode < 2.5)   // Cracks: plates with light between them
                {
                    float c = tex2D(_MainTex, p / 16).g;
                    glow = pow(c, 4) * (0.25 + n1.r * 0.9 + _Beat * 0.5);
                    col = lerp(_ColA, _ColB, tex2D(_MainTex, p / 24).r).rgb;
                }
                else if (_Mode < 3.5)   // Grid: neon lines with a pulse running along them
                {
                    float2 g = abs(frac(p / 3) - 0.5) * 3, w = fwidth(p) * 1.2 + 0.03;
                    float2 l = 1 - smoothstep(w * 0.5, w * 1.5, 1.5 - g);
                    float wave = pow(0.5 + 0.5 * sin(p.y * 0.1309 + _T * 5), 6);
                    glow = max(l.x, l.y) * (0.28 + wave * 0.9);
                    col = lerp(_ColA, _ColB, n1.r * n1.r).rgb;
                }
                else if (_Mode < 4.5)   // Mist
                {
                    float m = smoothstep(0.35, 0.95, n1.r * 0.6 + n2.r * 0.55);
                    glow = m * m * 0.22;
                    col = lerp(_ColA, _ColB, m).rgb;
                }
                else if (_Mode < 5.5)   // Swirl: thick syrup with flat bands
                {
                    float big = tex2D(_MainTex, p / 48 + float2(_T * 0.01, 0)).r;
                    float s = sin(big * 20 + n1.r * 3 + p.x * 0.5 + _T * 0.8);
                    float band = smoothstep(-0.25, 0.25, s);
                    glow = (1 - smoothstep(0.0, 0.3, abs(s - 0.75))) * 0.6;
                    col = lerp(_ColA, _ColB, band).rgb;
                }
                else                    // Dunes
                {
                    float s = sin((p.y / 4 + sin(p.x * 0.5) * 0.35 + n1.r * 1.5) * 6.28318);
                    col = lerp(_ColA, _ColB, smoothstep(-1, 1, s)).rgb;
                    glow = pow(saturate(s), 6) * 0.45;
                }

                // Sparkles, and a bright bank where the surface meets the road
                glow += tex2D(_MainTex, p / 12).a * _Sparkle * saturate(sin(_T * 3 + p.x * 3 + p.y) * 0.6 + 0.6);
                glow += exp(-max(0, side) * 5) * (0.55 + _Beat * 0.45);
                glow *= 1 + _Beat * 0.35;

                col = lerp(col, _ColC.rgb, saturate(glow) * _ColC.a);
                float alpha = saturate((70 - i.depth) / 34) * smoothstep(-0.02, 0.05, side);
                return fixed4(col, alpha);
            }
            ENDCG
        }
    }
}
