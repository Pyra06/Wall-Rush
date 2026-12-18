using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Theme (6) only: caustic light rippling over the road and seabed, and slanted light shafts from the surface.
/// Both scroll with the route (MoonlitCauseway travel) and fade with distance. Created and ticked by MoonlitCauseway.
/// </summary>
public class UnderwaterFx
{
    private readonly Material caustics, shafts;
    private readonly Mesh floor, beams;
    private readonly Material bubbleMat;
    private readonly Texture2D bubbleTex;

    public UnderwaterFx(Transform root)
    {
        Shader shader = Resources.Load<Shader>("WallRushUnderwater");
        caustics = new Material(shader) { name = "Caustics" };
        caustics.SetFloat("_Mode", 0f);
        caustics.SetFloat("_Strength", 0.22f);
        shafts = new Material(shader) { name = "Light shafts" };
        shafts.SetFloat("_Mode", 1f);
        shafts.SetFloat("_Strength", 0.26f);
        shafts.SetColor("_Tint", new Color(0.7f, 1f, 0.96f));

        floor = new Mesh { name = "Caustic floor" };
        floor.vertices = new[] { new Vector3(-3.3f, -0.975f, -60f), new Vector3(-3.3f, -0.975f, 110f), new Vector3(3.3f, -0.975f, 110f), new Vector3(3.3f, -0.975f, -60f) }; // the road; the ground shader lights the rest
        floor.uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right };
        floor.triangles = new[] { 0, 1, 2, 0, 2, 3 };
        floor.RecalculateBounds();
        GameJuice.NewMesh("Caustics", root, floor, caustics, 3); // after the road sprite (order 2)

        beams = Beams();
        GameJuice.NewMesh("Light shafts", root, beams, shafts, 4);

        // Bubbles rising across the whole view, from the lanes out to the far sides; a few big ones pass close to the camera.
        bubbleTex = BubbleTexture(64);
        bubbleMat = new Material(Shader.Find("Sprites/Default")) { name = "Bubbles", mainTexture = bubbleTex };
        Bubbles(root, "Bubbles", new Vector3(0f, 2f, 5f), new Vector3(46f, 10f, 90f), 24f, 0.07f, 0.28f, 0.7f, 1.8f, 7f);
        Bubbles(root, "Near bubbles", new Vector3(0f, 1f, -37f), new Vector3(12f, 5f, 16f), 4f, 0.1f, 0.3f, 0.9f, 2.2f, 4.5f);
    }

    // Seven shafts outside the lanes: wide at the seabed, narrow at the surface, leaning the same way.
    private static Mesh Beams()
    {
        var verts = new List<Vector3>();
        var uv = new List<Vector2>();
        var seeds = new List<Vector4>();
        var tris = new List<int>();
        float[] xs = { -6.5f, 7.5f, -11f, 10.5f, -8f, 13f, -14f };
        for (int i = 0; i < xs.Length; i++)
        {
            float x = xs[i], lean = 2.6f, bottom = 1.5f + 0.4f * (i % 3), top = 0.55f;
            int b = verts.Count;
            verts.Add(new Vector3(x + lean - top, 19f, 0f));
            verts.Add(new Vector3(x + lean + top, 19f, 0f));
            verts.Add(new Vector3(x + bottom, -1f, 0f));
            verts.Add(new Vector3(x - bottom, -1f, 0f));
            uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(1, 0)); uv.Add(new Vector2(1, 1)); uv.Add(new Vector2(0, 1));
            var seed = new Vector4(i * 13.7f, i * 1.9f, 0, 0);
            for (int k = 0; k < 4; k++) seeds.Add(seed);
            tris.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3 });
        }
        var mesh = new Mesh { name = "Light shafts" };
        mesh.SetVertices(verts);
        mesh.SetUVs(0, uv);
        mesh.SetUVs(1, seeds);
        mesh.SetTriangles(tris, 0);
        mesh.bounds = new Bounds(new Vector3(0f, 8f, 0f), new Vector3(60f, 40f, 300f)); // the shader moves them along z
        return mesh;
    }

    private void Bubbles(Transform root, string name, Vector3 center, Vector3 box, float rate, float sizeMin, float sizeMax, float riseMin, float riseMax, float life)
    {
        ParticleSystem ps = GameJuice.NewParticles(name, root, bubbleMat, 6, 900, life, 0f, 0.2f);
        ps.transform.position = center;
        var main = ps.main;
        main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
        main.startSpeed = 0f;
        main.startColor = new Color(0.85f, 1f, 1f, 0.75f);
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
        vel.x = new ParticleSystem.MinMaxCurve(-0.15f, 0.15f);
        vel.y = new ParticleSystem.MinMaxCurve(riseMin, riseMax);
        vel.z = new ParticleSystem.MinMaxCurve(-0.3f, 0f);
        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.35f;
        noise.frequency = 0.6f;
        var fade = ps.colorOverLifetime;
        fade.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(1f, 0.8f), new GradientAlphaKey(0f, 1f) });
        fade.color = g;
        ps.Play();
    }

    // A bubble: thin bright rim, faint body, a highlight at the upper left.
    private static Texture2D BubbleTexture(int size)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Bubble" };
        var px = new Color32[size * size];
        float half = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x - half) / half, v = (y - half) / half, r = Mathf.Sqrt(u * u + v * v);
                float rim = Mathf.Clamp01(1f - Mathf.Abs(r - 0.86f) / 0.12f);
                float body = r < 0.9f ? 0.12f + 0.18f * r * r : 0f;
                float hl = Mathf.Clamp01(1f - new Vector2(u + 0.36f, v - 0.38f).magnitude / 0.2f);
                float a = Mathf.Clamp01(rim * 0.9f + body + hl * hl * 1.2f) * Mathf.Clamp01((1f - r) * 12f);
                px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        return tex;
    }

    public void Tick(float travel)
    {
        caustics.SetFloat("_Travel", travel);
        shafts.SetFloat("_Travel", travel);
    }

    public void Dispose()
    {
        Object.Destroy(caustics);
        Object.Destroy(shafts);
        Object.Destroy(floor);
        Object.Destroy(beams);
        Object.Destroy(bubbleMat);
        Object.Destroy(bubbleTex);
    }
}
