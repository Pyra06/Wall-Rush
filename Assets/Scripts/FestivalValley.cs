using UnityEngine;

/// <summary>Permanent 3D landmarks at different camera distances, with an atmospheric night sky.</summary>
public sealed class FestivalValley
{
    private static readonly int Seconds = Shader.PropertyToID("_Seconds");
    private static readonly Color Slate = new Color32(46, 32, 76, 255);
    private static readonly Color Roof = new Color32(24, 15, 52, 255);
    private static readonly Color Trim = new Color32(136, 132, 203, 255);
    private static readonly Color Candle = new Color32(255, 184, 94, 255);
    private readonly Material sky, stone, moving, glow, distantStone;
    private readonly Mesh dome, ridges, citadel, lantern, bloom, firs, viaduct;
    private readonly Transform nearForest, farBridge;
    private readonly Transform[] lamps;
    private readonly Vector4[] anchors =
    {
        new(-9.5f, 10.2f, -13f, 0.55f), new(13.3f, 11.5f, 7f, 0.65f),
        new(-11.8f, 18.1f, 20f, 0.45f), new(4.8f, 8.2f, 47f, 0.4f)
    };
    private float clock, advance;

    public FestivalValley(Transform parent, Texture dot)
    {
        sky = new Material(Resources.Load<Shader>("WallRushNight")) { mainTexture = Resources.Load<Texture2D>("SideNoise") };
        stone = new Material(Resources.Load<Shader>("WallRushValley"));
        moving = new Material(stone);
        moving.SetFloat("_Rolling", 1f);
        var distant = new GameObject("Citadel heights").transform;
        distant.SetParent(parent, false);
        distant.localScale = Vector3.one * 3.15f;
        distant.localPosition = new Vector3(0, 4.36f, -50.5f) * (1f - 3.15f);
        distantStone = new Material(stone);
        distantStone.SetFloat("_DepthScale", 3.15f);
        glow = new Material(Resources.Load<Shader>("WallRushFx")) { mainTexture = dot, color = new Color(1f, 0.51f, 0.2f, 0.47f) };
        dome = GameJuice.QuadMesh(Vector3.right * 630f, Vector3.up * 370f);
        Transform night = GameJuice.NewMesh("Night sky", parent, dome, sky, 0).transform;
        night.localScale = Vector3.one * 2.82f;
        night.localPosition = new Vector3(0f, 4.36f - 47.36f * 2.82f, -50.5f + 357.5f * 2.82f);
        ridges = Ridges();
        GameJuice.NewMesh("Pine ridges", distant, ridges, distantStone, 0);
        firs = Forest();
        viaduct = Bridge();
        nearForest = WindingLayer("Travelling pine banks", firs, parent);
        farBridge = WindingLayer("Royal viaduct", viaduct, parent);
        citadel = Citadel();
        var bluff = GameJuice.NewMesh("Moonlit citadel", distant, citadel, distantStone, 0).transform;
        bluff.SetLocalPositionAndRotation(new Vector3(-21.8f, 5.25f, 79f), Quaternion.Euler(0, -17f, 0));

        var paper = new PropMesh();
        paper.Lathe(8, Candle, new Color32(162, 46, 26, 255), 1f,
            V(0.31f, -0.53f), V(0.44f, -0.1f), V(0.49f, 0.38f), V(0.39f, 0.57f), V(0, 0.59f));
        paper.Lathe(8, Slate, Slate, 0, V(0.31f, -0.57f), V(0.33f, -0.5f));
        paper.Lathe(8, Candle, Candle, 1f, V(0, -0.64f), V(0.29f, -0.56f), V(0.34f, -0.4f));
        lantern = paper.Build("Paper lantern");
        bloom = GameJuice.QuadMesh(Vector3.right * 2.4f, Vector3.up * 2.4f);
        void WindowLight(float x, float y, float z, float width)
        {
            Transform light = GameJuice.NewMesh("Window light", bluff, bloom, glow, 0).transform;
            light.localPosition = new(x, y, z);
            light.localScale = new Vector3(width, 0.81f, 1f);
        }
        WindowLight(-0.7f, 10.74f, -1.02f, 1.26f);
        WindowLight(3.16f, 8.71f, -0.91f, 0.79f);
        WindowLight(-4.16f, 6.91f, -0.66f, 0.74f);
        WindowLight(0.72f, 1.38f, -5.12f, 0.83f);
        lamps = new Transform[anchors.Length];
        for (int i = 0; i < lamps.Length; i++)
        {
            lamps[i] = GameJuice.NewMesh("Sky lantern", parent, lantern, stone, 0).transform;
            lamps[i].localScale = Vector3.one * anchors[i].w;
            GameJuice.NewMesh("Candlelight", lamps[i], bloom, glow, 0).transform.localPosition = new Vector3(0, -0.27f, -0.53f);
        }
        foreach (Mesh mesh in new[] { dome, ridges, firs, viaduct, citadel, lantern, bloom }) mesh.UploadMeshData(true);
    }

