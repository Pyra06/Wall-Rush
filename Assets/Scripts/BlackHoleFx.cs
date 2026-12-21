using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Theme (4) Event Horizon — Clean, Cohesive Obsidian + Volcanic Crimson + Lunar Silver + Icy Cyan Ambience:
///   1) Deep Cosmic Starry Night Sky + Restrained Live Working Silver-Cyan Celestial Clock (`WallRushOrbitSky`)
///   2) True 3D Parallax-Depth Fractured Volcanic Basalt Road (`WallRushBlackHole` Mode 0) scrolling strictly 1:1
///      backwards beneath the player with beveled stone slab edges, recessed crack walls, and deep icy-cyan rift glow
///   3) 5 generously spaced, ultra-delicate cool lunar-silver &amp; icy-cyan Floating Hollow Clocks drifting calmly
///      along the outer flanks (at most 2-3 subtle echoes visible at once — zero overlapping clutter!)
///   4) Refined outer flanking atmosphere: light torn crimson leaves, fine icy-cyan stardust, and whisper wind threads.
/// </summary>
public sealed class BlackHoleFx
{
    private static readonly int SecondsId  = Shader.PropertyToID("_Seconds");
    private static readonly int ParallaxId = Shader.PropertyToID("_ParallaxX");
    private static readonly int BeatId     = Shader.PropertyToID("_Beat");

    private readonly Material skyMat, roadCracks, clockMat, leafMat, sparkMat, streakMat;
    private readonly Mesh skyDome, floor, clockQuad;
    private readonly Texture2D leafTex, sparkTex, streakTex;
    private readonly List<HollowClock> clocks = new();
    private float clockTime, smoothX;

    private struct HollowClock
    {
        public Transform tr;
        public float baseX, baseY, baseZ;
        public float speedZ, scale;
        public float bobAmp, bobFreq;
        public float yawBase, pitchBase, rollSpeed;
        public float phase;
    }

    public BlackHoleFx(Transform root)
    {
        // 1) Deep Cosmic Starry Night Sky + Restrained Live Working Lunar-Silver/Cyan Celestial Clock (behind parallax at z = 957.6)
        skyMat = new Material(Resources.Load<Shader>("WallRushOrbitSky")) { name = "Orbit cosmic clock sky" };
        skyDome = GameJuice.QuadMesh(Vector3.right * 650f, Vector3.up * 380f);
        Transform skyTr = GameJuice.NewMesh("Orbit cosmic sky", root, skyDome, skyMat, 0).transform;
        skyTr.localScale = Vector3.one * 2.82f;
        skyTr.localPosition = new Vector3(0f, 4.36f - 47.36f * 2.82f, -50.5f + 357.5f * 2.82f);

        // 2) Sleek, unique Black Hole gravitational road VFX (soft far portal reflection + periodic forward-sweeping
        //    gravitational time-dilation pulse wave + clean straight outer-shoulder photon pull threads — ZERO wavy lines!)
        Shader bhShader = Resources.Load<Shader>("WallRushBlackHole");
        roadCracks = new Material(bhShader) { name = "Black hole gravitational road pulse" };
        roadCracks.SetFloat("_Mode", 0f);
        roadCracks.SetFloat("_Strength", 0.30f);
        roadCracks.SetColor("_Tint", ThemeFx.RGB(0x46dcff));
        roadCracks.SetColor("_Accent", ThemeFx.RGB(0xd4f6ff));
        roadCracks.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        roadCracks.SetFloat("_DstBlend", (float)BlendMode.One);

        floor = new Mesh { name = "Event horizon gravitational road VFX" };
        floor.vertices = new[]
        {
            new Vector3(-3.12f, -0.988f, -54f),
            new Vector3(-3.12f, -0.988f,  18f),
            new Vector3( 3.12f, -0.988f,  18f),
            new Vector3( 3.12f, -0.988f, -54f)
        };
        floor.uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right };
        floor.triangles = new[] { 0, 1, 2, 0, 2, 3 };
        floor.RecalculateBounds();
        GameJuice.NewMesh("Event horizon gravitational road VFX", root, floor, roadCracks, 3);

        // 3) ONLY 5 generously spaced, delicate translucent cool lunar-silver & icy-cyan Floating Hollow Clock Echoes
        //    Elevated cleanly in the open canyon sky ABOVE all roadside monuments (zero overlap with Sundial/Hourglass!)
        Shader clockShader = Resources.Load<Shader>("WallRushOrbitClock");
        clockMat = new Material(clockShader) { name = "Orbit floating hollow clocks" };
        clockMat.SetFloat("_Strength", 0.34f);
        clockMat.SetColor("_Tint", ThemeFx.RGB(0x9ec4da));   // cool lunar silver-blue (unified with sky clock!)
        clockMat.SetColor("_Accent", ThemeFx.RGB(0x4ce4ff)); // electric icy-cyan ticking hand accent
        clockMat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        clockMat.SetFloat("_DstBlend", (float)BlendMode.One);

