using System.Collections.Generic;
using UnityEngine;

public enum TrailStyle { Auto, TwinLines, EnergyRibbon, SpeedStreaks, Helix, Echo, Starlight, Signature }

/// <summary>
/// The light trail behind the player: one small mesh rebuilt every frame from where the player was a moment ago.
/// Styles can be compared live: press Play and change "Trail Style" on Manager > Game Juice.
/// </summary>
public partial class PlayerTrail
{
    private const int Segments = 36, History = 64;
    private const float LineU0 = 0.02f, LineU1 = 0.48f, StreakU0 = 0.52f, StreakU1 = 0.98f; // halves of the texture

    private readonly Mesh mesh;
    private readonly GameObject go;
    private readonly List<Vector3> verts = new List<Vector3>(1024);
    private readonly List<Color> colors = new List<Color>(1024);
    private readonly List<Vector2> uvs = new List<Vector2>(1024);
    private readonly List<int> tris = new List<int>(3072);

    private readonly float[] pastX = new float[History], pastTime = new float[History];
    private int head = -1, count;
    private float flow;

    // Values for the frame being built
    private Vector3 origin;
    private float length, life, alpha;
    private Color tint;
    private bool rush;

    /// <summary>True on pale themes, where a white core would vanish.</summary>
    public bool pale;

