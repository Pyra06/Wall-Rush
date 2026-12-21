using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Theme (2) Alpine Snow only: soft scalloped snowdrifts & frost-rime shimmer along the road edges, cool winter sky shafts,
/// multi-layer falling 6-pointed crystalline snowflakes, low skimming snow-spindrift mist and twinkling ice-dust glints.
/// All particle textures and lifetime gradients stay pure white so Linear space colours are tinted only once.
/// </summary>
public sealed class AlpineFx
{
    private readonly Material snowRoad, iceShafts, flakeMat, mistMat, glintMat;
    private readonly Mesh floor, beams;
    private readonly Texture2D flakeTex, mistTex, glintTex;

    public AlpineFx(Transform root)
    {
        Shader shader = Resources.Load<Shader>("WallRushAlpine");

        snowRoad = new Material(shader) { name = "Alpine road snow" };
        snowRoad.SetFloat("_Mode", 0f);
        snowRoad.SetFloat("_Strength", 0.72f);
        snowRoad.SetColor("_MidTint", ThemeFx.RGB(0xc8dcf0));
        snowRoad.SetColor("_Tint", ThemeFx.RGB(0xf7fbff));
        snowRoad.SetColor("_IceTint", ThemeFx.RGB(0x9ed8f8));
        snowRoad.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        snowRoad.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);

        iceShafts = new Material(shader) { name = "Alpine winter shafts" };
        iceShafts.SetFloat("_Mode", 1f);
        iceShafts.SetFloat("_Strength", 0.11f);
        iceShafts.SetColor("_Tint", ThemeFx.RGB(0xb4e6ff));
        iceShafts.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        iceShafts.SetFloat("_DstBlend", (float)BlendMode.One);

