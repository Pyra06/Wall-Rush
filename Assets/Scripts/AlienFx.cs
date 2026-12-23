using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Theme (5) Alien World — Signature Living Emerald-Green &amp; Violet Aurora Borealis Ambience:
///   1) Deep Obsidian Cosmic Night Sky (`WallRushAlienSky`): 3-depth sparkling stars, meteors, emerald-violet nebula,
///      ringed alien planet, sharp crescent moon &amp; sweeping vivid EMERALD-GREEN Aurora Borealis curtains with violet tips.
///   2) Obsidian-Emerald Aurora Highway VFX (`WallRushAlien` Mode 0 — ZERO road circle!):
///      flowing emerald-aqua Aurora reflections, live Mothership-tracked horizon glow (`_BeamX`), sleek emerald curb conduits.
///   3) Living 3D Canyon Aurora Borealis Energy Curtains (`WallRushAlien` Mode 3): 6 lush, billowing, pleated
///      emerald-green -> aqua-cyan -> subtle violet aurora ribbons rippling right through the 3D canyon airspace!
///   4) Full-Screen Rising Alien Emerald Aurora Energy Motes &amp; Stretched Anti-Gravity Filaments lifting across the
///      entire viewport (unmistakable tactile alien-gravity ambience — 80% luminous alien green/aqua + 20% violet glint!).
/// </summary>
public sealed class AlienFx
{
    private static readonly int SecondsId  = Shader.PropertyToID("_Seconds");
    private static readonly int ParallaxId = Shader.PropertyToID("_ParallaxX");
    private static readonly int TravelId   = Shader.PropertyToID("_Travel");
    private static readonly int BeatId     = Shader.PropertyToID("_Beat");
    private static readonly int BeamXId    = Shader.PropertyToID("_BeamX");

    private readonly Material skyMat, roadMat, auroraCurtainMat, downwashMat, mistPuffMat, sporeMat, threadMat;
    private readonly Mesh skyDome, roadMesh, curtainMesh, downwashMesh;
    private readonly Texture2D sporeTex, threadTex, mistTex;
    private float skyClock, smoothX;

    public AlienFx(Transform root)
    {
        // 1) Deep Obsidian Cosmic Starry Night Sky Dome (behind ALL DepthParallax layers at z = 957.6)
        skyMat = new Material(Resources.Load<Shader>("WallRushAlienSky")) { name = "Alien cosmic aurora sky" };
        skyDome = GameJuice.QuadMesh(Vector3.right * 650f, Vector3.up * 380f);
        Transform skyTr = GameJuice.NewMesh("Alien cosmic sky", root, skyDome, skyMat, 0).transform;
        skyTr.localScale = Vector3.one * 2.82f;
        skyTr.localPosition = new Vector3(0f, 4.36f - 47.36f * 2.82f, -50.5f + 357.5f * 2.82f);

        // 2) Obsidian-Emerald Aurora Crystal Highway VFX (ZERO moving road circle, 100% pure emerald-green!)
        Shader shader = Resources.Load<Shader>("WallRushAlien");
        roadMat = new Material(shader) { name = "Alien aurora highway FX" };
        roadMat.SetFloat("_Mode", 0f);
        roadMat.SetFloat("_Strength", 0.30f);
        roadMat.SetColor("_Tint", ThemeFx.RGB(0x34ff82));   // Vivid Alien Emerald-Green!
        roadMat.SetColor("_Accent", ThemeFx.RGB(0x5eff94)); // Luminous Neon Lime-Mint!
        roadMat.SetColor("_Violet", ThemeFx.RGB(0x22e8c0)); // Soft Sea-Aqua shimmer (ZERO purple!)
        roadMat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        roadMat.SetFloat("_DstBlend", (float)BlendMode.One);

        roadMesh = new Mesh { name = "Alien aurora highway FX" };
        roadMesh.vertices = new[]
        {
            new Vector3(-3.12f, -0.988f, -54f),
            new Vector3(-3.12f, -0.988f,  18f),
            new Vector3( 3.12f, -0.988f,  18f),
            new Vector3( 3.12f, -0.988f, -54f)
        };
        roadMesh.uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right };
        roadMesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
        roadMesh.RecalculateBounds();
        GameJuice.NewMesh("Alien aurora highway FX", root, roadMesh, roadMat, 3);

