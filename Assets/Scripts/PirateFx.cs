using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Theme (3) Pirate Cove V8 — Crisp Tropical Night Rain, Distant Sea Lightning &amp; Wet Road Raindrop Ripples:
///   - Preserves the exact clean V6 twilight look (ZERO yellow bokeh polka-dots, ZERO sky beams, ZERO road glare!).
///   1) Calm, Refined Twinkling Twilight Starfield &amp; Rare Shooting Star (`WallRushPirate` Mode 5) strictly behind Harvest Moon.
///   2) Subtle Distant Sea Sheet-Lightning Glow &amp; Occasional Forked Horizon Bolt (`WallRushPirate` Mode 10) behind the
///      silhouette mountains, palm islands &amp; sailing pirate ships!
///   3) Silky 3-Layer Tropical Night Rain / Coastal Drizzle (`WallRush/Fx` alpha-blended parallel angled needle drops —
///      smooth, translucent, uniform slant, ZERO ugly thick scratch lines!).
///   4) Delicate Wet Road Raindrop Impact Ripples (`WallRushPirate` Mode 9) anchored 1:1 to the dark charcoal road.
///   5) Light Low Twilight Coastal Sea-Mist Bank (`WallRushPirate` Mode 2) keeping the Skull Cave &amp; sea crisp.
/// </summary>
public sealed class PirateFx
{
    private static readonly int BeatId      = Shader.PropertyToID("_Beat");
    private static readonly int ParallaxXId = Shader.PropertyToID("_ParallaxX");
    private static readonly int TravelId    = Shader.PropertyToID("_Travel");

    private readonly Material starMat, stormMat, mistMat, rippleMat, rainMat;
    private readonly Mesh starMesh, stormMesh, mistMesh, rippleMesh;
    private readonly Texture2D rainTex;
    private float smoothX;

    public PirateFx(Transform root)
    {
        Shader pirateShader = Resources.Load<Shader>("WallRushPirate");
        Shader fxShader = Resources.Load<Shader>("WallRushFx");

        // 1) Calm, Refined Twinkling Twilight Starfield layered cleanly behind the Harvest Moon (-6) & above sky gradient (-8)!
        starMat = new Material(pirateShader) { name = "Pirate twinkling twilight stars" };
        starMat.SetFloat("_Mode", 5f);
        starMat.SetFloat("_Strength", 0.64f);
        starMat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        starMat.SetFloat("_DstBlend", (float)BlendMode.One);

        starMesh = GameJuice.QuadMesh(Vector3.right * 1150f, Vector3.up * 165f);
        Transform starTr = GameJuice.NewMesh("Pirate twinkling starfield", root, starMesh, starMat, -7).transform;
        starTr.localPosition = new Vector3(0f, 205f, 881.0f);

        // 2) Subtle Distant Sea Sheet-Lightning & Occasional Horizon Forked Bolt (strictly behind mountains & sailing ships!)
        stormMat = new Material(pirateShader) { name = "Pirate distant sea lightning" };
        stormMat.SetFloat("_Mode", 10f);
        stormMat.SetFloat("_Strength", 0.72f);
        stormMat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        stormMat.SetFloat("_DstBlend", (float)BlendMode.One);

        // Covers world Y = -90..+310 at z = 881.5 (top of screen down past the sea horizon behind mountains & ships)
        stormMesh = GameJuice.QuadMesh(Vector3.right * 650f, Vector3.up * 200f);
        Transform stormTr = GameJuice.NewMesh("Pirate distant sea lightning", root, stormMesh, stormMat, -7).transform;
        stormTr.localPosition = new Vector3(0f, 110f, 881.5f);

        // 3) Light, Low Twilight Coastal Sea-Mist Bank along the road-horizon seam (keeps Skull Cave & sea crisp!)
        mistMat = new Material(pirateShader) { name = "Pirate twilight sea-mist bank" };
        mistMat.SetFloat("_Mode", 2f);
        mistMat.SetFloat("_Strength", 0.24f);
        mistMat.SetColor("_Tint", ThemeFx.RGB(0xff8e36));
        mistMat.SetColor("_Accent", ThemeFx.RGB(0xffdf94));
        mistMat.SetColor("_MistColor", ThemeFx.RGB(0x53203d));
        mistMat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        mistMat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);

        mistMesh = GameJuice.QuadMesh(Vector3.right * 24.0f, Vector3.up * 1.55f);
        Transform mistTr = GameJuice.NewMesh("Pirate coastal sea-mist", root, mistMesh, mistMat, 5).transform;
        mistTr.localPosition = new Vector3(0f, -0.05f, 16.4f);

