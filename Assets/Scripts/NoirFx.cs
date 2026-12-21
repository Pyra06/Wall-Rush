using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Theme (9) Film Noir Gothic Horror V6 — Pure Black-and-White Cinema Atmosphere:
///   1) Sleek Rain-Slick Film-Noir Wet Asphalt Surface (`Mode 0`, bends 1:1 with BankDrop(z) over the original
///      dark obsidian track &amp; crisp lane dashes — ZERO brick rectangles, ZERO horizontal bars, ZERO muddy smears!).
///   2) Dramatic Distant Storm Sky Lightning (`Mode 5`, sortingOrder -8 behind Moon &amp; storm clouds).
///   3) Extra-Wide Seamless Full-Sky Procedural Gothic Storm Clouds (`Mode 9`, sortingOrder -5 in front of Moon,
///      behind Manor — ZERO tight-sprite invisible box clipping!).
///   4) Ground-Safe Film-Noir Ambience: delicate slanted silver midnight rain streaks fading strictly above ground
///      level + subtle drifting outer graveyard mist puffs (graceful 3D gliding Noir bats live in LivingVista.Flock!).
/// </summary>
public sealed class NoirFx
{
    private static readonly int TravelId = Shader.PropertyToID("_Travel");
    private static readonly int BeatId   = Shader.PropertyToID("_Beat");

    private readonly Material roadMat, stormMat, cloudMat, rainMat, mistCloudMat;
    private readonly Mesh roadMesh, stormMesh, cloudMesh;
    private readonly Texture2D rainTex, mistTex;

    public NoirFx(Transform root)
    {
        Shader noirShader = Resources.Load<Shader>("WallRushNoir");
        Shader fxShader = Resources.Load<Shader>("WallRushFx");

        // 1) Sleek Rain-Slick Noir Wet Asphalt Sheen & Tiny Micro-Raindrop Ripples (NO brick grid!)
        roadMat = new Material(noirShader) { name = "Noir wet obsidian road sheen" };
        roadMat.SetFloat("_Mode", 0f);
        roadMat.SetFloat("_Strength", 0.90f);
        roadMat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        roadMat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);

        roadMesh = BuildCurvedRoadMesh(-56f, 22f, 44);
        GameJuice.NewMesh("Noir wet road sheen", root, roadMesh, roadMat, 3);

        // 2) Dramatic Pure-White Film-Noir Distant Storm Sky Lightning strictly behind Moon (-7) & storm clouds (-5)!
        stormMat = new Material(noirShader) { name = "Noir distant storm lightning" };
        stormMat.SetFloat("_Mode", 5f);
        stormMat.SetFloat("_Strength", 0.90f);
        stormMat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        stormMat.SetFloat("_DstBlend", (float)BlendMode.One);

        stormMesh = BuildSkyQuad("Noir storm lightning canvas", 960f, 15f, 440f, 926f);
        GameJuice.NewMesh("Noir storm lightning", root, stormMesh, stormMat, -8);