    public void Tick(float step)
    {
        clock += Time.deltaTime;
        advance = Mathf.Repeat(advance + step, 720f);
        sky.SetFloat(Seconds, clock);
        stone.SetFloat(Seconds, clock);
        distantStone.SetFloat(Seconds, clock);
        moving.SetFloat(Seconds, clock);
        // Equal-length shared sections, different speed ratios. The 720-unit phase contains
        // six forest periods and three viaduct periods, independent of the foreground loop.
        nearForest.localPosition = Vector3.back * (50f + Mathf.Repeat(advance * 0.5f, 60f));
        farBridge.localPosition = Vector3.back * (50f + Mathf.Repeat(advance * 0.25f, 60f));
        for (int i = 0; i < lamps.Length; i++)
        {
            Vector4 a = anchors[i];
            float phase = i * 2.39f + clock * (0.42f + i * 0.02f);
            Vector3 pos = new Vector3(a.x + 1.06f * Mathf.Cos(phase), a.y + 1.63f * Mathf.Sin(phase * 0.86f),
                a.z + 2.3f * Mathf.Cos(advance * (Mathf.PI / 180f) + i));
            lamps[i].SetPositionAndRotation(pos, Quaternion.Euler(5f, 0, 10f * Mathf.Sin(phase)));
        }
    }

    private static Vector2 V(float x, float y) => new Vector2(x, y);

    private Transform WindingLayer(string name, Mesh mesh, Transform parent)
    {
        Transform layer = new GameObject(name).transform;
        layer.SetParent(parent, false);
        for (int i = 0; i < 3; i++)
            GameJuice.NewMesh(name, layer, mesh, moving, 0).transform.localPosition = Vector3.forward * (60 * i);
        return layer;
    }

    private static Mesh Forest()
    {
        var m = PropMesh.Moonlit();
        Color rock = new Color32(37, 29, 77, 255);
        for (int d = -1; d <= 1; d += 2)
        {
            m.at = Matrix4x4.identity;
            Vector3 Crest(int i)
            {
                float phase = (i % 24) * Mathf.PI / 12f + d;
                return new(d * (14.37f + 0.46f * Mathf.Cos(phase)), 2f + 0.94f * Mathf.Sin(phase * 2f) + 0.42f * Mathf.Cos(phase * 3f), i * 2.5f);
            }
            for (int i = 0; i < 24; i++)
            {
                Vector3 a = Crest(i), b = Crest(i + 1);
                Vector3 foot = new(-d * 1.05f, -4f, 0f);
                m.Quad(a + foot, b + foot, b, a, rock, rock, 0);
                m.Quad(a, b, b + Vector3.right * (d * 1.9f), a + Vector3.right * (d * 1.9f), Slate, Slate, 0);
            }
            for (int i = 1; i < 24; i += 2)
            {
                if ((i + d) % 8 == 0) continue;
                Vector3 p = Crest(i);
                float h = 3.69f + 1.62f * Mathf.Sin(i * 2.72f + d);
                m.Move(p.x, p.y - 0.54f, p.z, 3f * Mathf.Sin(i), 0, h);
                m.Lathe(5, Roof, Roof, 0f, V(0.135f, 0), V(0.215f, 0.19f), V(0.091f, 0.43f),
                    V(0.164f, 0.4f), V(0.065f, 0.68f), V(0.104f, 0.61f), V(0, 1f));
            }
        }
        return m.Build("Rolling pine embankments");
    }