        // 3) High-Altitude Upper-Sky Aurora Borealis Drapes (strictly high in upper outer sky — NEVER cut ground or block huts!)
        auroraCurtainMat = new Material(shader) { name = "Alien upper-sky aurora drapes" };
        auroraCurtainMat.SetFloat("_Mode", 3f);
        auroraCurtainMat.SetFloat("_Strength", 0.20f);
        auroraCurtainMat.SetColor("_Tint", ThemeFx.RGB(0x34ff7e));   // Pure Alien Emerald-Green hem!
        auroraCurtainMat.SetColor("_Accent", ThemeFx.RGB(0x52ffa6)); // Luminous Electric Mint center!
        auroraCurtainMat.SetColor("_Violet", ThemeFx.RGB(0x1ee0b8)); // Soft Sea-Jade upper veil (ZERO purple!)
        auroraCurtainMat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        auroraCurtainMat.SetFloat("_DstBlend", (float)BlendMode.One);

        curtainMesh = GameJuice.QuadMesh(Vector3.right * 7.6f, Vector3.up * 6.8f);
        var curtainSpecs = new (float x, float y, float z, float yaw, float roll, float scale)[]
        {
            (-10.8f, 11.8f, -18f,  16f, -8f, 1.05f), // High outer left sky canopy (bottom at Y = 8.2 -> 100% clear of ground & huts!)
            ( 10.8f, 12.2f, -14f, -16f,  8f, 1.08f), // High outer right sky canopy (bottom at Y = 8.5 -> 100% clear of ground & huts!)
        };
        for (int k = 0; k < curtainSpecs.Length; k++)
        {
            var sp = curtainSpecs[k];
            Transform st = GameJuice.NewMesh("Aurora curtain " + k, root, curtainMesh, auroraCurtainMat, 5).transform;
            st.localPosition = new Vector3(sp.x, sp.y, sp.z);
            st.localRotation = Quaternion.Euler(0f, sp.yaw, sp.roll);
            st.localScale = Vector3.one * sp.scale;
        }

        // 4) Serene, Sparse Rising Alien Emerald Motes (WallRushFx additive — crisp sparkle, ZERO sprite box edges!)
        Shader fxShader = Resources.Load<Shader>("WallRushFx");
        sporeTex = AuroraMoteTexture(64);
        sporeMat = new Material(fxShader) { name = "Alien rising aurora motes", mainTexture = sporeTex };
        sporeMat.SetColor("_Color", Color.white);
        sporeMat.SetFloat("_DstBlend", (float)BlendMode.One);
        RisingAuroraMotes(root, "Gentle rising emerald motes",   new Vector3( 0.0f, 0.8f, -24f), new Vector3(12.0f, 3.6f, 44f),  7f, 0.08f, 0.17f);
        RisingAuroraMotes(root, "Left flank rising green motes", new Vector3(-7.0f, 0.6f, -18f), new Vector3( 4.6f, 2.0f, 48f),  5f, 0.10f, 0.21f);
        RisingAuroraMotes(root, "Right flank rising green motes",new Vector3( 7.0f, 0.6f, -18f), new Vector3( 4.6f, 2.0f, 48f),  5f, 0.10f, 0.21f);

        // 5) Whisper-Light Outer-Flank Vertical Emerald Aurora Filaments (completely clear of center road & huts!)
        threadTex = FilamentTexture(64);
        threadMat = new Material(fxShader) { name = "Alien aurora filaments", mainTexture = threadTex };
        threadMat.SetColor("_Color", Color.white);
        threadMat.SetFloat("_DstBlend", (float)BlendMode.One);
        AuroraFilaments(root, "Left outer aurora wisps",  new Vector3(-7.6f, 0.8f, -18f), new Vector3(4.2f, 2.0f, 44f), 3.2f);
        AuroraFilaments(root, "Right outer aurora wisps", new Vector3( 7.6f, 0.8f, -18f), new Vector3(4.2f, 2.0f, 44f), 3.2f);