        // 3) Seamless Full-Sky Procedural Gothic Storm Clouds gliding continuously across the Full Moon & sky!
        cloudMat = new Material(noirShader) { name = "Noir seamless storm clouds" };
        cloudMat.SetFloat("_Mode", 9f);
        cloudMat.SetFloat("_Strength", 0.90f);
        cloudMat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        cloudMat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);

        cloudMesh = BuildSkyQuad("Noir seamless storm clouds canvas", 960f, 55f, 460f, 916f);
        GameJuice.NewMesh("Noir seamless storm clouds", root, cloudMesh, cloudMat, -5);

        // 4) Ground-Safe Cinematic Film-Noir Storm Ambience:
        //    (a) Fine delicate slanted midnight rain streaks fading smoothly ABOVE the ground plane
        //    (b) Soft rolling low graveyard mist puffs strictly on the dark outer cemetery flanks
        rainTex = FineRainStreakTexture(16, 96);
        rainMat = new Material(fxShader) { name = "Noir fine cinema rain", mainTexture = rainTex };
        rainMat.SetColor("_Color", Color.white);
        rainMat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);

        mistTex = SoftMistCloudTexture(96);
        mistCloudMat = new Material(fxShader) { name = "Noir drifting graveyard mist", mainTexture = mistTex };
        mistCloudMat.SetColor("_Color", Color.white);
        mistCloudMat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);

        NoirRain(root, "Noir far rain",  new Vector3(0f, 15.5f,  10f), new Vector3(32f, 5f, 38f), 125f, 0.85f, 1.35f, 0.28f, 7);
        NoirRain(root, "Noir mid rain",  new Vector3(0f, 13.0f, -14f), new Vector3(22f, 4f, 34f), 135f, 0.70f, 1.15f, 0.34f, 8);
        NoirRain(root, "Noir near rain", new Vector3(0f, 10.5f, -34f), new Vector3(13f, 3f, 14f),  52f, 0.58f, 0.95f, 0.26f, 9);

        RollingGraveyardMist(root, "Noir mist left",  new Vector3(-9.5f, 1.85f, -12f), new Vector3(8.0f, 1.2f, 56f), 7.5f, 4.4f, 7.2f, 0.11f, 5);
        RollingGraveyardMist(root, "Noir mist right", new Vector3( 9.5f, 1.85f, -12f), new Vector3(8.0f, 1.2f, 56f), 7.5f, 4.4f, 7.2f, 0.11f, 5);
    }

    private static Mesh BuildCurvedRoadMesh(float zStart, float zEnd, int segs)
    {
        var verts = new List<Vector3>((segs + 1) * 2);
        var uvs = new List<Vector2>((segs + 1) * 2);
        var tris = new List<int>(segs * 6);
        for (int i = 0; i <= segs; i++)
        {
            float t = i / (float)segs;
            float z = Mathf.Lerp(zStart, zEnd, t);
            verts.Add(new Vector3(-3.16f, -0.974f, z));
            verts.Add(new Vector3( 3.16f, -0.974f, z));
            uvs.Add(new Vector2(0f, t));
            uvs.Add(new Vector2(1f, t));
            if (i > 0)
            {
                int b = i * 2;
                tris.Add(b - 2); tris.Add(b);     tris.Add(b + 1);
                tris.Add(b - 2); tris.Add(b + 1); tris.Add(b - 1);
            }
        }
        var mesh = new Mesh { name = "Noir curved road sheen" };
        mesh.SetVertices(verts);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.bounds = new Bounds(new Vector3(0f, -1f, -16f), new Vector3(8f, 16f, 90f));
        return mesh;
    }

    private static Mesh BuildSkyQuad(string name, float halfW, float yBot, float yTop, float z)
    {
        var mesh = new Mesh { name = name };
        mesh.vertices = new[]
        {
            new Vector3(-halfW, yBot, z),
            new Vector3(-halfW, yTop, z),
            new Vector3( halfW, yTop, z),
            new Vector3( halfW, yBot, z),
        };
        mesh.uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right };
        mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
        mesh.RecalculateBounds();
        return mesh;
    }

    private void NoirRain(Transform root, string name, Vector3 pos, Vector3 box, float rate,
        float sMin, float sMax, float alpha, int sortingOrder)
    {
        ParticleSystem ps = GameJuice.NewParticles(name, root, rainMat, sortingOrder, 300, 0.90f, 0f, sMax);
        ps.transform.position = pos;
        var main = ps.main;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.48f, 0.72f);
        main.startSize = new ParticleSystem.MinMaxCurve(sMin, sMax);
        main.startRotation = -0.17f;
        main.startSpeed = 0f;
        main.startColor = new Color(0.92f, 0.92f, 0.94f, alpha);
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
        vel.x = new ParticleSystem.MinMaxCurve(-2.9f, -2.1f);
        vel.y = new ParticleSystem.MinMaxCurve(-16.5f, -12.5f);
        vel.z = new ParticleSystem.MinMaxCurve(-0.8f, 0.4f);

        var fade = ps.colorOverLifetime;
        fade.enabled = true;
        var g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.18f), new GradientAlphaKey(0.75f, 0.65f), new GradientAlphaKey(0f, 1f) }
        );
        fade.color = g;
        ps.Play();
    }

    private void RollingGraveyardMist(Transform root, string name, Vector3 pos, Vector3 box, float rate,
        float sMin, float sMax, float alpha, int sortingOrder)
    {
        ParticleSystem ps = GameJuice.NewParticles(name, root, mistCloudMat, sortingOrder, 52, 5.8f, 0f, sMax);
        ps.transform.position = pos;
        var main = ps.main;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.startLifetime = new ParticleSystem.MinMaxCurve(4.8f, 6.8f);
        main.startSize = new ParticleSystem.MinMaxCurve(sMin, sMax);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startSpeed = 0f;
        main.startColor = new Color(0.74f, 0.74f, 0.76f, alpha);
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
        vel.x = new ParticleSystem.MinMaxCurve(-0.85f, -0.25f);
        vel.y = new ParticleSystem.MinMaxCurve(0.08f, 0.24f);
        vel.z = new ParticleSystem.MinMaxCurve(-1.1f, -0.3f);

        var rot = ps.rotationOverLifetime;
        rot.enabled = true;
        rot.z = new ParticleSystem.MinMaxCurve(-0.15f, 0.15f);

        var fade = ps.colorOverLifetime;
        fade.enabled = true;
        var g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.30f), new GradientAlphaKey(0.80f, 0.68f), new GradientAlphaKey(0f, 1f) }
        );
        fade.color = g;
        ps.Play();
    }

    private static Texture2D FineRainStreakTexture(int w, int h)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "NoirFineRainStreak" };
        var px = new Color32[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float u = (x / (float)(w - 1)) * 2f - 1f;
                float v = y / (float)(h - 1);
                float line = Mathf.Exp(-u * u * 44.0f);
                float taper = Mathf.SmoothStep(0f, 0.24f, v) * (1f - Mathf.SmoothStep(0.50f, 1.0f, v));
                px[y * w + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(line * taper) * 255f));
            }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        return tex;
    }

    private static Texture2D SoftMistCloudTexture(int size)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "NoirMistCloud" };
        var px = new Color32[size * size];
        float half = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x - half) / half, v = (y - half) / half;
                float r2 = u * u * 0.90f + v * v * 1.45f;
                float soft = Mathf.Exp(-r2 * 3.1f) * Mathf.Clamp01((1f - Mathf.Sqrt(u * u + v * v)) * 2.4f);
                float wisp = 0.80f + 0.20f * Mathf.Sin(u * 4.5f + v * 3.1f) * Mathf.Cos(v * 5.2f - u * 2.7f);
                px[y * size + x] = new Color32(236, 236, 238, (byte)(Mathf.Clamp01(soft * wisp) * 255f));
            }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        return tex;
    }

    public void Tick(float travel, float beat = 0f)
    {
        roadMat.SetFloat(TravelId, travel);
        stormMat.SetFloat(BeatId, beat);
        cloudMat.SetFloat(BeatId, beat);
    }

    public void Dispose()
    {
        Object.Destroy(roadMat);
        Object.Destroy(roadMesh);
        Object.Destroy(stormMat);
        Object.Destroy(stormMesh);
        Object.Destroy(cloudMat);
        Object.Destroy(cloudMesh);
        Object.Destroy(rainMat);
        Object.Destroy(rainTex);
        Object.Destroy(mistCloudMat);
        Object.Destroy(mistTex);
    }
}
