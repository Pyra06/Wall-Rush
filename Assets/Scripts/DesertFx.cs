using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Theme (7) only: soft golden dune-sand curb drifts, slanted warm sunbeams, dense billowing sandy wind-haze clouds,
/// silky skimming sand-wind wisps and wind-driven golden sand grains. Textures and lifetime gradients stay pure white
/// so colours are tinted only once (never red/black in Linear space).
/// </summary>
public sealed class DesertFx
{
    private readonly Material sandRoad, sunShafts, hazeMat, wispMat, dustMat;
    private readonly Mesh floor, beams;
    private readonly Texture2D hazeTex, wispTex, dustTex;

    public DesertFx(Transform root)
    {
        Shader shader = Resources.Load<Shader>("WallRushDesert");

        sandRoad = new Material(shader) { name = "Desert road sand" };
        sandRoad.SetFloat("_Mode", 0f);
        sandRoad.SetFloat("_Strength", 0.62f);
        // Matched directly to the surrounding golden sand dunes (7_Layer_4: #f1b272 .. #f7be7e) — never dark/black, never white
        sandRoad.SetColor("_MidTint", ThemeFx.RGB(0xefb26d));
        sandRoad.SetColor("_Tint", ThemeFx.RGB(0xf8c987));
        sandRoad.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        sandRoad.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);

        sunShafts = new Material(shader) { name = "Desert sunbeams" };
        sunShafts.SetFloat("_Mode", 1f);
        sunShafts.SetFloat("_Strength", 0.15f);
        sunShafts.SetColor("_Tint", ThemeFx.RGB(0xffcf75));
        sunShafts.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        sunShafts.SetFloat("_DstBlend", (float)BlendMode.One);

        floor = new Mesh { name = "Desert sand floor" };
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
        GameJuice.NewMesh("Road sand drift", root, floor, sandRoad, 3);

        beams = SunBeams();
        GameJuice.NewMesh("Sunbeams", root, beams, sunShafts, 4);

        // Pure-white textures + pure-white lifetime fade -> tinted ONCE via startColor so Linear space never crushes G/B into red!
        hazeTex = SoftCloudTexture(96);
        hazeMat = new Material(Shader.Find("Sprites/Default")) { name = "Desert wind haze", mainTexture = hazeTex };
        WindHaze(root, "Desert sand breeze", new Vector3(-8f, 0.55f, -10f), new Vector3(36f, 3.6f, 74f), 33f, 1.8f, 3.6f, 0.185f);
        WindHaze(root, "Near sand breeze", new Vector3(-6f, 0.20f, -35f), new Vector3(16f, 2.5f, 22f), 12f, 1.3f, 2.6f, 0.16f);
        WindHaze(root, "High canyon sand veil", new Vector3(-9f, 3.3f, -4f), new Vector3(40f, 4.4f, 72f), 15f, 2.4f, 4.6f, 0.12f);

        wispTex = WindWispTexture(128, 32);
        wispMat = new Material(Shader.Find("Sprites/Default")) { name = "Desert wind wisps", mainTexture = wispTex };
        SandWisps(root, "Blowing sand streams", new Vector3(-9f, 0.85f, -12f), new Vector3(34f, 3.2f, 68f), 26f, 0.65f, 1.35f, 0.175f);
        SandWisps(root, "Near blowing sand", new Vector3(-6f, 0.35f, -36f), new Vector3(15f, 2.2f, 20f), 9f, 0.50f, 1.05f, 0.16f);