    private static Mesh Bridge()
    {
        var m = PropMesh.Moonlit();
        Color stone = new Color32(62, 52, 102, 255);
        for (int j = 0; j < 5; j++)
        {
            float z = 12f * j + 6f;
            m.Move(19, 5.42f, z).Box(new(2.8f, 0.73f, 11.99f), stone, stone, 0);
            m.Move(19, 6.15f, z).Box(new(3f, 0.18f, 11.99f), Trim, Trim, 0.14f);
            m.Move(19, -6, z - 6).Box(new(2.66f, 12, 2.3f), stone, stone, 0);
            m.Move(19, 6.29f, z - 6).Box(new(1.4f, 1.45f, 1.4f), Slate, Slate, 0);
            m.Lathe(4, Trim, Trim, 0, V(1.22f, 1.4f), V(0f, 2.6f));
            m.Move(18.21f, 6.54f, z - 6).Box(new(0.16f, 0.72f, 0.31f), Candle, Candle, 0.72f);
            m.at = Matrix4x4.identity;
            Vector3 Soffit(float u) => new(17.68f, 5.53f - 4.92f * Mathf.Pow(Mathf.Abs(u), 1.75f), z + 5f * u);
            for (int k = -6; k < 6; k++)
            {
                Vector3 p = Soffit(k / 6f), q = Soffit((k + 1) / 6f);
                m.Quad(p, q, new(q.x, 5.71f, q.z), new(p.x, 5.71f, p.z), stone, stone, 0);
                m.Quad(p, q, q + Vector3.right * 2.6f, p + Vector3.right * 2.6f, Roof, Roof, 0);
                m.Quad(p, q, q - Vector3.up * 0.14f, p - Vector3.up * 0.14f, Trim, Trim, 0);
            }
        }
        return m.Build("Stone viaduct");
    }

    private static Mesh Ridges()
    {
        var m = PropMesh.Moonlit();
        void Ridge(float z, float height, float interval, int seed, Color rock, float growth)
        {
            m.at = Matrix4x4.identity;
            var rng = new System.Random(seed);
            float Roll() => (float)rng.NextDouble();
            Vector3 Crest(float x)
            {
                float u = x / (z + 50);
                float edge = Mathf.SmoothStep(0, 1, Mathf.Abs(u - 0.05f) * 3.3f);
                float hump = 0.16f * Mathf.Sin(u * 22 + seed) + 0.064f * Mathf.Sin(45 * u - seed);
                float y = height * (0.14f + hump + 0.77f * edge);
                return new Vector3(x, y, z + interval * (Mathf.Cos(u * 19 + seed) + 0.4f * Mathf.Sin(u * 47)));
            }
            for (int i = -48; i < 48; i++)
            {
                Vector3 a = Crest(i * interval), b = Crest((i + 1) * interval);
                Vector3 foot = new(0, -height - 8f, -interval * 4);
                Color rim = Color.Lerp(rock, Trim, b.y < a.y ? 0.12f : 0.032f);
                m.Quad(a + foot, b + foot, b, a, rock, rim, 0);
            }
            if (growth <= 0f) return;
            for (int i = -23; i < 23; i++)
            {
                float x = (i + Roll()) * interval;
                if (Mathf.Abs(x) < (z + 50f) * 0.065f || Roll() < 0.31f) continue;
                int count = 1 + rng.Next(3);
                for (int k = 0; k < count; k++)
                {
                    Vector3 p = Crest(x + k * interval * 0.41f);
                    float h = growth * (0.44f + Roll() * 0.86f);
                    if (z < 79f && Mathf.Abs(p.x + 16f) < 6.5f) h *= 0.36f;
                    m.Move(p.x, p.y - h * 0.17f, p.z, Roll() * 6f - 3f, 0, h);
                    m.Lathe(5, rock, rock, 0, V(0.16f, 0), V(0.196f, 0.18f), V(0.087f, 0.47f),
                        V(0.153f, 0.41f), V(0.068f, 0.68f), V(0.107f, 0.62f), V(0, 1f));
                }
            }
        }
        Ridge(238f, 34f, 7f, 4, new Color32(70, 37, 126, 255), 0);
        Ridge(158f, 19f, 5f, 7, new Color32(50, 27, 98, 255), 4.8f);
        Ridge(104f, 13f, 4f, 2, new Color32(34, 19, 76, 255), 4.4f);
        Ridge(44f, 7.4f, 2.35f, 5, new Color32(21, 13, 49, 255), 4f);
        return m.Build("Moonlit forest ranges");
    }