    public PlayerTrail(Transform root, Material material, int sortingOrder)
    {
        material.mainTexture = BuildTexture();
        mesh = new Mesh { name = "PlayerTrail" };
        mesh.MarkDynamic();
        go = new GameObject("PlayerTrail");
        go.transform.SetParent(root, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = material;
        mr.sortingOrder = sortingOrder;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
    }

    public void Hide() { count = 0; if (go.activeSelf) go.SetActive(false); }

    public void Draw(TrailStyle style, World world, Vector3 position, int shape, Color color, float strength, float speed01, bool rushing)
    {
        if (!go.activeSelf) go.SetActive(true);

        head = (head + 1) % History;
        pastX[head] = position.x;
        pastTime[head] = Time.time;
        count = Mathf.Min(count + 1, History);

        origin = position;
        rush = rushing;
        tint = color;
        flow += Time.deltaTime * Mathf.Lerp(2.5f, 5f, speed01);
        RenderTrail(style, world, shape, strength, speed01);
    }

    private void RenderTrail(TrailStyle style, World world, int shape, float strength, float speed01)
    {
        alpha = strength;
        length = Mathf.Lerp(5f, 6.5f, speed01) + (rush ? 1.5f : 0f);
        if (style != TrailStyle.Signature && style != TrailStyle.Starlight)
        {
            length *= 0.68f;
            alpha *= pale ? 0.94f : 0.71f;
        }
        life = Mathf.Lerp(0.34f, 0.24f, speed01);

        verts.Clear(); colors.Clear(); uvs.Clear(); tris.Clear();
        switch (style)
        {
            case TrailStyle.Signature: Signature(world, speed01); break;
            case TrailStyle.EnergyRibbon: EnergyRibbon(); break;
            case TrailStyle.SpeedStreaks: SpeedStreaks(); break;
            case TrailStyle.Helix: Helix(); break;
            case TrailStyle.Echo: Echo(shape); break;
            case TrailStyle.Starlight: Starlight(); break;
            default: TwinLines(); break;
        }
        // Keep existing vertex layout allocated and use tight O(1) bounds instead of rescanning every vertex each frame.
        mesh.Clear(true);
        mesh.SetVertices(verts);
        mesh.SetColors(colors);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.bounds = new Bounds(origin, new Vector3(4f, 4f, 18f));
    }

    // ---------- Styles ----------

    private void Starlight()
    {
        length *= 0.65f;
        life *= 0.72f;
        Color ice = new Color(0.8f, 0.86f, 1f);
        const int stride = 10; // center wash, two soft edges and two thin cores
        for (int i = 0; i <= Segments; i++)
        {
            float k = i / (float)Segments;
            Vector3 center = Point(k, 0f, -0.76f);
            float width = 0.42f * (1f - k * k);
            float fade = Start(k) * (1f - k) * alpha;
            Color c = TintAt(k, 1f).linear;
            for (int j = 0; j < stride; j++)
            {
                float side = (j & 1) == 0 ? -1f : 1f;
                int band = j / 2;
                bool core = band >= 3;
                float w = core ? 0.055f : 0.205f;
                float x = band == 0 ? side * width : (band % 2 == 1 ? -width : width) + w * side * (1f - k);
                Color col = core && !rush ? Color.Lerp(ice, c, k) : c;
                col.a = fade * (band == 0 ? 0.29f : core ? 0.94f : 0.58f);
                verts.Add(center + Vector3.right * x);
                colors.Add(col);
                uvs.Add(new Vector2(side < 0 ? LineU0 : LineU1, 0f));
                if (i == 0 || side < 0) continue;
                int b = verts.Count - 2;
                tris.Add(b - stride); tris.Add(b + 1 - stride); tris.Add(b);
                tris.Add(b + 1 - stride); tris.Add(b + 1); tris.Add(b);
            }
        }

        for (int i = 0; i < 8; i++)
        {
            float k = Mathf.Repeat(i * 0.618f + flow * 0.8f, 1f);
            float spread = Mathf.Sin(i * 4.1f) * (0.45f + k * 0.21f);
            Vector3 p = Point(k, spread, -0.64f + 0.13f * Mathf.Sin(i * 2.3f));
            float size = (0.026f + 0.041f * Mathf.Repeat(i * 0.39f, 1f)) * Start(k);
            Color star = i % 2 == 0 ? new Color(0.89f, 0.62f, 1f) : ice;
            star.a = alpha * (1f - k) * Start(k);
            int start = verts.Count;
            verts.Add(p); colors.Add(star); uvs.Add(new Vector2(0.25f, 0f));
            for (int ray = 0; ray < 8; ray++)
            {
                float a = ray * Mathf.PI * 0.25f;
                float r = ray % 2 == 0 ? size : size * 0.29f;
                verts.Add(p + new Vector3(Mathf.Cos(a) * 0.77f, Mathf.Sin(a), 0f) * r);
                colors.Add(star); uvs.Add(new Vector2(ray % 2 == 0 ? LineU0 : 0.18f, 0f));
                tris.Add(start); tris.Add(start + 1 + ray); tris.Add(start + 1 + (ray + 1) % 8);
            }
        }
    }

    // Light-cycle: two neon lines with a faint sheet of light between them
    private void TwinLines()
    {
        Ribbon(k => 0f, -0.62f, k => Mathf.Lerp(0.56f, 0.14f, k), 0.14f, 1f, true);
        for (int s = -1; s <= 1; s += 2) { int side = s; Neon(k => side * Mathf.Lerp(0.56f, 0.14f, k), -0.55f, 0.073f, 1f, 1f); }
    }

    // One wide band of flowing energy that narrows to a point
    private void EnergyRibbon()
    {
        Ribbon(k => 0f, -0.6f, k => Mathf.Lerp(0.72f, 0.12f, k * k), 0.42f, 1f, true);
        for (int s = -1; s <= 1; s += 2) { int side = s; Neon(k => side * Mathf.Lerp(0.72f, 0.1f, k * k), -0.58f, 0.055f, 0.9f, 1f); }
    }

    // Thin parallel lines of different lengths, like a speed blur
    private void SpeedStreaks()
    {
        for (int i = 0; i < 5; i++)
        {
            float x = (i - 2) * 0.245f;
            float h = Mathf.Repeat(i * 0.618f + 0.2f, 1f);
            float len = Mathf.Lerp(0.45f, 1f, h) * (0.85f + 0.15f * Mathf.Sin(flow * 5f + i * 2.1f));
            Neon(k => x * Mathf.Lerp(1f, 0.45f, k), -0.46f - 0.21f * h, Mathf.Lerp(0.055f, 0.09f, h), 1f, len);
        }
    }

    // Two strands winding around each other
    private void Helix()
    {
        for (int s = 0; s < 2; s++)
        {
            float phase = s * Mathf.PI;
            Neon(k => Mathf.Sin(k * 11f - flow * 2.2f + phase) * Mathf.Lerp(0.2f, 0.62f, Mathf.Min(1f, k * 3f)) * (1f - k * 0.45f), -0.5f, 0.085f, 1f, 1f);
        }
        Neon(k => 0f, -0.5f, 0.04f, 0.5f, 0.8f);
    }

    // Fading outlines of the player's current shape
    private void Echo(int shape)
    {
        int corners = shape == 0 ? 5 : shape == 1 ? 4 : 3;
        const int echoes = 4;
        for (int e = 0; e < echoes; e++)
        {
            float k = (e + Mathf.Repeat(flow * 0.8f, 1f)) / echoes;
            float fade = (1f - k) * Mathf.Clamp01(k * 3.5f);
            Vector3 c = Point(k, 0f, -0.15f * k);
            float radius = Mathf.Lerp(0.9f, 0.35f, k);
            Color col = TintAt(k, fade);
            for (int i = 0; i < corners; i++)
                Segment(c + Corner(i, corners, radius), c + Corner(i + 1, corners, radius), 0.075f, col);
        }
        Neon(k => 0f, -0.6f, 0.07f, 0.8f, 0.9f);
    }

    private static Vector3 Corner(int i, int n, float r)
    {
        float a = Mathf.PI * 0.5f + i * 2f * Mathf.PI / n;
        return new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * r;
    }

    // ---------- Mesh helpers ----------

    /// <summary>k = 0 at the player, 1 at the end of the trail.</summary>
    private Vector3 Point(float k, float dx, float dy)
    {
        return new Vector3(XAt(k * life) + dx, origin.y + dy, origin.z - 0.35f - k * length);
    }

    private float XAt(float age)
    {
        float t = Time.time - age;
        for (int i = 0; i < count - 1; i++)
        {
            int a = (head - i + History) % History, b = (a - 1 + History) % History;
            if (pastTime[b] <= t)
                return Mathf.Lerp(pastX[b], pastX[a], Mathf.InverseLerp(pastTime[b], pastTime[a], t));
        }
        return pastX[(head - count + 1 + History) % History];
    }

    private Color TintAt(float k, float a)
    {
        Color c = rush ? Color.HSVToRGB(Mathf.Repeat(k * 0.8f - Time.time * 1.2f, 1f), 0.75f, 1f) : tint;
        c.a = Mathf.Clamp01(a) * alpha;
        return c;
    }

    // Fade in just behind the body instead of starting with a hard edge
    private static float Start(float k) { return Mathf.Clamp01(k * 7f); }

    /// <summary>A glowing line: soft coloured halo plus a thin white-hot core.</summary>
    private void Neon(System.Func<float, float> dx, float dy, float width, float strength, float len)
    {
        Strip(dx, dy, k => width * 2.6f, LineU0, LineU1, len, k => TintAt(k, strength * (pale ? 1.1f : 0.6f) * (1f - k) * (1f - k) * Start(k)));
        if (pale) width *= 1.35f;
        Strip(dx, dy + 0.01f, k => width * (1f - k * 0.5f), LineU0, LineU1, len, k =>
        {
            Color c = pale ? TintAt(k, 1f).linear * 0.71f : Color.Lerp(Color.white, TintAt(k, 1f), k * 1.6f);
            c.a = strength * (1f - k) * alpha * Start(k);
            return c;
        });
    }

    private void Ribbon(System.Func<float, float> dx, float dy, System.Func<float, float> halfWidth, float strength, float len, bool streaks)
    {
        Strip(dx, dy, halfWidth, streaks ? StreakU0 : LineU0, streaks ? StreakU1 : LineU1, len, k => TintAt(k, strength * (pale ? 1.7f : 1f) * (1f - k) * (1f - k * 0.5f) * Start(k)));
    }

    private void Strip(System.Func<float, float> dx, float dy, System.Func<float, float> halfWidth, float u0, float u1, float len, System.Func<float, Color> color)
    {
        int start = verts.Count;
        for (int i = 0; i <= Segments; i++)
        {
            float k = i / (float)Segments;
            Vector3 p = Point(k * len, dx(k), dy);
            float w = halfWidth(k);
            Color c = color(k);
            verts.Add(p + Vector3.left * w); verts.Add(p + Vector3.right * w);
            colors.Add(c); colors.Add(c);
            float v = k * len * 1.4f - flow;
            uvs.Add(new Vector2(u0, v)); uvs.Add(new Vector2(u1, v));
            if (i == 0) continue;
            int b = start + i * 2;
            tris.Add(b - 2); tris.Add(b - 1); tris.Add(b);
            tris.Add(b - 1); tris.Add(b + 1); tris.Add(b);
        }
    }

    private void Segment(Vector3 a, Vector3 b, float halfWidth, Color c)
    {
        int s = verts.Count;
        Vector3 n = Vector3.Cross((b - a).normalized, Vector3.forward) * halfWidth;
        verts.Add(a - n); verts.Add(a + n); verts.Add(b - n); verts.Add(b + n);
        for (int i = 0; i < 4; i++) { colors.Add(c); uvs.Add(new Vector2((i & 1) == 0 ? LineU0 : LineU1, 0f)); }
        tris.Add(s); tris.Add(s + 1); tris.Add(s + 2); tris.Add(s + 1); tris.Add(s + 3); tris.Add(s + 2);
    }

    /// <summary>Left half: soft line profile. Right half: tiling streaks for the energy ribbon.</summary>
    private static Texture2D BuildTexture()
    {
        const int size = 128, half = size / 2;
        var rng = new System.Random(11);
        var lane = new float[half]; var phase = new float[half];
        for (int x = 0; x < half; x++) { lane[x] = (float)rng.NextDouble(); phase[x] = (float)rng.NextDouble(); }

        var px = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float a;
                if (x < half)
                {
                    float r = Mathf.Abs((x + 0.5f) / half * 2f - 1f);
                    a = Mathf.Pow(1f - r, 1.6f);
                }
                else
                {
                    int i = x - half, cell = i / 4;
                    float edge = 1f - Mathf.Abs((i + 0.5f) / half * 2f - 1f);
                    float wave = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * ((y / (float)size) * (1 + (int)(lane[cell] * 3f)) + phase[cell]));
                    float across = 1f - Mathf.Abs((i % 4 + 0.5f) / 2f - 1f) * 0.6f;
                    a = Mathf.Clamp01(edge * 4f) * (0.18f + 0.82f * wave * wave * across);
                }
                px[y * size + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(a) * 255f));
            }
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat };
        tex.SetPixels32(px);
        tex.Apply(true, true);
        return tex;
    }
}