        dustTex = DustMoteTexture(64);
        dustMat = new Material(Shader.Find("Sprites/Default")) { name = "Sunlit sand motes", mainTexture = dustTex };
        SandMotes(root, "Sunlit sand motes", new Vector3(-4f, 2.0f, -8f), new Vector3(40f, 7.5f, 78f), 59f, 0.06f, 0.17f, 4.2f);
        SandMotes(root, "Near sand motes", new Vector3(-3f, 1.0f, -36f), new Vector3(14f, 4.2f, 20f), 18f, 0.06f, 0.18f, 3.0f);
    }

    private static Mesh SunBeams()
    {
        var verts = new List<Vector3>();
        var uv = new List<Vector2>();
        var seeds = new List<Vector4>();
        var tris = new List<int>();
        float[] xs = { -6.8f, 7.6f, -11.2f, 10.6f, -8.4f, 13.2f, -14.2f };
        for (int i = 0; i < xs.Length; i++)
        {
            float x = xs[i], lean = -3.2f, bottom = 1.6f + 0.45f * (i % 3), top = 0.65f;
            int b = verts.Count;
            verts.Add(new Vector3(x + lean - top, 18.5f, 0f));
            verts.Add(new Vector3(x + lean + top, 18.5f, 0f));
            verts.Add(new Vector3(x + bottom, -1f, 0f));
            verts.Add(new Vector3(x - bottom, -1f, 0f));
            uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(1, 0)); uv.Add(new Vector2(1, 1)); uv.Add(new Vector2(0, 1));
            var seed = new Vector4(i * 13.7f, i * 2.1f, 0, 0);
            for (int k = 0; k < 4; k++) seeds.Add(seed);
            tris.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3 });
        }
        var mesh = new Mesh { name = "Desert sunbeams" };
        mesh.SetVertices(verts);
        mesh.SetUVs(0, uv);
        mesh.SetUVs(1, seeds);
        mesh.SetTriangles(tris, 0);
        mesh.bounds = new Bounds(new Vector3(0f, 8f, 0f), new Vector3(60f, 40f, 300f));
        return mesh;
    }

    // Soft, wide, billowy golden sand-dust veil drifting briskly with the desert wind (never sharp lines!)
    private void WindHaze(Transform root, string name, Vector3 center, Vector3 box, float rate, float sizeMin, float sizeMax, float alpha)
    {
        ParticleSystem ps = GameJuice.NewParticles(name, root, hazeMat, 6, 420, 3.0f, 0f, 1f);
        ps.transform.position = center;
        var main = ps.main;
        main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
        main.startSpeed = 0f;
        Color sand = ThemeFx.RGB(0xd6a166); // warm dusty brownish-tan desert sand (not stark white, never red)
        sand.a = alpha;
        main.startColor = sand;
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
        vel.x = new ParticleSystem.MinMaxCurve(5.2f, 9.6f);
        vel.y = new ParticleSystem.MinMaxCurve(-0.15f, 0.40f);
        vel.z = new ParticleSystem.MinMaxCurve(-3.6f, -1.0f);

        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.55f;
        noise.frequency = 0.38f;

        var fade = ps.colorOverLifetime;
        fade.enabled = true;
        var g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.22f), new GradientAlphaKey(1f, 0.74f), new GradientAlphaKey(0f, 1f) }
        );
        fade.color = g;

        var pr = ps.GetComponent<ParticleSystemRenderer>();
        pr.renderMode = ParticleSystemRenderMode.Stretch;
        pr.velocityScale = 0.055f;
        pr.lengthScale = 1.85f;
        ps.Play();
    }

    // Feathered, silky streams of fine blown sand skimming swiftly across the desert floor and road
    private void SandWisps(Transform root, string name, Vector3 center, Vector3 box, float rate, float sizeMin, float sizeMax, float alpha)
    {
        ParticleSystem ps = GameJuice.NewParticles(name, root, wispMat, 6, 320, 2.1f, 0f, 1f);
        ps.transform.position = center;
        var main = ps.main;
        main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
        main.startSpeed = 0f;
        Color wisp = ThemeFx.RGB(0xdcab70); // warm tan/off-whitish blown sand dust (less white, never red)
        wisp.a = alpha;
        main.startColor = wisp;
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
        vel.x = new ParticleSystem.MinMaxCurve(7.8f, 13.8f);
        vel.y = new ParticleSystem.MinMaxCurve(-0.20f, 0.55f);
        vel.z = new ParticleSystem.MinMaxCurve(-4.6f, -1.4f);

        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.70f;
        noise.frequency = 0.55f;

        var fade = ps.colorOverLifetime;
        fade.enabled = true;
        var g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.20f), new GradientAlphaKey(1f, 0.72f), new GradientAlphaKey(0f, 1f) }
        );
        fade.color = g;

        var pr = ps.GetComponent<ParticleSystemRenderer>();
        pr.renderMode = ParticleSystemRenderMode.Stretch;
        pr.velocityScale = 0.075f;
        pr.lengthScale = 2.15f;
        ps.Play();
    }

    private void SandMotes(Transform root, string name, Vector3 center, Vector3 box, float rate, float sizeMin, float sizeMax, float life)
    {
        ParticleSystem ps = GameJuice.NewParticles(name, root, dustMat, 6, 700, life, 0f, 0.14f);
        ps.transform.position = center;
        var main = ps.main;
        main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
        main.startSpeed = 0f;
        Color mote = ThemeFx.RGB(0xe6b980); // warm sandy tan-ochre grain (off-whitish sand, not pure white)
        mote.a = 0.52f;
        main.startColor = mote;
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
        vel.x = new ParticleSystem.MinMaxCurve(4.4f, 8.8f);
        vel.y = new ParticleSystem.MinMaxCurve(-0.22f, 0.55f);
        vel.z = new ParticleSystem.MinMaxCurve(-3.2f, -0.8f);

        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.65f;
        noise.frequency = 0.55f;

        var fade = ps.colorOverLifetime;
        fade.enabled = true;
        var g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.18f), new GradientAlphaKey(1f, 0.78f), new GradientAlphaKey(0f, 1f) }
        );
        fade.color = g;
        ps.Play();
    }

    // Pure white ultra-soft gaussian cloud puff (alpha only).
    private static Texture2D SoftCloudTexture(int size)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "SandCloud" };
        var px = new Color32[size * size];
        float half = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float u = (x - half) / half, v = (y - half) / half;
                float r2 = u * u + v * v * 1.35f;
                float puff = Mathf.Exp(-3.2f * r2) * Mathf.Clamp01((1f - Mathf.Sqrt(u * u + v * v)) * 2.2f);
                px[y * size + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(puff) * 255f));
            }
        }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        return tex;
    }

    // Pure white soft feathered wind-stream cloud ribbon (wide soft mist, never a sharp line).
    private static Texture2D WindWispTexture(int width, int height)
    {
        var tex = new Texture2D(width, height, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "SandWisp" };
        var px = new Color32[width * height];
        float hw = (width - 1) * 0.5f, hh = (height - 1) * 0.5f;
        for (int y = 0; y < height; y++)
        {
            float v = (y - hh) / hh;
            for (int x = 0; x < width; x++)
            {
                float u = (x - hw) / hw;
                float bend = v - 0.14f * Mathf.Sin(u * Mathf.PI);
                float across = Mathf.Exp(-3.6f * bend * bend) * Mathf.Clamp01(1f - Mathf.Abs(v));
                float along = Mathf.Exp(-2.4f * u * u) * Mathf.Clamp01((1f - Mathf.Abs(u)) * 2.4f);
                float grain = 0.88f + 0.12f * Mathf.Sin(u * 11f + v * 5f);
                float a = Mathf.Clamp01(across * along * grain);
                px[y * width + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        return tex;
    }

    // Pure white soft sunlit sand speck (alpha only).
    private static Texture2D DustMoteTexture(int size)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "SandMote" };
        var px = new Color32[size * size];
        float half = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float u = (x - half) / half, v = (y - half) / half, r = Mathf.Sqrt(u * u + v * v);
                float a = Mathf.Clamp01(Mathf.Exp(-12f * r * r) + Mathf.Exp(-3.2f * r * r) * 0.35f * Mathf.Clamp01((1f - r) * 4f));
                px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        return tex;
    }

    public void Tick(float travel)
    {
        sandRoad.SetFloat("_Travel", travel);
        sunShafts.SetFloat("_Travel", travel);
    }

    public void Dispose()
    {
        Object.Destroy(sandRoad);
        Object.Destroy(sunShafts);
        Object.Destroy(floor);
        Object.Destroy(beams);
        Object.Destroy(hazeMat);
        Object.Destroy(hazeTex);
        Object.Destroy(wispMat);
        Object.Destroy(wispTex);
        Object.Destroy(dustMat);
        Object.Destroy(dustTex);
    }
}