        floor = new Mesh { name = "Alpine snow floor" };
        floor.vertices = new[]
        {
            new Vector3(-3.26f, -0.975f, -60f),
            new Vector3(-3.26f, -0.975f, 110f),
            new Vector3(3.26f, -0.975f, 110f),
            new Vector3(3.26f, -0.975f, -60f)
        };
        floor.uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right };
        floor.triangles = new[] { 0, 1, 2, 0, 2, 3 };
        floor.RecalculateBounds();
        GameJuice.NewMesh("Road snow drift", root, floor, snowRoad, 3);

        beams = WinterBeams();
        GameJuice.NewMesh("Winter shafts", root, beams, iceShafts, 4);

        // 1) Multi-layer falling 6-pointed crystalline snowflakes (far, mid & near)
        flakeTex = SnowflakeTexture(64);
        flakeMat = new Material(Shader.Find("Sprites/Default")) { name = "Alpine snowflakes", mainTexture = flakeTex };
        Snowfall(root, "Alpine snowfall", new Vector3(-2f, 9.5f, -8f), new Vector3(34f, 4.5f, 76f), 54f, 0.12f, 0.29f, 5.4f, 0.85f);
        Snowfall(root, "Near snowfall", new Vector3(-1f, 5.5f, -36f), new Vector3(14f, 3.2f, 22f), 16f, 0.10f, 0.24f, 3.8f, 0.82f);

        // 2) Low-skimming alpine powder spindrift & freezing mountain mist
        mistTex = SoftMistTexture(96);
        mistMat = new Material(Shader.Find("Sprites/Default")) { name = "Alpine snow mist", mainTexture = mistTex };
        Spindrift(root, "Alpine spindrift", new Vector3(-7f, 0.35f, -10f), new Vector3(34f, 2.4f, 70f), 22f, 1.8f, 3.4f, 0.14f);
        Spindrift(root, "Near spindrift", new Vector3(-5f, 0.10f, -35f), new Vector3(15f, 1.6f, 20f), 8f, 1.3f, 2.4f, 0.12f);

        // 3) Suspended cold diamond-dust ice glints catching the winter light
        glintTex = IceGlintTexture(48);
        glintMat = new Material(Shader.Find("Sprites/Default")) { name = "Frost diamond dust", mainTexture = glintTex };
        DiamondDust(root, "Frost diamond dust", new Vector3(0f, 2.4f, -10f), new Vector3(30f, 6.5f, 72f), 32f, 0.06f, 0.15f, 4.2f);
    }

    private static Mesh WinterBeams()
    {
        var verts = new List<Vector3>();
        var uv = new List<Vector2>();
        var seeds = new List<Vector4>();
        var tris = new List<int>();
        float[] xs = { -7.2f, 7.8f, -11.4f, 11.0f, -8.8f, 13.4f };
        for (int i = 0; i < xs.Length; i++)
        {
            float x = xs[i], lean = -2.4f, bottom = 1.7f + 0.4f * (i % 3), top = 0.7f;
            int b = verts.Count;
            verts.Add(new Vector3(x + lean - top, 18.5f, 0f));
            verts.Add(new Vector3(x + lean + top, 18.5f, 0f));
            verts.Add(new Vector3(x + bottom, -1f, 0f));
            verts.Add(new Vector3(x - bottom, -1f, 0f));
            uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(1, 0)); uv.Add(new Vector2(1, 1)); uv.Add(new Vector2(0, 1));
            var seed = new Vector4(i * 15.2f, i * 2.4f, 0, 0);
            for (int k = 0; k < 4; k++) seeds.Add(seed);
            tris.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3 });
        }
        var mesh = new Mesh { name = "Alpine winter shafts" };
        mesh.SetVertices(verts);
        mesh.SetUVs(0, uv);
        mesh.SetUVs(1, seeds);
        mesh.SetTriangles(tris, 0);
        mesh.bounds = new Bounds(new Vector3(0f, 8f, 0f), new Vector3(60f, 40f, 300f));
        return mesh;
    }

    private void Snowfall(Transform root, string name, Vector3 center, Vector3 box, float rate, float sizeMin, float sizeMax, float life, float alpha)
    {
        ParticleSystem ps = GameJuice.NewParticles(name, root, flakeMat, 7, 500, life, 0f, 0.18f);
        ps.transform.position = center;
        var main = ps.main;
        main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startSpeed = 0f;
        Color flake = ThemeFx.RGB(0xf2faff);
        flake.a = alpha;
        main.startColor = flake;
        main.prewarm = true;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = box;

        var emission = ps.emission;
        emission.rateOverTime = rate;

        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.World;
        vel.x = new ParticleSystem.MinMaxCurve(0.6f, 2.2f);
        vel.y = new ParticleSystem.MinMaxCurve(-3.4f, -1.9f);
        vel.z = new ParticleSystem.MinMaxCurve(-2.4f, -0.8f);

        var rot = ps.rotationOverLifetime;
        rot.enabled = true;
        rot.z = new ParticleSystem.MinMaxCurve(-1.4f, 1.4f);

        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.75f;
        noise.frequency = 0.42f;

        var fade = ps.colorOverLifetime;
        fade.enabled = true;
        var g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.14f), new GradientAlphaKey(1f, 0.80f), new GradientAlphaKey(0f, 1f) }
        );
        fade.color = g;
        ps.Play();
    }

    private void Spindrift(Transform root, string name, Vector3 center, Vector3 box, float rate, float sizeMin, float sizeMax, float alpha)
    {
        ParticleSystem ps = GameJuice.NewParticles(name, root, mistMat, 6, 240, 3.2f, 0f, 1f);
        ps.transform.position = center;
        var main = ps.main;
        main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
        main.startSpeed = 0f;
        Color mist = ThemeFx.RGB(0xd8ecfa);
        mist.a = alpha;
        main.startColor = mist;
        main.prewarm = true;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = box;

        var emission = ps.emission;
        emission.rateOverTime = rate;

        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.World;
        vel.x = new ParticleSystem.MinMaxCurve(3.4f, 6.6f);
        vel.y = new ParticleSystem.MinMaxCurve(-0.18f, 0.24f);
        vel.z = new ParticleSystem.MinMaxCurve(-3.0f, -0.9f);

        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.45f;
        noise.frequency = 0.35f;

        var fade = ps.colorOverLifetime;
        fade.enabled = true;
        var g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.24f), new GradientAlphaKey(1f, 0.72f), new GradientAlphaKey(0f, 1f) }
        );
        fade.color = g;

        var pr = ps.GetComponent<ParticleSystemRenderer>();
        pr.renderMode = ParticleSystemRenderMode.Stretch;
        pr.velocityScale = 0.05f;
        pr.lengthScale = 1.8f;
        ps.Play();
    }

    private void DiamondDust(Transform root, string name, Vector3 center, Vector3 box, float rate, float sizeMin, float sizeMax, float life)
    {
        ParticleSystem ps = GameJuice.NewParticles(name, root, glintMat, 6, 320, life, 0f, 0.1f);
        ps.transform.position = center;
        var main = ps.main;
        main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
        main.startSpeed = 0f;
        Color glint = ThemeFx.RGB(0xbceeff);
        glint.a = 0.56f;
        main.startColor = glint;
        main.prewarm = true;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = box;

        var emission = ps.emission;
        emission.rateOverTime = rate;

        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.World;
        vel.x = new ParticleSystem.MinMaxCurve(0.8f, 2.4f);
        vel.y = new ParticleSystem.MinMaxCurve(-1.2f, -0.2f);
        vel.z = new ParticleSystem.MinMaxCurve(-1.6f, -0.4f);

        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.55f;
        noise.frequency = 0.55f;

        var fade = ps.colorOverLifetime;
        fade.enabled = true;
        var g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0.45f, 0.5f), new GradientAlphaKey(1f, 0.78f), new GradientAlphaKey(0f, 1f) }
        );
        fade.color = g;
        ps.Play();
    }

    // Pure white soft 6-pointed crystalline snowflake sprite (alpha only).
    private static Texture2D SnowflakeTexture(int size)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Snowflake" };
        var px = new Color32[size * size];
        float half = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float u = (x - half) / half, v = (y - half) / half;
                float r = Mathf.Sqrt(u * u + v * v);
                float a = Mathf.Atan2(v, u);
                // Sixfold star symmetry + soft snow core so it reads clearly at both small and near sizes
                float spoke = Mathf.Pow(0.5f + 0.5f * Mathf.Cos(a * 6f), 4f);
                float arm = Mathf.Clamp01((1f - r / (0.48f + 0.46f * spoke)) * 2.6f);
                float core = Mathf.Exp(-7.5f * r * r);
                float alpha = Mathf.Clamp01(Mathf.Max(core, arm * 0.85f) * Mathf.Clamp01((1f - r) * 3.5f));
                px[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
            }
        }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        return tex;
    }

    // Pure white ultra-soft gaussian mist puff (alpha only).
    private static Texture2D SoftMistTexture(int size)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "AlpineMist" };
        var px = new Color32[size * size];
        float half = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float u = (x - half) / half, v = (y - half) / half;
                float r2 = u * u + v * v * 1.4f;
                float puff = Mathf.Exp(-3.4f * r2) * Mathf.Clamp01((1f - Mathf.Sqrt(u * u + v * v)) * 2.2f);
                px[y * size + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(puff) * 255f));
            }
        }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        return tex;
    }

    // Pure white crisp 4-point diamond-dust ice glint (alpha only).
    private static Texture2D IceGlintTexture(int size)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "IceGlint" };
        var px = new Color32[size * size];
        float half = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float u = Mathf.Abs((x - half) / half), v = Mathf.Abs((y - half) / half);
                float r = Mathf.Sqrt(u * u + v * v);
                float cross = Mathf.Exp(-18f * u) * Mathf.Exp(-3.2f * v) + Mathf.Exp(-18f * v) * Mathf.Exp(-3.2f * u);
                float core = Mathf.Exp(-12f * r * r);
                float alpha = Mathf.Clamp01((core + cross * 0.65f) * Mathf.Clamp01((1f - r) * 3f));
                px[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
            }
        }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        return tex;
    }

    public void Tick(float travel)
    {
        snowRoad.SetFloat("_Travel", travel);
        iceShafts.SetFloat("_Travel", travel);
    }

    public void Dispose()
    {
        Object.Destroy(snowRoad);
        Object.Destroy(iceShafts);
        Object.Destroy(floor);
        Object.Destroy(beams);
        Object.Destroy(flakeMat);
        Object.Destroy(flakeTex);
        Object.Destroy(mistMat);
        Object.Destroy(mistTex);
        Object.Destroy(glintMat);
        Object.Destroy(glintTex);
    }
}