        // 6) Horizon Valley Mist & Live Spaceship Landing Downwash Wind-Burst (seamlessly hides the land/background division!)
        downwashMat = new Material(shader) { name = "Alien UFO downwash fog & wind burst" };
        downwashMat.SetFloat("_Mode", 4f);
        downwashMat.SetFloat("_Strength", 0.74f);
        downwashMat.SetColor("_Tint", ThemeFx.RGB(0x2cf280));
        downwashMat.SetColor("_Accent", ThemeFx.RGB(0x5effa8));
        downwashMat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        downwashMat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);

        downwashMesh = GameJuice.QuadMesh(Vector3.right * 24.0f, Vector3.up * 2.85f);
        Transform dwTr = GameJuice.NewMesh("UFO landing downwash fog", root, downwashMesh, downwashMat, 5).transform;
        dwTr.localPosition = new Vector3(0f, 0.65f, 16.4f);

        // Ultra-feathered strictly-circular mist wisps using WallRushFx (zero alpha well before quad borders -> ZERO card edges!)
        mistTex = SoftMistTexture(128);
        mistPuffMat = new Material(fxShader) { name = "Alien horizon wind-burst mist", mainTexture = mistTex };
        mistPuffMat.SetColor("_Color", Color.white);
        mistPuffMat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        HorizonWindMist(root, "UFO downwash wind left",  -1f);
        HorizonWindMist(root, "UFO downwash wind right",  1f);
    }

    private void HorizonWindMist(Transform root, string name, float dirSign)
    {
        ParticleSystem ps = GameJuice.NewParticles(name, root, mistPuffMat, 5, 28, 3.6f, 0f, 3.2f);
        ps.transform.position = new Vector3(dirSign * 1.2f, -0.05f, 14.8f);
        var main = ps.main;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.startLifetime = new ParticleSystem.MinMaxCurve(2.4f, 3.6f);
        main.startSize = new ParticleSystem.MinMaxCurve(1.8f, 3.1f);
        main.startSpeed = 0f;
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        Color cLo = ThemeFx.RGB(0x145842); cLo.a = 0.11f;
        Color cHi = ThemeFx.RGB(0x2ee882); cHi.a = 0.09f;
        main.startColor = new ParticleSystem.MinMaxGradient(cLo, cHi);
        main.prewarm = true;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(3.8f, 0.85f, 1.8f);

        var emission = ps.emission;
        emission.rateOverTime = 4.2f;

        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.Local;
        vel.x = new ParticleSystem.MinMaxCurve(dirSign * 1.6f, dirSign * 3.4f);
        vel.y = new ParticleSystem.MinMaxCurve(0.08f, 0.36f);
        vel.z = new ParticleSystem.MinMaxCurve(-0.2f, 0.2f);

        var rot = ps.rotationOverLifetime;
        rot.enabled = true;
        rot.z = new ParticleSystem.MinMaxCurve(-0.22f, 0.22f);

        var sol = ps.sizeOverLifetime;
        sol.enabled = true;
        sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.65f), new Keyframe(0.55f, 1.12f), new Keyframe(1f, 1.32f)));

        ApplySoftFade(ps);
        ps.Play();
    }

    private void RisingAuroraMotes(Transform root, string name, Vector3 pos, Vector3 box, float rate, float minSize, float maxSize)
    {
        ParticleSystem ps = GameJuice.NewParticles(name, root, sporeMat, 7, 120, 4.4f, 0f, maxSize);
        ps.transform.position = pos;
        var main = ps.main;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.startLifetime = new ParticleSystem.MinMaxCurve(2.8f, 4.4f);
        main.startSize = new ParticleSystem.MinMaxCurve(minSize, maxSize);
        main.startSpeed = 0f;

        // 100% Pure Alien Emerald-Green, Electric Lime & Luminous Mint palette (ZERO purple dots!)
        var pal = new Gradient();
        pal.SetKeys(
            new[]
            {
                new GradientColorKey(ThemeFx.RGB(0x32ff7e), 0.00f),
                new GradientColorKey(ThemeFx.RGB(0x6aff9e), 0.48f),
                new GradientColorKey(ThemeFx.RGB(0x2ef0c8), 0.82f),
                new GradientColorKey(ThemeFx.RGB(0xc8ffe4), 1.00f),
            },
            new[] { new GradientAlphaKey(0.76f, 0f), new GradientAlphaKey(0.76f, 1f) }
        );
        main.startColor = new ParticleSystem.MinMaxGradient(pal) { mode = ParticleSystemGradientMode.RandomColor };
        main.prewarm = true;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = box;

        var emission = ps.emission;
        emission.rateOverTime = rate;

        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.Local;
        vel.x = new ParticleSystem.MinMaxCurve(-0.32f, 0.32f);
        vel.y = new ParticleSystem.MinMaxCurve(0.85f, 1.85f); // Unmistakable rising anti-gravity lift across screen!
        vel.z = new ParticleSystem.MinMaxCurve(0.4f, 2.2f);

        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.54f;
        noise.frequency = 0.56f;
        noise.scrollSpeed = 0.44f;

        ApplySoftFade(ps);
        ps.Play();
    }

    private void AuroraFilaments(Transform root, string name, Vector3 pos, Vector3 box, float rate)
    {
        ParticleSystem ps = GameJuice.NewParticles(name, root, threadMat, 7, 84, 3.6f, 0f, 0.12f);
        ps.transform.position = pos;
        var main = ps.main;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.startLifetime = new ParticleSystem.MinMaxCurve(2.2f, 3.6f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.060f, 0.115f);
        main.startSpeed = 0f;

        Color lo = ThemeFx.RGB(0x36ff84); lo.a = 0.68f;
        Color hi = ThemeFx.RGB(0x2cf2dc); hi.a = 0.62f;
        main.startColor = new ParticleSystem.MinMaxGradient(lo, hi);
        main.prewarm = true;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = box;

        var emission = ps.emission;
        emission.rateOverTime = rate;

        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.Local;
        vel.x = new ParticleSystem.MinMaxCurve(-0.18f, 0.18f);
        vel.y = new ParticleSystem.MinMaxCurve(1.65f, 2.85f);
        vel.z = new ParticleSystem.MinMaxCurve(-0.20f, 0.20f);

        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.28f;
        noise.frequency = 0.48f;
        noise.scrollSpeed = 0.34f;

        var pr = ps.GetComponent<ParticleSystemRenderer>();
        pr.renderMode = ParticleSystemRenderMode.Stretch;
        pr.lengthScale = 6.2f;
        pr.velocityScale = 0.20f;

        ApplySoftFade(ps);
        ps.Play();
    }

    private static void ApplySoftFade(ParticleSystem ps)
    {
        var fade = ps.colorOverLifetime;
        fade.enabled = true;
        var g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.18f), new GradientAlphaKey(0.86f, 0.72f), new GradientAlphaKey(0f, 1f) }
        );
        fade.color = g;
    }

    private static Texture2D AuroraMoteTexture(int size)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "AlienAuroraMote" };
        var px = new Color32[size * size];
        float half = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x - half) / half, v = (y - half) / half;
                float r2 = u * u + v * v;
                // Delicate glowing star-wisp core + subtle 4-point aurora sparkle + airy halo (NOT a clunky hard circle!)
                float core = Mathf.Exp(-12.5f * r2);
                float halo = Mathf.Exp(-4.2f * r2) * 0.34f;
                float glintH = Mathf.Exp(-34.0f * v * v - 4.2f * u * u) * 0.55f;
                float glintV = Mathf.Exp(-34.0f * u * u - 4.2f * v * v) * 0.55f;
                float edge = Mathf.Clamp01((1f - Mathf.Sqrt(r2)) * 2.8f);
                float a = Mathf.Clamp01((core + halo + glintH + glintV) * edge);
                px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        return tex;
    }

    private static Texture2D FilamentTexture(int size)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "AlienFilament" };
        var px = new Color32[size * size];
        float half = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x - half) / half, v = (y - half) / half;
                float across = Mathf.Exp(-14.0f * v * v);
                float along = Mathf.Exp(-3.4f * u * u) * Mathf.Clamp01((1f - Mathf.Abs(u)) * 3.5f);
                float a = Mathf.Clamp01(across * along);
                px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        return tex;
    }

    private static Texture2D SoftMistTexture(int size)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "AlienSoftMist" };
        var px = new Color32[size * size];
        float half = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x - half) / half, v = (y - half) / half;
                float r = Mathf.Sqrt(u * u + v * v);
                // Strictly reaches 0.000 alpha by r = 0.76 with C2 smooth falloff -> outer 24% is pure transparent!
                float mask = 1f - Mathf.Clamp01((r - 0.04f) / 0.72f);
                float quintic = mask * mask * mask * (mask * (mask * 6f - 15f) + 10f);
                float soft = Mathf.Exp(-3.2f * r * r) * quintic;
                byte a = r >= 0.76f ? (byte)0 : (byte)(Mathf.Clamp01(soft) * 255f);
                px[y * size + x] = new Color32(255, 255, 255, a);
            }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        return tex;
    }

    public void Tick(float travel, float playerX = 0f, float beat = 0f)
    {
        float dt = Mathf.Min(Time.deltaTime, 0.05f);
        skyClock += dt;
        smoothX = Mathf.Lerp(smoothX, playerX, 1f - Mathf.Exp(-6f * dt));

        skyMat.SetFloat(SecondsId, skyClock);
        skyMat.SetFloat(ParallaxId, -smoothX * 0.045f);
        skyMat.SetFloat(BeatId, beat);

        roadMat.SetFloat(TravelId, travel);
        roadMat.SetFloat(BeatId, beat);
        roadMat.SetFloat(BeamXId, HorizonModel.BeamTrackX);

        auroraCurtainMat.SetFloat(BeatId, beat);

        downwashMat.SetFloat(BeatId, beat);
        downwashMat.SetFloat(BeamXId, HorizonModel.BeamTrackX);
    }

    public void Dispose()
    {
        Object.Destroy(skyMat);
        Object.Destroy(skyDome);
        Object.Destroy(roadMat);
        Object.Destroy(roadMesh);
        Object.Destroy(auroraCurtainMat);
        Object.Destroy(curtainMesh);
        Object.Destroy(downwashMat);
        Object.Destroy(downwashMesh);
        Object.Destroy(mistPuffMat);
        Object.Destroy(mistTex);
        Object.Destroy(sporeMat);
        Object.Destroy(sporeTex);
        Object.Destroy(threadMat);
        Object.Destroy(threadTex);
    }
}
