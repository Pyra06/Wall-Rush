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
        _Caustics ("Underwater light (Theme 6)", Float) = 0
        _Grain ("Surface texture (Themes 2, 6 & 7)", Float) = 0
        _Dunes ("Wind sand ripples (Theme 7)", Float) = 0
        _Snow ("Snowdrifts & ice sparkles (Theme 2)", Float) = 0
        _Void ("Tidal fissures & stardust (Theme 4)", Float) = 0
        _Alien ("Bioluminescent alien moss & plasma veins (Theme 5)", Float) = 0
        _Cove ("Coastal damp sand & weathered timber (Theme 3)", Float) = 0
        _Sugar ("Wafer grid & frosted cotton-candy hills (Theme 8)", Float) = 0
        _Noir ("Wet gothic cobblestone & charcoal cemetery earth (Theme 9)", Float) = 0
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
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "CitadelDistance.cginc"
            half _Landscape;
            half3 _Mist, _Lamp, _Trim;
            float _LampX;
            half4 _FarTint;
            float _Travel;
            float4 _Flow;
            float _Seconds;
            half _Caustics, _Grain, _Dunes, _Snow, _Void, _Alien, _Cove, _Sugar, _Noir;

            // Value noise for a subtle weathered surface (mottling plus fine speckle). Wrapping Z at 216 keeps 864-unit _Travel loops seamless.
            float hash3(float3 p)
            {
                p.z -= 216.0 * floor(p.z / 216.0);
                p = frac(p * 0.3183099 + 0.1);
                p *= 17.0;
                return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
            }
            float vnoise(float3 x)
            {
                float3 i = floor(x), f = frac(x);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(lerp(hash3(i), hash3(i + float3(1, 0, 0)), f.x), lerp(hash3(i + float3(0, 1, 0)), hash3(i + float3(1, 1, 0)), f.x), f.y),
                            lerp(lerp(hash3(i + float3(0, 0, 1)), hash3(i + float3(1, 0, 1)), f.x), lerp(hash3(i + float3(0, 1, 1)), hash3(i + float3(1, 1, 1)), f.x), f.y), f.z);
            }

            // Warped light web, same pattern as WallRushUnderwater (Theme (6) caustics)
            float caustic(float2 p, float t)
            {
                float2 q = p;
                q += 0.9 * float2(sin(q.y * 1.7 + t), cos(q.x * 1.3 - t * 0.8));
                q += 0.55 * float2(sin(q.y * 2.3 - t * 1.1), cos(q.x * 2.1 + t * 0.9));
                float a = abs(sin(q.x) * sin(q.y));
                float b = abs(sin(q.x * 1.7 + 1.3) * sin(q.y * 1.7 - 0.7));
                return pow(saturate(1 - a * 3.0), 5) * 0.75 + pow(saturate(1 - b * 3.5), 6) * 0.45;
            }
            struct v2f { float4 pos : SV_POSITION; half3 tint : COLOR; float3 world : TEXCOORD0; float3 obj : TEXCOORD1; };
            v2f vert(float4 vertex : POSITION, half4 color : COLOR, float2 cloth : TEXCOORD0, float4 bend : TEXCOORD1)
            {
                v2f o;
                o.obj = vertex.xyz;
                if ((_Alien > 0 || _Sugar > 0 || _Noir > 0) && abs(cloth.x) > 0.001)
                {
                    // Theme (5) Alien World: TRUE rigid-body GPU 3D orbital spin + dramatic anti-gravity levitation + luminous pulse!
                    float spinA = _Seconds * bend.x + bend.y;
                    float cs = cos(spinA), sn = sin(spinA);
                    float2 rel = vertex.xz - cloth.xy;
                    vertex.x = cloth.x + rel.x * cs - rel.y * sn;
                    vertex.z = cloth.y + rel.x * sn + rel.y * cs;
                    float bob = sin(_Seconds * 2.35 + bend.y);
                    vertex.y += bend.z * bob;
                    color.rgb *= 1.0 + bend.w * (0.5 + 0.5 * sin(_Seconds * 3.8 + bend.y + vertex.y * 1.4));
                }
                else
                {
                    // Cloth wind weight (0 at pole -> 1 at free tip) lives in TEXCOORD0.x, vertical ribbon v (0..1) in TEXCOORD0.y.
                    float wind = cloth.x;
                    if (wind > 0.001)
                    {
                        // Smooth tangential ease off the staff + long, curvy billowing wavelength at a calm, natural breeze pace.
                        float flex = wind * (0.32 + 0.68 * wind);
                        float belly = sin(cloth.y * 3.14159) * 0.22;
                        float wave = _Seconds * 2.85 - wind * 3.35 + cloth.y * 0.35;
                        float ripple = sin(wave) + 0.18 * sin(wave * 1.6 + 0.9);
                        vertex.y += flex * 0.20 * ripple;
                        vertex.x += flex * wind * 0.04 * cos(wave);
                        vertex.z += flex * (0.28 * ripple + belly * (0.6 + 0.4 * cos(wave * 0.8)));
                        color.rgb *= 1.0 + flex * 0.20 * cos(wave);
                    }
                    float phase = 1.62 * _Seconds + bend.y;
                    float gust = sin(phase) + 0.22 * sin(2.37 * phase);
                    vertex.x += bend.x * gust;
                    vertex.y += bend.z * gust;
                    float shimmer = saturate(sin(phase * 1.47 + vertex.y * 2.5));
                    color.rgb *= 1 + step(0.001,abs(bend.y)) * bend.w * shimmer * shimmer * shimmer;
                }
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
                if (_Grain > 0)
                {
                    // Moving props/footpaths (_Landscape < 1.5) use object space; stationary ground (_Landscape > 1.5) scrolls 1:1 with _Travel.
                    float3 q = _Landscape > 1.5 ? float3(w.x, w.y, w.z + _Travel) : i.obj;
                    half mottle = vnoise(q * float3(2.3, 2.3, 2.0)) * 0.65 + vnoise(q * float3(6.1, 6.1, 6.0) + 7.3) * 0.35;
                    half speck = vnoise(q * float3(19.0, 19.0, 18.0) + 3.1);
                    half near = 1 - smoothstep(34, 96, w.z - _WorldSpaceCameraPos.z);
                    half gStr = _Landscape > 1.5 ? _Grain * 1.35 : _Grain;
                    color *= 1 + ((mottle - 0.5) * 1.0 + (speck - 0.5) * 0.48) * gStr * near;
                }
                if (_Dunes > 0 && _Landscape > 1.5)
                {
                    // Multi-scale wind-blown sand ripples & dune swells scrolling 1:1 with roadside props (warm golden sand, never dark/black).
                    float2 sp = float2(w.x, w.z + _Travel);
                    half swell = vnoise(float3(sp.x * 0.42, 0.5, sp.y * 0.5)) * 0.65 + vnoise(float3(sp.x * 1.15 + 4.1, 1.7, sp.y * 1.0)) * 0.35;
                    float warp = 0.62 * sin(sp.y * 0.4363323 + sp.x * 0.33) + 0.28 * cos(sp.y * 0.9599311 - sp.x * 0.57);
                    float phase = sp.x * 2.55 + sp.y * 1.3962634 + warp * 2.4;
                    half wave = sin(phase + 0.42 * sin(phase));
                    half crest = smoothstep(0.10, 0.92, wave);
                    half trough = smoothstep(-0.02, -0.88, wave);
                    half dfade = (1 - smoothstep(32, 98, w.z - _WorldSpaceCameraPos.z)) * smoothstep(3.95, 4.30, abs(w.x));
                    color *= 1.0 + (swell - 0.5) * 0.26 * _Dunes * dfade;
                    color = lerp(color, color * half3(0.81, 0.70, 0.57), trough * _Dunes * dfade);
                    color = lerp(color, color * half3(1.13, 1.07, 0.96), crest * _Dunes * dfade);
                }
                if (_Snow > 0 && _Landscape > 1.5)
                {
                    // Wind-carved snowdrifts (sastrugi) and twinkling diamond-dust ice crystals scrolling 1:1 with _Travel.
                    float2 sp = float2(w.x, w.z + _Travel);
                    half swell = vnoise(float3(sp.x * 0.36, 0.5, sp.y * 0.5)) * 0.65 + vnoise(float3(sp.x * 0.95 + 3.7, 1.3, sp.y * 1.0)) * 0.35;
                    float warp = 0.72 * sin(sp.y * 0.4363323 + sp.x * 0.27) + 0.32 * cos(sp.y * 0.9599311 - sp.x * 0.49);
                    float phase = sp.x * 1.95 + sp.y * 1.3962634 + warp * 2.1;
                    half wave = sin(phase + 0.36 * sin(phase));
                    half crest = smoothstep(0.08, 0.92, wave);
                    half trough = smoothstep(-0.04, -0.88, wave);
                    half sfade = (1 - smoothstep(32, 102, w.z - _WorldSpaceCameraPos.z)) * smoothstep(3.95, 4.30, abs(w.x));
                    color *= 1.0 + (swell - 0.5) * 0.22 * _Snow * sfade;
                    color = lerp(color, color * half3(0.75, 0.84, 0.95), trough * _Snow * sfade);
                    color = lerp(color, color * half3(1.07, 1.09, 1.13), crest * _Snow * sfade);

                    // Crisp pinpoint diamond-dust ice crystals glittering across the fresh snow as you pass
                    float3 cell = floor(float3(sp.x * 5.2, 1.0, sp.y * 5.0));
                    float h = hash3(cell);
                    float2 f = frac(float2(sp.x * 5.2, sp.y * 5.0)) - (0.25 + 0.5 * float2(h, frac(h * 17.3)));
                    float dotMask = smoothstep(0.20, 0.02, length(f));
                    float twinkle = pow(saturate(sin(_Time.y * 4.2 + h * 47.0 + _WorldSpaceCameraPos.x * 2.4)), 14.0);
                    half nearSpark = (1 - smoothstep(14, 54, w.z - _WorldSpaceCameraPos.z)) * smoothstep(4.02, 4.35, abs(w.x));
                    color += half3(0.72, 0.94, 1.0) * dotMask * twinkle * step(0.68, h) * 0.95 * _Snow * nearSpark;
                }
                if (_Void > 0 && _Landscape > 0.5)
                {
                    // Clean volcanic stone & planetary terrain treatment for Theme (4) — ZERO hairy Voronoi squiggles!
                    float2 sp = float2(w.x, w.z + _Travel);
                    half vdist = 1.0 - smoothstep(34.0, 102.0, w.z - _WorldSpaceCameraPos.z);
                    if (_Landscape < 1.5)
                    {
                        // Side stone brick strips & raised curb trim lines: clean weathered obsidian-slate flagstone patina
                        // with soft icy-cyan Black Hole portal light catching the distant curbs near the horizon!
                        half stoneMottle = vnoise(float3(sp.x * 1.6, 0.5, sp.y * 1.2)) * 0.65 + vnoise(float3(sp.x * 4.8 + 2.1, 1.3, sp.y * 4.2)) * 0.35;
                        color *= 1.0 + (stoneMottle - 0.5) * 0.18 * vdist;
                        half portalRim = smoothstep(-22.0, 14.0, w.z) * saturate(1.0 - abs(abs(w.x) - 3.20) * 1.4);
                        color += half3(0.22, 0.80, 1.0) * portalRim * 0.16;
                    }
                    else
                    {
                        // Outer volcanic canyon terrain (|x| > 4.05): smooth matte reddish-maroon & dark obsidian rocky swells
                        half coarse = vnoise(float3(sp.x * 0.28, 0.7, sp.y * 0.5)) * 0.62 + vnoise(float3(sp.x * 0.76 + 3.1, 1.4, sp.y * 1.0)) * 0.38;
                        half fine = vnoise(float3(sp.x * 2.10 + 5.7, 2.3, sp.y * 2.0));
                        half vfade = vdist * smoothstep(4.00, 4.35, abs(w.x));
                        half warmPatch = smoothstep(0.36, 0.72, coarse);
                        color = lerp(color * half3(0.76, 0.78, 0.90), color * half3(1.26, 0.94, 0.90), warmPatch * _Void * vfade);
                        color *= 1.0 + (fine - 0.5) * 0.32 * _Void * vfade;
                    }
                }
                if (_Alien > 0 && _Landscape > 0.5)
                {
                    // Theme (5) Alien Sanctuary — Clean Obsidian-Black & Deep Alien Emerald canyon terrain scrolling 1:1 (ZERO purple!)
                    float2 sp = float2(w.x, w.z + _Travel);
                    half adist = 1.0 - smoothstep(32.0, 102.0, w.z - _WorldSpaceCameraPos.z);
                    if (_Landscape < 1.5)
                    {
                        // Sleek dark obsidian-emerald causeway slabs + pure emerald rim glint
                        half panel = vnoise(float3(sp.x * 1.8, 0.5, sp.y * 1.3));
                        color *= 1.0 + (panel - 0.5) * 0.16 * adist;
                        half edgeGlow = smoothstep(-24.0, 14.0, w.z) * saturate(1.0 - abs(abs(w.x) - 3.20) * 1.6);
                        color += half3(0.18, 0.96, 0.52) * edgeGlow * 0.16;
                    }
                    else
                    {
                        half swell = vnoise(float3(sp.x * 0.32, 0.5, sp.y * 0.5)) * 0.65 + vnoise(float3(sp.x * 0.88 + 2.7, 1.3, sp.y * 1.0)) * 0.35;
                        half fine = vnoise(float3(sp.x * 2.4 + 4.3, 2.1, sp.y * 2.0));
                        half afade = adist * smoothstep(3.98, 4.36, abs(w.x));
                        color = lerp(color * half3(0.76, 0.88, 0.84), color * half3(0.88, 1.22, 1.02), smoothstep(0.34, 0.74, swell) * _Alien * afade);
                        color *= 1.0 + (fine - 0.5) * 0.22 * _Alien * afade;

                        // Subtle pure emerald mineral veins etched across dark obsidian earth (ZERO purple blotches!)
                        float vein = smoothstep(0.72, 0.90, vnoise(float3(sp.x * 0.52 + sin(sp.y * 0.14) * 1.6, 0.7, sp.y * 0.26)));
                        color += half3(0.05, 0.44, 0.26) * vein * 0.16 * _Alien * afade;

                        // Sparse subtle emerald-mint terrain micro-glints
                        float3 cell = floor(float3(sp.x * 2.2, 1.0, sp.y * 2.0));
                        float h = hash3(cell);
                        float2 f = frac(float2(sp.x * 2.2, sp.y * 2.0)) - (0.25 + 0.5 * float2(h, frac(h * 13.7)));
                        float dotM = smoothstep(0.14, 0.02, length(f));
                        float pulse = 0.50 + 0.50 * sin(_Time.y * 2.6 + h * 37.0);
                        half nearBio = (1.0 - smoothstep(14.0, 44.0, w.z - _WorldSpaceCameraPos.z)) * smoothstep(4.15, 4.55, abs(w.x));
                        color += half3(0.24, 0.98, 0.56) * dotM * pulse * step(0.93, h) * 0.30 * _Alien * nearBio;
                    }
                }
                if (_Cove > 0 && _Landscape > 0.5)
                {
                    // Theme (3) Pirate Cove — Weathered boardwalk timber & scrolling 1:1 damp twilight coastal sand ripples!
                    float2 sp = float2(w.x, w.z + _Travel);
                    half cdist = 1.0 - smoothstep(32.0, 102.0, w.z - _WorldSpaceCameraPos.z);
                    if (_Landscape < 1.5)
                    {
                        // Weathered pirate pier plank wood-grain running ACROSS plank width (X) + subtle dark center foot-wear patina!
                        half woodFiber = vnoise(float3(sp.x * 2.1, 0.5, sp.y * 18.0)) * 0.62 + vnoise(float3(sp.x * 5.2, 1.3, sp.y * 36.0)) * 0.38;
                        half knot = vnoise(float3(sp.x * 3.8 + 4.1, 0.7, sp.y * 4.2));
                        half wear = 1.0 - 0.14 * exp(-pow((abs(w.x) - 3.60) * 3.6, 2.0));
                        color *= (1.0 + (woodFiber - 0.5) * 0.26 * _Cove * cdist + (knot - 0.5) * 0.12 * _Cove * cdist) * wear;
                    }
                    else
                    {
                        // Damp twilight beach sand swells & tide-sculpted coastal sand ripples scrolling 1:1 with props!
                        half swell = vnoise(float3(sp.x * 0.34, 0.5, sp.y * 0.5)) * 0.62 + vnoise(float3(sp.x * 0.96 + 2.9, 1.3, sp.y * 1.0)) * 0.38;
                        float warp = 0.58 * sin(sp.y * 0.4363323 + sp.x * 0.31) + 0.26 * cos(sp.y * 0.9599311 - sp.x * 0.52);
                        float phase = sp.x * 2.15 + sp.y * 1.3962634 + warp * 2.2;
                        half wave = sin(phase + 0.34 * sin(phase));
                        half crest = smoothstep(0.10, 0.92, wave);
                        half trough = smoothstep(-0.04, -0.88, wave);
                        half cfade = cdist * smoothstep(3.98, 4.35, abs(w.x));
                        color *= 1.0 + (swell - 0.5) * 0.24 * _Cove * cfade;
                        color = lerp(color, color * half3(0.76, 0.68, 0.78), trough * _Cove * cfade);
                        color = lerp(color, color * half3(1.16, 1.04, 0.94), crest * _Cove * cfade);

                        // Subtle wet-sand twilight golden micro-glints near the shoreline
                        float3 cell = floor(float3(sp.x * 3.8, 1.0, sp.y * 3.8));
                        float h = hash3(cell);
                        float2 f = frac(float2(sp.x * 3.8, sp.y * 3.8)) - (0.25 + 0.5 * float2(h, frac(h * 15.1)));
                        float glint = smoothstep(0.16, 0.02, length(f)) * pow(saturate(sin(_Time.y * 3.2 + h * 41.0 + _WorldSpaceCameraPos.x * 2.0)), 12.0);
                        half nearShore = (1.0 - smoothstep(14.0, 48.0, w.z - _WorldSpaceCameraPos.z)) * smoothstep(4.10, 4.45, abs(w.x));
                        color += half3(1.0, 0.82, 0.48) * glint * step(0.84, h) * 0.45 * _Cove * nearShore;
                    }
                }
                if (_Sugar > 0 && _Landscape > 0.5)
                {
                    // Theme (8) Sugarheart Grove — Crispy diagonal waffle-grid wafer boardwalk & soft frosted cotton-candy hills!
                    float2 sp = float2(w.x, w.z + _Travel);
                    half sdist = 1.0 - smoothstep(30.0, 98.0, w.z - _WorldSpaceCameraPos.z);
                    if (_Landscape < 1.5)
                    {
                        // Crispy golden diagonal waffle-biscuit criss-cross grid strictly on the flat wafer boardwalk deck!
                        half onWafer = smoothstep(3.31, 3.36, abs(w.x)) * (1.0 - smoothstep(3.87, 3.92, abs(w.x))) * (1.0 - smoothstep(-0.72, -0.64, w.y));
                        float g1 = abs(sin((sp.x + sp.y) * 10.5));
                        float g2 = abs(sin((sp.x - sp.y) * 10.5));
                        half groove = smoothstep(0.16, 0.02, min(g1, g2));
                        half pocket = smoothstep(0.28, 0.85, g1 * g2);
                        color = lerp(color, color * half3(0.84, 0.72, 0.62), groove * 0.55 * onWafer * _Sugar * sdist);
                        color *= 1.0 + pocket * 0.08 * onWafer * _Sugar * sdist;
                    }
                    else
                    {
                        // Soft velvety pink cotton-candy hill swirls + subtle sparkling sugar-crystal glints scrolling 1:1!
                        half swirl = vnoise(float3(sp.x * 0.35, 0.5, sp.y * 0.45)) * 0.65 + vnoise(float3(sp.x * 0.95 + 2.1, 1.2, sp.y * 0.95)) * 0.35;
                        half sf = sdist * smoothstep(3.98, 4.35, abs(w.x));
                        color *= 1.0 + (swirl - 0.5) * 0.14 * _Sugar * sf;

                        float3 cell = floor(float3(sp.x * 4.4, 1.0, sp.y * 4.4));
                        float h = hash3(cell);
                        float2 f = frac(float2(sp.x * 4.4, sp.y * 4.4)) - (0.25 + 0.5 * float2(h, frac(h * 17.3)));
                        float glint = smoothstep(0.18, 0.02, length(f)) * pow(saturate(sin(_Time.y * 3.8 + h * 43.0 + _WorldSpaceCameraPos.x * 2.0)), 10.0);
                        half nearHill = (1.0 - smoothstep(14.0, 48.0, w.z - _WorldSpaceCameraPos.z)) * smoothstep(4.08, 4.42, abs(w.x));
                        color += half3(1.0, 0.96, 0.98) * glint * step(0.80, h) * 0.65 * _Sugar * nearHill;
                    }
                }
                if (_Noir > 0 && _Landscape > 0.5)
                {
                    // Theme (9) Film Noir Gothic Horror — Rain-slick cracked gothic granite sidewalk & monochrome ash cemetery earth!
                    float2 sp = float2(w.x, w.z + _Travel);
                    half ndist = 1.0 - smoothstep(30.0, 98.0, w.z - _WorldSpaceCameraPos.z);
                    if (_Landscape < 1.5)
                    {
                        // Clean weathered dark Gothic granite sidewalk (ZERO random pale light blotches on pavement!)
                        half patina = vnoise(float3(sp.x * 2.6, 0.5, sp.y * 2.2)) * 0.62 + vnoise(float3(sp.x * 7.4 + 1.9, 1.3, sp.y * 6.8)) * 0.38;
                        color *= 1.0 + (patina - 0.5) * 0.14 * _Noir * ndist;
                    }
                    else
                    {
                        // Dramatic pure-monochrome weathered cemetery earth swells & damp stone grit scrolling 1:1 with _Travel!
                        half swell = vnoise(float3(sp.x * 0.34, 0.5, sp.y * 0.45)) * 0.65 + vnoise(float3(sp.x * 0.95 + 3.1, 1.2, sp.y * 0.95)) * 0.35;
                        half grit = vnoise(float3(sp.x * 2.8 + 4.7, 2.1, sp.y * 2.6));
                        half nf = ndist * smoothstep(3.98, 4.35, abs(w.x));
                        color *= 1.0 + ((swell - 0.5) * 0.44 + (grit - 0.5) * 0.26) * _Noir * nf;
                        // Subtle wet moonlight micro-sheen on rain-damp cemetery earth
                        half damp = smoothstep(0.64, 0.88, swell) * (1.0 - smoothstep(16.0, 52.0, w.z - _WorldSpaceCameraPos.z));
                        color += half3(0.08, 0.08, 0.08) * damp * _Noir * nf;
                    }
                }
                if (_Caustics > 0)
                {
                    // Rippling light over every surface: seabed, banks and the reef out to the far sides.
                    // Pattern follows the travel so it sticks to the moving scenery; fades into the far mist.
                    float2 p = float2(w.x + w.y * 0.35, w.z + _Travel + w.y * 0.2) * 0.55;
                    half fade = 1 - smoothstep(60, 150, w.z - _WorldSpaceCameraPos.z);
                    color += half3(0.62, 1.0, 0.95) * saturate(caustic(p, _Time.y * 0.55)) * _Caustics * fade;
                }
                return half4(color, 1);
            }
            ENDCG
        }
    }
}