    private static Mesh Citadel()
    {
        var m = PropMesh.Moonlit();
        Color rock = new Color32(32, 20, 55, 255);
        m.Lathe(11, rock, rock, 0, V(24, -19), V(16, -8), V(12, -5), V(11.8f, -2), V(9.4f, -1.4f), V(8.3f, 0), V(0, 0));
        for (int i = 0; i < 8; i++)
        {
            float x = i * 2.7f - 9f;
            float h = i % 3 == 1 ? -1f : -3.1f;
            m.Move(x, h, -6f + Mathf.Abs(x) * 0.3f, x * 1.8f)
                .Lathe(5, rock, rock, 0, V(3.75f, -13f), V(1.85f, -1.3f), V(1.59f, 0), V(0, 0.4f));
        }
        m.Move(0, -0.3f, 0).Box(new(15, 3.6f, 8), Slate, Slate, 0);
        m.Move(0, 3.21f, 0).Box(new(15.5f, 0.3f, 8.4f), Trim, Trim, 0);
        m.Move(0.72f, -0.22f, -4.23f).Box(new(2.4f, 3.8f, 0.78f), Roof, Roof, 0f);
        m.Move(0.72f, 0f, -4.65f).Box(new(1.08f, 1.88f, 0.13f), Candle, Candle, 1f);
        m.Quad(new(-0.54f, 1.88f, -0.07f), new(0.54f, 1.88f, -0.07f), new(0, 2.64f, -0.07f), new(0, 2.64f, -0.07f), Candle, Candle, 1f);
        for (int i = -6; i <= 6; i++)
        {
            m.Move(i * 1.14f, 3.5f, -3.7f).Box(new(0.59f, 0.7f, 0.61f), Slate, Slate, 0f);
            if (i % 3 != 0) m.Move(i * 1.11f, 1.4f, -4.05f).Box(new(0.25f, 0.87f, 0.16f), Candle, Candle, 0.95f);
        }
        void Spire(float x, float z, float r, float h, float roof, bool flag = false)
        {
            m.Move(x, 0, z);
            m.Lathe(8, Slate, Slate, 0, V(1.13f * r, -0.24f), V(0.94f * r, h - 2.36f), V(1.12f * r, h - 1.96f), V(1.12f * r, h));
            m.Lathe(8, Trim, Trim, 0f, V(1.14f * r, h - 2.13f), V(1.15f * r, h - 1.98f));
            m.Lathe(8, Roof, Roof, 0f, V(1.43f * r, h), V(0.91f * r, h + roof * 0.24f), V(0.05f * r, h + roof));
            m.Tube(3, 0.046f, 0.018f, Trim, Trim, 0.13f, new(r * 1.43f, h, 0f), new(r * 0.91f, h + roof * 0.24f, 0f), new(r * 0.05f, h + roof, 0f));
            m.Lathe(8, Trim, Trim, 0f, V(1.44f * r, h - 0.14f), V(1.46f * r, h));
            m.Lathe(5, Trim, Trim, 0.1f, V(0.065f, h + roof - 0.08f), V(0.04f, h + roof + 1f));
            if (flag)
            {
                float y = h + roof;
                Color silk = new Color32(101, 74, 177, 255);
                m.Quad(new(0, y + 0.36f, 0), new(1.52f, y + 0.22f, -0.17f),
                    new(1.52f, y + 0.94f, -0.17f), new(0, y + 1f, 0), silk, silk, 0f, -0.56f);
                Vector3 tip = new(2.7f, y + 1.16f, 0);
                m.Quad(new(1.52f, y + 0.22f, -0.17f), tip, tip, new(1.52f, y + 0.94f, -0.17f), silk, silk, -0.56f, -1f);
            }
            for (int i = -2; i <= 1; i++)
            {
                if (i == -1 && h < 8f) continue;
                m.at = Matrix4x4.TRS(new(x, h - 1.72f, z), Quaternion.Euler(0, 22.5f + 45f * i, 0), Vector3.one)
                    * Matrix4x4.Translate(new Vector3(0f, 0f, -1.04f * r));
                float w = Mathf.Min(r * 0.17f, 0.28f);
                m.Box(new(w * 2, 0.89f, 0.072f), Candle, Candle, 1f);
                Vector3 apex = new(0, 1.31f, -0.037f);
                m.Quad(new(-w, 0.89f, -0.037f), new(w, 0.89f, -0.037f), apex, apex, Candle, Candle, 1f);
            }
        }
        Spire(-0.7f, 1.8f, 2.02f, 11.95f, 6.92f, true);
        Spire(-4.16f, 1.22f, 1.31f, 8.1f, 4.9f);
        Spire(3.16f, 1f, 1.35f, 9.9f, 5.42f);
        Spire(0.64f, -1.66f, 1.89f, 7.6f, 4.2f);
        Spire(-7.08f, -2.62f, 1.44f, 6.57f, 4.27f);
        Spire(6.64f, -2.79f, 1.43f, 5.39f, 3.9f);
        Spire(-3.5f, -3.1f, 1.06f, 5.5f, 3.82f);
        return m.Build("Citadel on the bluff");
    }

    public void Dispose()
    {
        Object.Destroy(sky);
        Object.Destroy(stone);
        Object.Destroy(distantStone);
        Object.Destroy(moving);
        Object.Destroy(glow);
        Object.Destroy(dome);
        Object.Destroy(ridges);
        Object.Destroy(firs);
        Object.Destroy(viaduct);
        Object.Destroy(citadel);
        Object.Destroy(lantern);
        Object.Destroy(bloom);
    }
}
