// Theme (4) Event Horizon — Sleek, Unique Black Hole Gravitational Road VFX:
//   - ZERO cracks, ZERO hairs, ZERO bricks, ZERO wavy sideways caustic noodles!
//   - Sits cleanly (additive, flat at y=-0.988) over Theme (4)'s sleek original highway & crisp RoadMarkings:
//       1) Smooth icy-cyan Black Hole portal light wash illuminating the far approach (w.z = -16..+15)
//       2) Periodic feather-soft crescent Gravitational Time-Dilation Pulse Wave gliding smoothly FORWARD down
//          the highway straight into the Black Hole mouth (center leads slightly ahead of edges under gravity!)
//       3) Ultra-clean straight longitudinal photon slipstream threads hugging ONLY the outer 40cm road shoulders
//          (|x| = 2.66..3.08), accelerating straight toward the Black Hole while keeping all 3 lanes crystal clear!
Shader "WallRush/Black Hole Atmosphere"
{
    Properties
    {
        _Tint ("Event-Horizon cyan glow", Color) = (0.30, 0.88, 1.0, 1)
        _Accent ("Leading silver-ice pulse", Color) = (0.78, 0.96, 1.0, 1)
        _Strength ("Strength", Float) = 0.28
        _Travel ("Travel", Float) = 0
        _Beat ("Beat pulse", Float) = 0
        _Mode ("Mode", Float) = 0
        [HideInInspector] _SrcBlend ("SrcBlend", Float) = 5
        [HideInInspector] _DstBlend ("DstBlend", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend [_SrcBlend] [_DstBlend]
        ZWrite Off
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            half4 _Tint, _Accent;
            float _Strength, _Travel, _Beat, _Mode;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
            };

            float hash11(float p)
            {
                p = frac(p * 0.1031);
                p *= p + 33.33;
                p *= p + p;
                return frac(p);
            }

            v2f vert(float4 v : POSITION)
            {
                v2f o;
                float3 w = mul(unity_ObjectToWorld, v).xyz;
                o.pos = UnityWorldToClipPos(w);
                o.world = w;
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                float3 w = i.world;
                half edgeFade = 1.0 - smoothstep(2.86, 3.12, abs(w.x));
                half nearFade = smoothstep(-52.0, -45.5, w.z);
                half farFade  = 1.0 - smoothstep(10.0, 16.5, w.z);
                half mask = edgeFade * nearFade * farFade;
                if (mask < 0.002) return half4(0, 0, 0, 0);

                // 1) Smooth gradient-only icy-cyan Black Hole portal light reflection on the far approach
                half portalGlow = smoothstep(-16.0, 9.0, w.z) * exp(-w.x * w.x * 0.14) * 0.72;

                // 2) Periodic feather-soft crescent Gravitational Time-Dilation Pulse Wave gliding FORWARD into the Black Hole!
                //    Pure smooth Gaussian light wash (ZERO hard lines!) whose center bows forward toward the singularity!
                float waveCycle = frac(_Time.y * 0.38); // one calm wave every ~2.63s
                // Accelerate slightly as the pulse nears the Black Hole's gravity well!
                float waveU = pow(waveCycle, 1.35);
                float waveZ = lerp(-48.0, 18.0, waveU);
                // Center of wave leads slightly ahead of outer shoulders (+0.24 * x^2 curves the crescent smoothly into the BH!)
                float dz = (w.z + 0.24 * w.x * w.x) - waveZ;
                // Wide soft luminous body + subtle crisp leading shimmer edge
                half waveBody = exp(-dz * dz * 0.075) * (0.55 + 0.45 * exp(-w.x * w.x * 0.12));
                half waveEdge = exp(-(dz - 1.15) * (dz - 1.15) * 0.65) * 0.42;
                half waveEnv  = smoothstep(0.0, 0.14, waveCycle) * (1.0 - smoothstep(0.76, 1.0, waveCycle));
                half gravPulse = (waveBody * 0.56 + waveEdge * 0.38) * waveEnv;

                // 3) Razor-clean straight longitudinal photon-pull threads hugging ONLY the outer 40cm shoulders (|x|=2.66..3.08)!
                //    Strictly straight perspective streaks gliding FORWARD toward the Black Hole (never wavy, never in the lanes!)
                half shoulderBand = smoothstep(2.58, 2.86, abs(w.x)) * (1.0 - smoothstep(3.00, 3.12, abs(w.x)));
                half shoulderThreads = 0.0;
                if (shoulderBand > 0.01)
                {
                    float lane = floor(abs(w.x) * 14.0);
                    float sH = hash11(lane + step(0.0, w.x) * 31.0);
                    // Glide smoothly FORWARD (+Z) toward the Black Hole!
                    float zFlow = (w.z - _Time.y * (16.0 + 10.0 * sH)) * 0.16 + sH * 7.0;
                    float segId = floor(zFlow);
                    float segF  = frac(zFlow);
                    float segOn = step(0.46, hash11(segId * 1.37 + lane * 7.1));
                    half taper  = smoothstep(0.0, 0.35, segF) * (1.0 - smoothstep(0.55, 1.0, segF));
                    // Crisp thin longitudinal track inside each micro-lane
                    float trackF = abs(frac(abs(w.x) * 14.0) - 0.5);
                    half thin = smoothstep(0.34, 0.06, trackF);
                    shoulderThreads = shoulderBand * segOn * taper * thin * 0.85;
                }

                // Compose cleanly with luminous lunar-silver leading highlights and deep icy-cyan body
                half3 col = _Tint.rgb * (portalGlow + waveBody * waveEnv * 0.58 + shoulderThreads * 0.72)
                          + _Accent.rgb * (waveEdge * waveEnv * 0.42 + shoulderThreads * 0.40);
                half alpha = (portalGlow + gravPulse + shoulderThreads * 0.82) * _Strength * (0.94 + 0.10 * _Beat) * mask;

                return half4(col, saturate(alpha));
            }
            ENDCG
        }
    }
}