        // 4) Tiny Delicate Wet Road Raindrop Impact Micro-Ripples on dark charcoal road (ZERO big hoops or glare!)
        rippleMat = new Material(pirateShader) { name = "Pirate wet road ripples" };
        rippleMat.SetFloat("_Mode", 9f);
        rippleMat.SetFloat("_Strength", 0.20f);
        rippleMat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        rippleMat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);

        rippleMesh = new Mesh { name = "Pirate wet road ripples" };
        rippleMesh.vertices = new[]
        {
            new Vector3(-3.15f, -0.974f, -54f),
            new Vector3(-3.15f, -0.974f,  26f),
            new Vector3( 3.15f, -0.974f,  26f),
            new Vector3( 3.15f, -0.974f, -54f),
        };
        rippleMesh.uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right };
        rippleMesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
        rippleMesh.RecalculateBounds();
        GameJuice.NewMesh("Pirate road rain ripples", root, rippleMesh, rippleMat, 3);

        // 5) Silky 3-Layer Tropical Night Rain / Fine Coastal Drizzle (parallel translucent needle drops, alpha-blended!)
        rainTex = RaindropTexture(16, 128);
        rainMat = new Material(fxShader) { name = "Pirate tropical night rain", mainTexture = rainTex };
        rainMat.SetColor("_Color", Color.white);
        rainMat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha); // Clean silky translucent rain (no white blowout!)

        // Clean uniform ~10° coastal drizzle slant (falling down-and-right with gentle sea breeze: vx = +3.2, vy = -18.0)
        // Far, Mid, and Near layers for unmistakable silky coastal rain without ever obscuring walls or Skull Cave!
        DrizzleLayer(root, "Far harbor rain",  new Vector3(-1.5f, 14.5f,   4f), new Vector3(36f, 4.0f, 36f), 130f, 1.30f, 0.040f, 0.056f, 1.15f, 1.70f, 2.9f, -16.8f, ThemeFx.RGB(0xcabde8), 0.27f, 6);
        DrizzleLayer(root, "Mid harbor rain",  new Vector3(-1.2f, 11.8f, -20f), new Vector3(24f, 3.2f, 24f), 115f, 1.05f, 0.032f, 0.046f, 1.00f, 1.50f, 3.2f, -18.2f, ThemeFx.RGB(0xdddff8), 0.36f, 7);
        DrizzleLayer(root, "Near harbor rain", new Vector3(-0.8f,  8.5f, -38f), new Vector3(14f, 2.2f, 11f),  48f, 0.72f, 0.022f, 0.034f, 0.75f, 1.15f, 3.4f, -19.5f, ThemeFx.RGB(0xebe8ff), 0.32f, 8);
    }

    private void DrizzleLayer(Transform root, string name, Vector3 pos, Vector3 box, float rate, float life,
        float wMin, float wMax, float hMin, float hMax, float vx, float vy, Color tint, float alpha, int sortingOrder)
    {
        ParticleSystem ps = GameJuice.NewParticles(name, root, rainMat, sortingOrder, 360, life, 0f, hMax);
        ps.transform.position = pos;
        var main = ps.main;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.85f, life * 1.10f);
        main.startSize3D = true;
        main.startSizeX = new ParticleSystem.MinMaxCurve(wMin, wMax);
        main.startSizeY = new ParticleSystem.MinMaxCurve(hMin, hMax);
        main.startSizeZ = 1f;
        main.startSpeed = 0f;
        // Exact visual slant matching fall direction (vx > 0, vy < 0 -> top tilts left '\', matching down-and-right travel!)
        float slantRad = Mathf.Atan2(vx, -vy);
        main.startRotation = new ParticleSystem.MinMaxCurve(-slantRad - 0.02f, -slantRad + 0.02f);
        tint.a = alpha;
        main.startColor = tint;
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
        vel.x = new ParticleSystem.MinMaxCurve(vx * 0.92f, vx * 1.08f);
        vel.y = new ParticleSystem.MinMaxCurve(vy * 1.08f, vy * 0.92f);
        vel.z = new ParticleSystem.MinMaxCurve(-0.8f, 0.4f);

        var fade = ps.colorOverLifetime;
        fade.enabled = true;
        var g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.12f), new GradientAlphaKey(0.90f, 0.82f), new GradientAlphaKey(0f, 1f) }
        );
        fade.color = g;
        ps.Play();
    }

    // Silky needle-tapered raindrop streak (velvety Gaussian width + long delicate tail + crisp teardrop head at bottom!)
    private static Texture2D RaindropTexture(int w, int h)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "PirateRaindrop" };
        var px = new Color32[w * h];
        float halfW = (w - 1) * 0.5f;
        for (int y = 0; y < h; y++)
        {
            float v = y / (float)(h - 1); // 0 = bottom droplet head, 1 = top wispy tail
            float headFade = Mathf.Clamp01(v / 0.14f);
            float tailFade = Mathf.Pow(Mathf.Clamp01(1f - v), 1.45f);
            float vProfile = headFade * tailFade * (1f + 0.45f * Mathf.Exp(-Mathf.Pow((v - 0.14f) / 0.08f, 2f)));
            for (int x = 0; x < w; x++)
            {
                float u = (x - halfW) / halfW;
                float uProfile = Mathf.Exp(-u * u * 5.8f) * Mathf.Clamp01((1f - Mathf.Abs(u)) * 2.5f);
                float a = Mathf.Clamp01(vProfile * uProfile);
                px[y * w + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        return tex;
    }

    public void Tick(float travel, float playerX, float beat = 0f)
    {
        float dt = Mathf.Min(Time.deltaTime, 0.05f);
        smoothX = Mathf.Lerp(smoothX, playerX, 1f - Mathf.Exp(-5f * dt));
        starMat.SetFloat(ParallaxXId, -smoothX * 0.008f);
        mistMat.SetFloat(BeatId, beat);
        rippleMat.SetFloat(TravelId, travel);
    }

    public void Dispose()
    {
        Object.Destroy(starMat);
        Object.Destroy(starMesh);
        Object.Destroy(stormMat);
        Object.Destroy(stormMesh);
        Object.Destroy(mistMat);
        Object.Destroy(mistMesh);
        Object.Destroy(rippleMat);
        Object.Destroy(rippleMesh);
        Object.Destroy(rainMat);
        Object.Destroy(rainTex);
    }
}