        clockQuad = new Mesh { name = "Orbit hollow clock base" };
        clockQuad.vertices = new[]
        {
            new Vector3(-0.5f, -0.5f, 0f),
            new Vector3(-0.5f,  0.5f, 0f),
            new Vector3( 0.5f,  0.5f, 0f),
            new Vector3( 0.5f, -0.5f, 0f)
        };
        clockQuad.uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right };
        clockQuad.triangles = new[] { 0, 1, 2, 0, 2, 3 };
        clockQuad.RecalculateBounds();

        Transform clocksRoot = new GameObject("Floating hollow clocks").transform;
        clocksRoot.SetParent(root, false);

        var specs = new (float x, float y, float z, float s, float st, float cy, float a)[]
        {
            (-6.35f, 3.85f, -37.0f, 1.48f, 0f, 0.35f, 0.68f),
            ( 6.60f, 4.15f, -27.5f, 1.62f, 0f, 0.45f, 0.64f),
            (-7.25f, 4.55f, -18.0f, 1.72f, 1f, 0.55f, 0.54f),
            ( 7.35f, 3.90f,  -9.5f, 1.58f, 0f, 0.40f, 0.58f),
            (-7.95f, 4.85f,  -2.0f, 1.74f, 0f, 0.50f, 0.52f),
        };

        for (int k = 0; k < specs.Length; k++)
        {
            var sp = specs[k];
            Mesh m = Object.Instantiate(clockQuad);
            m.name = $"OrbitClock_{k}";
            float ph = (k * 0.618034f) % 1f;
            Color vc = new Color(ph, sp.st, sp.cy, sp.a);
            m.colors = new[] { vc, vc, vc, vc };
            m.UploadMeshData(true);

            Transform tr = GameJuice.NewMesh($"OrbitClock_{k}", clocksRoot, m, clockMat, 8).transform;
            float sgn = Mathf.Sign(sp.x);
            clocks.Add(new HollowClock
            {
                tr = tr,
                baseX = sp.x,
                baseY = sp.y,
                baseZ = sp.z,
                speedZ = 1.9f + (k % 3) * 0.35f,
                scale = sp.s,
                bobAmp = 0.22f + (k % 2) * 0.08f,
                bobFreq = 0.85f + k * 0.14f,
                yawBase = -sgn * (26f + (k % 3) * 8f),
                pitchBase = (k % 2 == 0 ? 8f : -6f),
                rollSpeed = (k % 2 == 0 ? 1f : -1f) * (3.5f + k * 1.2f),
                phase = k * 1.65f
            });
        }
        UpdateHollowClocks(0f);

        // 4) Clean, understated flanking atmosphere + Zero-G road-curb ionized motes lifting off the highway edges!
        sparkTex = SoftSparkTexture(48);
        sparkMat = new Material(Shader.Find("Sprites/Default")) { name = "Orbit ionized stardust", mainTexture = sparkTex };
        FlankDrift(root, "Left cyan dust",  new Vector3(-6.4f, 2.2f, -24f), new Vector3(4.8f, 4.4f, 42f), ThemeFx.RGB(0x46dcff), ThemeFx.RGB(0xdffaff), 0.64f, 16f, 0.05f, 0.12f, 5.5f, 10.0f, 0.7f, 1.6f);
        FlankDrift(root, "Right cyan dust", new Vector3( 6.4f, 2.2f, -24f), new Vector3(4.8f, 4.4f, 42f), ThemeFx.RGB(0x46dcff), ThemeFx.RGB(0xdffaff), 0.64f, 16f, 0.05f, 0.12f, 5.5f, 10.0f, 0.7f, 1.6f);
        // Zero-G road-edge starlight motes gently detaching upward off the left/right curbs toward the Black Hole!
        FlankDrift(root, "Left curb zero-G sparks",  new Vector3(-2.96f, -0.92f, -20f), new Vector3(0.26f, 0.08f, 52f), ThemeFx.RGB(0x52e4ff), ThemeFx.RGB(0xebfcff), 0.76f, 18f, 0.035f, 0.085f, 7.5f, 13.5f, 0.55f, 1.35f);
        FlankDrift(root, "Right curb zero-G sparks", new Vector3( 2.96f, -0.92f, -20f), new Vector3(0.26f, 0.08f, 52f), ThemeFx.RGB(0x52e4ff), ThemeFx.RGB(0xebfcff), 0.76f, 18f, 0.035f, 0.085f, 7.5f, 13.5f, 0.55f, 1.35f);

        streakTex = TaperedStreakTexture(64, 16);
        streakMat = new Material(Shader.Find("Sprites/Default")) { name = "Orbit wind threads", mainTexture = streakTex };
        WindThreads(root, "Left wind threads",  -1f);
        WindThreads(root, "Right wind threads",  1f);

        leafTex = TornLeafTexture(64);
        leafMat = new Material(Shader.Find("Sprites/Default")) { name = "Torn volcanic leaves", mainTexture = leafTex };
        TornLeaves(root, "Left torn leaves",  new Vector3(-7.4f, 1.8f, -22f), new Vector3(4.6f, 3.8f, 42f), 7f);
        TornLeaves(root, "Right torn leaves", new Vector3( 7.4f, 1.8f, -22f), new Vector3(4.6f, 3.8f, 42f), 7f);
    }

    private void UpdateHollowClocks(float t)
    {
        const float ZMin = -44f, ZMax = 3f, ZSpan = ZMax - ZMin;
        for (int i = 0; i < clocks.Count; i++)
        {
            HollowClock c = clocks[i];
            if (c.tr == null) continue;
            float z = ZMin + Mathf.Repeat((c.baseZ - ZMin) + t * c.speedZ, ZSpan);
            float u = (z - ZMin) / ZSpan;
            float x = c.baseX + 0.22f * Mathf.Sin(t * 0.65f + c.phase);
            float y = c.baseY + Mathf.Lerp(0.0f, 0.50f, u) + c.bobAmp * Mathf.Sin(t * c.bobFreq + c.phase);

            float env = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.0f, 0.16f, u))
                      * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.68f, 1.0f, u)));
            float scl = c.scale * env;

            Quaternion rot = Quaternion.Euler(
                c.pitchBase + 6f * Mathf.Sin(t * 0.50f + c.phase),
                c.yawBase + 8f * Mathf.Cos(t * 0.42f + c.phase),
                t * c.rollSpeed + c.phase * 25f);

            c.tr.SetLocalPositionAndRotation(new Vector3(x, y, z), rot);
            c.tr.localScale = Vector3.one * scl;
        }
    }

    private void FlankDrift(Transform root, string name, Vector3 pos, Vector3 box, Color lo, Color hi,
        float alpha, float rate, float minS, float maxS, float zMin, float zMax, float yMin, float yMax)
    {
        ParticleSystem ps = GameJuice.NewParticles(name, root, sparkMat, 7, 120, 3.4f, 0f, maxS);
        ps.transform.position = pos;
        var main = ps.main;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.startLifetime = new ParticleSystem.MinMaxCurve(2.2f, 3.4f);
        main.startSize = new ParticleSystem.MinMaxCurve(minS, maxS);
        main.startSpeed = 0f;
        lo.a = alpha * 0.72f; hi.a = alpha;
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
        vel.x = new ParticleSystem.MinMaxCurve(-0.26f, 0.26f);
        vel.y = new ParticleSystem.MinMaxCurve(yMin, yMax);
        vel.z = new ParticleSystem.MinMaxCurve(zMin, zMax);

        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.38f;
        noise.frequency = 0.56f;
        noise.scrollSpeed = 0.46f;

        ApplySoftFade(ps);
        ps.Play();
    }

    private void WindThreads(Transform root, string name, float side)
    {
        ParticleSystem ps = GameJuice.NewParticles(name, root, streakMat, 6, 48, 2.0f, 0f, 0.14f);
        ps.transform.position = new Vector3(side * 7.2f, 1.8f, -24f);
        var main = ps.main;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.4f, 2.0f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.12f);
        main.startSpeed = 0f;
        Color cLo = ThemeFx.RGB(0x4ce0ff); cLo.a = 0.24f;
        Color cHi = ThemeFx.RGB(0xbad8ea); cHi.a = 0.20f;
        main.startColor = new ParticleSystem.MinMaxGradient(cLo, cHi);
        main.prewarm = true;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(4.0f, 3.2f, 40f);

        var emission = ps.emission;
        emission.rateOverTime = 10f;

        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.Local;
        vel.x = new ParticleSystem.MinMaxCurve(-side * 0.20f, -side * 0.55f);
        vel.y = new ParticleSystem.MinMaxCurve(0.40f, 1.15f);
        vel.z = new ParticleSystem.MinMaxCurve(14.0f, 20.0f);

        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.50f;
        noise.frequency = 0.50f;
        noise.scrollSpeed = 0.52f;

        var ren = ps.GetComponent<ParticleSystemRenderer>();
        ren.renderMode = ParticleSystemRenderMode.Stretch;
        ren.velocityScale = 0.082f;
        ren.lengthScale = 1.25f;

        ApplySoftFade(ps);
        ps.Play();
    }

    private void TornLeaves(Transform root, string name, Vector3 pos, Vector3 box, float rate)
    {
        ParticleSystem ps = GameJuice.NewParticles(name, root, leafMat, 7, 64, 3.2f, 0f, 0.26f);
        ps.transform.position = pos;
        var main = ps.main;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.startLifetime = new ParticleSystem.MinMaxCurve(2.2f, 3.2f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.15f, 0.26f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startSpeed = 0f;
        Color cLo = ThemeFx.RGB(0x8c2e28); cLo.a = 0.88f;
        Color cHi = ThemeFx.RGB(0xc45638); cHi.a = 0.90f;
        main.startColor = new ParticleSystem.MinMaxGradient(cLo, cHi);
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
        vel.x = new ParticleSystem.MinMaxCurve(-0.30f, 0.30f);
        vel.y = new ParticleSystem.MinMaxCurve(0.65f, 1.55f);
        vel.z = new ParticleSystem.MinMaxCurve(7.0f, 12.0f);

        var rot = ps.rotationOverLifetime;
        rot.enabled = true;
        rot.z = new ParticleSystem.MinMaxCurve(-3.4f, 3.4f);

        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.50f;
        noise.frequency = 0.70f;
        noise.scrollSpeed = 0.52f;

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
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.16f), new GradientAlphaKey(0.84f, 0.72f), new GradientAlphaKey(0f, 1f) }
        );
        fade.color = g;
    }

    private static Texture2D TaperedStreakTexture(int w, int h)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "OrbitStreak" };
        var px = new Color32[w * h];
        for (int y = 0; y < h; y++)
        {
            float v = (y / (float)(h - 1)) * 2f - 1f;
            float across = Mathf.Exp(-5.5f * v * v);
            for (int x = 0; x < w; x++)
            {
                float u = x / (float)(w - 1);
                float along = Mathf.Sin(u * Mathf.PI);
                along = along * along;
                px[y * w + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(across * along) * 255f));
            }
        }
        tex.SetPixels32(px); tex.Apply(false, true);
        return tex;
    }

    private static Texture2D TornLeafTexture(int size)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "TornAutumnLeaf" };
        var px = new Color32[size * size];
        float half = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x - half) / half, v = (y - half) / half;
                float curveV = v - 0.14f * (1f - u * u);
                float span = Mathf.Max(0f, 1f - u * u);
                float maxW = 0.44f * Mathf.Pow(span, 0.78f) * (1.15f - 0.25f * u);
                float alpha = Mathf.Clamp01((maxW - Mathf.Abs(curveV)) * 10f);
                float vein = Mathf.Exp(-Mathf.Abs(curveV) * 14f) * 0.18f;
                byte lum = (byte)(Mathf.Clamp01((curveV > 0f ? 0.96f : 0.78f) + vein) * 255f);
                px[y * size + x] = new Color32(lum, lum, lum, (byte)(alpha * 255f));
            }
        tex.SetPixels32(px); tex.Apply(false, true);
        return tex;
    }

    private static Texture2D SoftSparkTexture(int size)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "OrbitSpark" };
        var px = new Color32[size * size];
        float half = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x - half) / half, v = (y - half) / half;
                float r2 = u * u + v * v;
                float a = Mathf.Exp(-6.8f * r2) * Mathf.Clamp01((1f - Mathf.Sqrt(r2)) * 3.0f);
                px[y * size + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(a) * 255f));
            }
        tex.SetPixels32(px); tex.Apply(false, true);
        return tex;
    }

    public void Tick(float travel, float playerX = 0f, float beat = 0f)
    {
        clockTime += Time.deltaTime;
        smoothX = Mathf.Lerp(smoothX, playerX, 1f - Mathf.Exp(-3.5f * Time.deltaTime));
        roadCracks.SetFloat("_Travel", travel);
        roadCracks.SetFloat(BeatId, beat);
        skyMat.SetFloat(SecondsId, clockTime);
        skyMat.SetFloat(ParallaxId, -smoothX * 0.045f);
        skyMat.SetFloat(BeatId, beat);
        UpdateHollowClocks(clockTime);
    }

    public void Dispose()
    {
        for (int i = 0; i < clocks.Count; i++)
        {
            if (clocks[i].tr != null)
            {
                var mf = clocks[i].tr.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null) Object.Destroy(mf.sharedMesh);
            }
        }
        clocks.Clear();
        Object.Destroy(skyMat); Object.Destroy(skyDome);
        Object.Destroy(roadCracks); Object.Destroy(floor);
        Object.Destroy(clockMat); Object.Destroy(clockQuad);
        Object.Destroy(leafMat); Object.Destroy(leafTex);
        Object.Destroy(sparkMat); Object.Destroy(sparkTex);
        Object.Destroy(streakMat); Object.Destroy(streakTex);
    }
}
