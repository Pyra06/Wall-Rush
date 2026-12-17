using UnityEngine;
using static ThemeFx;

/// <summary>Event Horizon's fractured orbital works. All parts bake into the existing route batches.</summary>
internal readonly struct OrbitalScenery
{
    private const int Ink = 0x111831, Hull = 0x43527c, Silver = 0xa6c1e1, Rust = 0xf46a36;
    private const int Ice = 0x67efff, Core = 0xbffbff, Cobalt = 0x2279b5, Lava = 0xff8234;
    private readonly PropMesh m;
    private readonly Matrix4x4 root;

    public OrbitalScenery(PropMesh mesh, Matrix4x4 frame)
    {
        m = mesh;
        root = frame;
    }

    private void Truss(Vector3 a, Vector3 b, float r, int c, float glow = 0)
    {
        m.at = root;
        m.Tube(5, r, r, RGB(c), RGB(c), glow, a, b);
    }

    private void Lens(Vector3 p, float r, int c)
    {
        m.at = root * Matrix4x4.TRS(p, Quaternion.Euler(90, 0, 0), Vector3.one * r);
        m.Lathe(9, RGB(Hull), RGB(Ink), 0, new(1.43f, 0), new(1.24f, -0.3f), new(1, -0.32f));
        m.Lathe(9, RGB(c), RGB(Core), 0.88f, new(1, -0.33f), new(0.62f, -0.49f), new(0, -0.53f));
    }

    // Each segment has a recessed rail, chamfered armour and a dark cut end.
    private void Arc(Vector3 center, Vector3 tilt, float r, float width, float degrees, float span, int count, int rail)
    {
        m.at = root * Matrix4x4.TRS(center, Quaternion.Euler(tilt), Vector3.one);
        PropMesh mesh = m;
        Color steel = RGB(Hull), light = RGB(Silver), joint = RGB(Ink);
        for (int j = 0; j < count; j++)
        {
            float a = (degrees + span * (j + 0.026f) / count) * Mathf.Deg2Rad, b = (degrees + span * (j + 0.974f) / count) * Mathf.Deg2Rad;
            Vector3 V(float t, float f, float z) => new(Mathf.Cos(t) * (r + f * width), Mathf.Sin(t) * (r + f * width), z * width);
            void Ring(float f, float z, float u, float w, Color c, float glow = 0)
            {
                mesh.Quad(V(a, f, z), V(b, f, z), V(b, u, w), V(a, u, w), c, c, glow);
            }
            Ring(-0.5f, 0.36f, -0.5f, -0.34f, steel);
            Ring(-0.5f, -0.34f, -0.4f, -0.48f, light, 0.12f);
            Ring(-0.4f, -0.48f, -0.22f, -0.48f, RGB(rail), 0.97f);
            Ring(-0.22f, -0.48f, -0.14f, -0.57f, joint);
            Ring(-0.14f, -0.57f, 0.37f, -0.57f, j % 5 == 2 ? RGB(Rust) : j % 3 == 0 ? light : steel, 0.19f);
            Ring(0.37f, -0.57f, 0.5f, -0.32f, light);
            Ring(0.5f, -0.32f, 0.5f, 0.36f, joint);
            Ring(0.5f, 0.36f, -0.5f, 0.36f, steel);
            for (int s = 0; s < 2; s++)
            {
                float t = s == 0 ? a : b;
                m.Quad(V(t, -0.5f, 0.36f), V(t, -0.5f, -0.34f), V(t, 0.5f, -0.32f), V(t, 0.5f, 0.36f), joint, joint, 0);
            }
        }
    }

    // Uneven rock rings are triangulated independently to keep the facets distinct.
    private void Shard(Vector3 p, Vector3 radii, float seed, bool hot = false)
    {
        m.at = root * Matrix4x4.TRS(p, Quaternion.Euler(11 * Mathf.Cos(seed), seed * 31, 17 * Mathf.Sin(seed)), radii);
        Vector3 V(int j, int k)
        {
            float a = (j % 7) * Mathf.PI * 2 / 7 + k * 0.27f;
            float r = (1 + 0.19f * Mathf.Cos(a * 3 + seed)) * (k == 1 ? 1 : k == 0 ? 0.71f : 0.64f);
            return new(r * Mathf.Cos(a), 0.72f * (k - 1) + 0.16f * Mathf.Sin(2 * a + seed), r * Mathf.Sin(a));
        }
        for (int i = 0; i < 7; i++)
        {
            Color c = RGB(i % 3 == 1 ? 0x784159 : 0x49334c), edge = RGB(hot ? 0xdd6a43 : 0x81617a);
            for (int j = 0; j < 2; j++)
            {
                var a = V(i, j);
                var b = V(i + 1, j);
                var u = V(i + 1, j + 1);
                var v = V(i, j + 1);
                m.Quad(a, b, u, u, c * 0.76f, c, 0.06f);
                m.Quad(a, u, v, v, c, j == 1 ? edge : c, 0.16f);
                if (hot && (i + j) % 3 == 0)
                {
                    Vector3 d = Vector3.Scale(a + u, new(0.017f, 0, 0.017f));
                    m.Quad(a + d, u + d, Vector3.Lerp(u, v, 0.058f) + d, Vector3.Lerp(a, v, 0.092f) + d, RGB(Lava), RGB(0xffba48), 0.92f);
                }
            }
            m.Quad(V(i, 2), V(i + 1, 2), Vector3.up, Vector3.up, c, edge, 0.11f);
            m.Quad(V(i + 1, 0), V(i, 0), Vector3.down, Vector3.down, c, c, 0);
        }
    }

    private void Footing(float radius)
    {
        m.at = root;
        m.Lathe(8, RGB(Ink), RGB(Hull), 0, new(radius, -0.12f), new(radius, 0.19f), new(radius * 0.83f, 0.43f), new(0, 0.43f));
        for (int s = -1; s <= 1; s += 2)
            Truss(new(s * radius * 0.39f, 0.24f, -radius * 0.88f), new(s * radius * 0.64f, 0.24f, -radius * 0.77f), 0.046f, Ice, 0.78f);
    }

    private void SolarWing(Vector3 center, float tilt, float scale)
    {
        m.at = root * Matrix4x4.TRS(center, Quaternion.Euler(-25, 18, tilt), Vector3.one * scale);
        for (int j = 0; j < 4; j++)
        {
            float y = 0.44f * j;
            float w = 1.2f - Mathf.Abs(j - 1.5f) * 0.21f;
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 P(float x, float h) => new(s * x * w, y + h, 0);
                m.Quad(P(0.055f, 0), P(0.98f, 0), P(0.98f, 0.409f), P(0.055f, 0.409f), RGB(0x183171), RGB(0x367dd0), 0.37f);
                m.Quad(P(0, 0), P(1, 0), P(1, 0.041f), P(0, 0.041f), RGB(Silver), RGB(Silver), 0.45f);
                m.Quad(P(0.94f, 0), P(1, 0), P(1, 0.42f), P(0.94f, 0.42f), RGB(Ice), RGB(Ice), 0.66f);
                m.Quad(P(0.49f, 0), P(0.51f, 0), P(0.51f, 0.42f), P(0.49f, 0.42f), RGB(Cobalt), RGB(Cobalt), 0.43f);
            }
        }
        m.Tube(5, 0.072f, 0.05f, RGB(Hull), RGB(Silver), 0.17f, new(0, -0.23f, 0), new(0, 1.81f, 0));
    }

    private void Skiff()
    {
        // Off-axis survey hull, from the drive bell to the long prow.
        Footing(1.68f);
        var frame = root * Matrix4x4.TRS(new(0, 1.41f, 0), Quaternion.Euler(16, -25, -8), Vector3.one);
        m.at = frame;
        Vector3 Point(int i, float z, float w, float h)
        {
            float a = i * Mathf.PI / 3;
            return new(w * Mathf.Cos(a), h * Mathf.Sin(a), z);
        }
        for (int i = 0; i < 6; i++)
        {
            Color c = RGB(i == 1 ? Silver : i == 4 ? Ink : 0x627a9b);
            m.Quad(Point(i, 1.63f, 0.58f, 0.52f), Point(i + 1, 1.63f, 0.58f, 0.52f), Point(i + 1, -0.6f, 0.76f, 0.68f),
                   Point(i, -0.6f, 0.76f, 0.68f), c * 0.67f, c, 0.14f);
            m.Quad(Point(i, -0.6f, 0.76f, 0.68f), Point(i + 1, -0.6f, 0.76f, 0.68f), Point(i + 1, -2.34f, 0.14f, 0.13f),
                   Point(i, -2.34f, 0.14f, 0.13f), c, RGB(Silver), 0.24f);
        }
        for (int s = -1; s <= 1; s += 2)
        {
            m.at = frame;
            m.Quad(new(s * 0.43f, 0, -1.57f), new(s * 1.97f, 0.19f, 0.86f), new(s * 1.91f, 0.22f, 1.39f), new(s * 0.46f, 0, 1.01f), RGB(Silver),
                   RGB(Hull), 0.22f);
            m.Quad(new(s * 0.44f, 0.039f, -1.57f), new(s * 1.97f, 0.23f, 0.86f), new(s * 1.91f, 0.25f, 1.14f), new(s * 0.44f, 0.06f, -1.31f),
                   RGB(Rust), RGB(Lava), 0.32f);
            m.Quad(new(s * 0.28f, 0.09f, 1.11f), new(s * 0.97f, 1.68f, 1.63f), new(s * 0.9f, 1.69f, 1.92f), new(s * 0.31f, 0, 1.71f), RGB(Hull),
                   RGB(Rust), 0.22f);
            m.at = frame * Matrix4x4.TRS(new(s * 1.29f, 0.08f, 0.36f), Quaternion.Euler(90, 0, 0), Vector3.one);
            m.Lathe(8, RGB(Ink), RGB(Hull), 0.16f, new(0.23f, -1.09f), new(0.35f, -0.67f), new(0.35f, 0.78f), new(0.26f, 1.33f));
            m.Lathe(8, RGB(Ice), RGB(Core), 1, new(0.27f, -1.12f), new(0, -1.12f));
            Truss(new(s * 1.32f, 0.31f, 0.06f), new(s * 0.87f, 1.32f, 0.08f), 0.13f, Silver);
        }
        m.at = frame * Matrix4x4.TRS(new(0, 0.46f, -0.64f), Quaternion.Euler(17, 0, 0), new(0.43f, 0.39f, 0.93f));
        m.Ball(1, RGB(0x0d1946), RGB(0x55deff), 0.51f, 8);
    }

    public void Cluster(int kind, float phase)
    {
        int first = m.VertexCount;
        switch (kind)
        {
        case 0:
            Footing(1.5f);
            Arc(new(0, 1.94f, 0), new(-18, 7, 0), 1.69f, 0.54f, 148, 182, 9, Ice);
            Arc(new(0, 1.94f, 0), new(-18, 7, 0), 1.69f, 0.54f, 365, 79, 4, Ice);
            Truss(new(0.89f, 0.22f, 0), new(1.6f, 1.29f, 0), 0.13f, Rust);
            Truss(new(1.44f, 1.15f, 0.22f), new(1.63f, 2.25f, 0), 0.093f, Hull);
            Shard(new(0.01f, 1.93f, 0), new(0.62f, 0.8f, 0.67f), phase, true);
            break;
        case 1:
            Footing(1.23f);
            Truss(new(0, 0.32f, 0), new(0.26f, 1.63f, 0), 0.19f, Silver);
            Lens(new(0.25f, 1.71f, -0.21f), 0.37f, Lava);
            SolarWing(new(0.21f, 1.72f, 0), -54, 1.08f);
            SolarWing(new(0.21f, 1.72f, 0), 116, 0.92f);
            break;
        case 2:
            Shard(new(0, 0.18f, 0), new(1.74f, 1.08f, 1.64f), phase, true);
            first = m.VertexCount;
            for (int i = 0; i < 4; i++)
            {
                float r = 0.69f - i * 0.14f;
                Shard(new(0.71f * Mathf.Sin(i * 2.8f), 1.93f + i * 0.78f, 0.27f * i), new(r, r * 1.23f, r), phase + i, i % 2 == 0);
            }
            m.AnimateFrom(first, 0.98f, 0.44f, phase, 0.15f, 0.28f, 0.31f);
            return;
        case 3:
            Skiff();
            break;
        case 4:
            Footing(1.8f);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 a = new(0.93f * s, 0.31f, 0), b = new(s * 1.67f, 1.67f, 0.21f), c = new(s * 1.19f, 3.06f, 0);
                Truss(a, b, 0.27f, Hull);
                Truss(b, c, 0.19f, Silver);
                Lens(c, 0.24f, Ice);
                Truss(a, c, 0.071f, Cobalt, 0.36f);
            }
            Arc(new(0, 2.23f, 0), new(57, -12, 29), 1.21f, 0.14f, -36, 296, 14, Ice);
            Shard(new(0, 2.23f, 0), new(0.77f, 0.93f, 0.78f), phase, true);
            break;
        case 5:
            Footing(1.28f);
            Truss(new(-0.68f, 0.34f, 0), new(0.18f, 1.56f, 0.21f), 0.23f, Hull);
            Truss(new(0.66f, 0.34f, 0), new(0.18f, 1.56f, 0.21f), 0.17f, Rust);
            // Off-axis telescope: tapered barrel, gold baffle, glass and three retaining arms.
            m.at = root * Matrix4x4.TRS(new(0.18f, 2.11f, 0), Quaternion.Euler(-58, 24, 0), Vector3.one);
            m.Lathe(8, RGB(Ink), RGB(Silver), 0.11f, new(0, -1.02f), new(0.48f, -1.02f), new(0.64f, -0.81f), new(0.75f, 0.79f),
                    new(1.09f, 1.18f));
            m.Lathe(8, RGB(Rust), RGB(Lava), 0.41f, new(1.12f, 1.13f), new(1.12f, 1.36f), new(0.88f, 1.38f));
            m.Lathe(8, RGB(Ink), RGB(Cobalt), 0.27f, new(0.89f, 1.38f), new(0.74f, 1.15f), new(0, 1.22f));
            m.Lathe(8, RGB(Ice), RGB(Core), 0.83f, new(0.36f, 1.23f), new(0, 1.32f));
            for (int j = 0; j < 3; j++)
            {
                float a = j * 2.094f;
                m.Tube(4, 0.064f, 0.052f, RGB(Silver), RGB(Silver), 0.19f, new(0.74f * Mathf.Cos(a), -0.61f, 0.74f * Mathf.Sin(a)),
                       new(Mathf.Cos(a), 1.11f, Mathf.Sin(a)));
            }
            break;
        case 6:
            Shard(new(0, 0.15f, 0), new(1.94f, 0.68f, 1.49f), phase);
            Arc(new(-0.14f, 0.45f, 0), new(29, 18, -8), 1.78f, 0.62f, 22, 128, 7, Ice);
            Arc(new(-0.14f, 0.45f, 0), new(29, 18, -8), 1.18f, 0.24f, 26, 144, 8, Cobalt);
            Truss(new(-1.44f, 0.21f, -0.38f), new(-1.71f, 1.54f, 0), 0.096f, Silver);
            Shard(new(1.23f, 0.22f, -0.62f), new(0.76f, 0.93f, 0.65f), phase + 1, true);
            break;
        case 7:
            Shard(new(0, 0.09f, 0), new(1.73f, 0.79f, 1.21f), phase);
            for (int j = -1; j <= 1; j++)
            {
                float h = j == 0 ? 3.68f : 1.91f - 0.54f * j;
                m.at = root * Matrix4x4.TRS(new(j * 0.82f, 0.26f, j * 0.43f), Quaternion.Euler(0, 0, -17 * j - 8), Vector3.one);
                m.Lathe(5, RGB(0x241d3e), RGB(0x6f4963), 0.18f, new(0.49f, 0), new(0.66f, h * 0.36f), new(0.38f, h * 0.67f),
                        new(0.46f, h * 0.71f), new(0, h));
                m.Lathe(5, RGB(Lava), RGB(0xffc568), 0.82f, new(0.42f, h * 0.65f), new(0.42f, h * 0.69f));
                m.Lathe(5, RGB(Rust), RGB(Lava), 0.63f, new(0.68f, h * 0.34f), new(0.68f, h * 0.37f));
            }
            break;
        }
        m.AnimateFrom(first, 0.47f, 3.7f, phase, 0, 0, 0.46f);
    }

    public void Rift(int seed)
    {
        Shard(new(0, 0.39f, 0), new(1.49f, 1.44f, 3.36f), seed);
        Shard(new(-0.14f, 0.17f, 2.64f), new(1.26f, 1.07f, 1.35f), seed + 1, seed % 3 == 1);
    }

    public void Shore(int kind)
    {
        if (kind % 2 == 0)
        {
            Shard(new(0, 0.21f, 0), new(0.52f, 0.68f, 0.8f), kind, kind == 0);
            Shard(new(0.09f, 0.11f, -0.92f), new(0.28f, 0.32f, 0.36f), kind + 1);
        }
        else
        {
            Arc(new(0, 0.07f, 0), new(0, 64, 0), 0.97f, 0.24f, 0, 180, 7, kind == 1 ? Ice : Lava);
            Truss(new(0, 0.07f, -1), new(0, 0.07f, 1), 0.17f, Hull);
        }
    }

    public void Shelf(int variant)
    {
        Shard(new(0, 0.38f, 0), new(2.06f, 1.51f, 2.77f), variant * 7.71f);
        if (variant == 0)
        {
            Arc(new(0, 0.21f, 0), new(-21, -52, -4), 3.14f, 0.84f, 6, 103, 7, Cobalt);
            Truss(new(0, 0.76f, 0), new(0, 3.11f, -1.04f), 0.18f, Hull);
            Shard(new(1.23f, 0.2f, 1.52f), new(1.41f, 1.58f, 1.76f), 0.64f);
        }
        else if (variant == 1)
        {
            Shard(new(0.27f, 1.92f, 0), new(1.42f, 2.36f, 1.87f), 5.17f, true);
            Shard(new(-0.83f, 3.6f, 0.93f), new(0.62f, 1.2f, 0.88f), 9.43f);
        }
        else
        {
            Truss(new(0, 0.63f, 0), new(0, 2.63f, 0), 0.23f, Silver);
            SolarWing(new(0, 2.67f, 0), -43, 1.32f);
            SolarWing(new(0, 2.67f, 0), 137, 1.1f);
        }
    }

    public static void Horizon(PropMesh m)
    {
        for (int s = -1; s <= 1; s += 2)
        {
            var station = new OrbitalScenery(m, Matrix4x4.TRS(new(s * 18.3f, 0, 26 + 4 * s), Quaternion.Euler(0, 16 * s, 0), Vector3.one));
            station.Shard(new(0, 0, 0), new(7.13f, 4.12f, 5.7f), s * 6.78f);
            if (s > 0)
            {
                station.Arc(new(0, 0.37f, 0), new(-18, -21, 0), 8.56f, 1.47f, 4, 115, 12, Ice);
                station.Arc(new(0, 0.37f, 0), new(-18, -21, 0), 7.18f, 0.44f, 9, 116, 10, Cobalt);
                station.Truss(new(-2, 0, 0), new(-2.69f, 7.96f, -2.87f), 0.62f, Hull);
                station.Shard(new(6.5f, 1, 2), new(4.4f, 3.71f, 4.6f), 1.3f);
            }
            else
            {
                station.Truss(new(-2, 0, 0), new(1.5f, 7.8f, 0), 0.72f, Hull);
                station.Truss(new(2, 0, 0), new(1.5f, 7.8f, 0), 0.38f, Silver);
                station.SolarWing(new(1.5f, 7.8f, 0), -53, 3.61f);
                station.SolarWing(new(1.5f, 7.8f, 0), 127, 3.12f);
                station.Lens(new(1.5f, 7.81f, -0.61f), 0.89f, Ice);
            }
            for (int j = 0; j < 4; j++)
                station.Shard(new(s * (2.1f + j * 3.6f), 2.51f + j * 0.69f, 4.7f + j * 2), new(3.72f, 4.47f + Mathf.Sin(j) * 3.1f, 4.8f), j + s,
                              j % 3 == 0);
        }
    }

    public void Dock()
    {
        Footing(2.45f);
        Arc(new(0, 2.8f, 0), new(0, 0, 0), 2.46f, 0.53f, 125, 164, 10, Ice);
        Arc(new(0, 2.8f, 0), new(0, 0, 0), 2.46f, 0.53f, -41, 117, 7, Lava);
        for (int s = -1; s <= 1; s += 2)
        {
            Truss(new(s * 1.37f, 0.28f, 0), new(s * 2.4f, 1.97f, 0), 0.21f, Silver);
            Lens(new(s * 2.42f, 2.76f, -0.29f), 0.27f, Ice);
        }
    }

    public void Rotor()
    {
        Arc(Vector3.zero, Vector3.zero, 1.75f, 0.29f, 5, 196, 10, Ice);
        Arc(Vector3.zero, Vector3.zero, 1.75f, 0.29f, 222, 129, 6, Ice);
        Shard(Vector3.zero, new(0.83f, 1.08f, 0.82f), 2.24f, true);
        for (int i = 0; i < 3; i++)
        {
            float a = i * 2.094f;
            Shard(new(1.27f * Mathf.Cos(a), 1.27f * Mathf.Sin(a), 0), new(0.19f, 0.27f, 0.21f), i);
        }
    }
}
