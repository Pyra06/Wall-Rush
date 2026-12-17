using System.Collections.Generic;
using UnityEngine;

/// <summary>One asymmetric 72-unit roadside section, including its ground shadows.</summary>
internal static class MoonGrove
{
    private static readonly Color Bark = new Color32(46, 33, 68, 255);
    private static readonly Color Ink = new Color32(25, 18, 53, 255);
    private static readonly Color Slate = new Color32(71, 60, 112, 255);
    private static readonly Color Moss = new Color32(68, 76, 131, 255);
    private static readonly Color Iris = new Color32(103, 74, 161, 255);
    private static readonly Color Leaf = new Color32(128, 125, 200, 255);
    private static readonly Color Silver = new Color32(191, 195, 255, 255);

    internal sealed class Shadows
    {
        private readonly List<Vector3> verts = new();
        private readonly List<Color> colors = new();
        private readonly List<int> tris = new();
        public void Add(float x, float z, float radius)
        {
            int start = verts.Count;
            Vector3 center = new(x, -0.032f, z);
            verts.Add(center);
            colors.Add(new Color(0.001f, 0.002f, 0.013f, 0.98f));
            for (int i = 0; i < 10; i++)
            {
                float a = i * Mathf.PI / 5f;
                verts.Add(center + new Vector3(Mathf.Cos(a) * 0.82f - 0.18f, 0f, Mathf.Sin(a) * 1.15f - 0.51f) * radius);
                colors.Add(Color.clear);
                tris.Add(start); tris.Add(start + i + 1); tris.Add(start + (i + 1) % 10 + 1);
            }
        }

        public Mesh Build()
        {
            var shade = new Mesh { name = "Contact shadows" };
            shade.SetVertices(verts);
            shade.SetColors(colors);
            shade.SetTriangles(tris, 0);
            return shade;
        }
    }

    public static Mesh Build(out Mesh shade)
    {
        var m = PropMesh.Moonlit();
        var shadows = new Shadows();
        void Arbor(float x, float z, float s, float yaw)
        {
            int first = m.VertexCount;
            Tree(m, x, z, s, yaw);
            m.AnimateFrom(first, 1.4f, s*3.65f, x+z, 0.19f);
            shadows.Add(x, z, 2.62f * s);
            Rock(m, x - Mathf.Sign(x) * 0.74f, z - 0.8f, 0.68f, yaw);
        }
        void Fir(float x, float z, float h)
        {
            int first = m.VertexCount;
            Pine(m, x, -0.24f, z, h, x * 0.51f);
            m.AnimateFrom(first, 0.8f, h*0.78f, z, 0.14f);
            shadows.Add(x, z, 0.42f * h);
        }
        void Terrace(float x, float z, float s)
        {
            float d = Mathf.Sign(x);
            Rock(m, x, z, s, 19f * d);
            Rock(m, x - 0.55f * d, z - 1.14f * s, s * 0.61f, -12f);
            Rock(m, x + 0.21f * d, z + 1.25f * s, s * 0.8f, 47f);
            shadows.Add(x, z, s * 1.84f);
        }

        Arbor(-8.1f, 12f, 1.12f, -12f);
        Fir(9.2f, 6.2f, 4.67f);
        Fir(7.32f, 5.1f, 2.71f);
        Terrace(-6.9f, 18.4f, 1.02f);
        Pennant(m, 6.25f, 29f, 0.97f);
        Fir(-9.2f, 25f, 6.2f);
        Fir(-7.76f, 26.2f, 3.3f);
        Terrace(8.42f, 32.1f, 1.27f);
        Arbor(8.12f, 40.7f, 1.16f, 151f);
        Pennant(m, -6.44f, 35f, 1.13f);
        Terrace(-8.32f, 42f, 1.28f);
        Fir(7.59f, 50.7f, 5.2f);
        Fir(9.31f, 52f, 3.8f);
        Arbor(-7.95f, 54.75f, 1.19f, 24f);
        Terrace(7.3f, 60.4f, 0.98f);
        Pennant(m, 6.47f, 67.2f, 0.89f);
        Fir(-9.4f, 64.6f, 3.8f);
        Terrace(-7.18f, 69f, 0.82f);

        shade = shadows.Build();
        return m.Build("Silver grove");
    }

    private static void Tree(PropMesh m, float x, float z, float scale, float yaw)
    {
        Matrix4x4 trunk = Matrix4x4.TRS(new(x, -0.07f, z), Quaternion.Euler(0, yaw, 0), Vector3.one * scale);
        m.at = trunk;
        m.Tube(7, 0.33f, 0.044f, Bark, Bark, 0, new(0, -0.2f, 0), new(0.24f, 0.77f, -0.05f),
            new(0.11f, 1.41f, 0.12f), new(-0.45f, 2.2f, 0), new(-0.32f, 2.76f, -0.1f), new(0.46f, 3.66f, 0.13f), new(0.52f, 4.55f, 0));
        m.Tube(6, 0.18f, 0.034f, Bark, Bark, 0, new(0.14f, 1.26f, 0.09f), new(0.79f, 1.84f, 0),
            new(1.34f, 1.99f, 0.17f), new(1.72f, 2.66f, 0));
        m.Tube(5, 0.096f, 0.027f, Bark, Bark, 0, new(0.79f, 1.84f, 0), new(0.91f, 2.52f, -0.28f), new(1.34f, 2.93f, -0.56f));
        m.Tube(6, 0.17f, 0.036f, Bark, Bark, 0, new(-0.42f, 2.12f, 0), new(-1.21f, 2.56f, 0),
            new(-1.47f, 3.17f, -0.35f), new(-1.32f, 3.6f, -0.52f));
        m.Tube(5, 0.11f, 0.03f, Bark, Bark, 0, new(-0.19f, 2.89f, 0), new(-0.6f, 3.58f, 0.15f), new(-1.03f, 3.98f, 0));
        for (int i = 0; i < 5; i++)
        {
            m.at = trunk * Matrix4x4.Rotate(Quaternion.Euler(0, 72f * i, 0));
            m.Tube(5, 0.21f, 0.02f, Bark, Bark, 0, new(0, 0.54f, 0), new(0.46f, 0.17f, 0.13f), new(0.97f, -0.11f, 0.08f));
        }
        // Broad, overhanging fans, with folded panels along the lower rim.
        void Fan(float dx, float y, float dz, float r, float tilt, Color c)
        {
            m.at = trunk * Matrix4x4.TRS(new(dx, y, dz), Quaternion.Euler(tilt * 0.4f, y * 24f, tilt), new(r, r * 0.74f, r * 0.81f));
            Vector3 Ring(int i, float radius, float h, float drift)
            {
                float a = (i % 12) * Mathf.PI / 6f;
                float w = radius * (0.93f + 0.105f * Mathf.Sin(3f * a + y));
                return new(Mathf.Cos(a + drift) * w, h + (i % 2 == 0 ? -0.12f : 0.04f), Mathf.Sin(a + drift) * w);
            }
            for (int i = 0; i < 12; i++)
            {
                Vector3 a = Ring(i, i % 2 == 0 ? 1.2f : 0.95f, 0, 0);
                Vector3 b = Ring(i + 1, i % 2 == 0 ? 0.95f : 1.2f, 0, 0);
                Vector3 p = Ring(i, 0.66f, 0.43f, 0.11f), q = Ring(i + 1, 0.66f, 0.43f, 0.11f);
                Vector3 crest = new(-0.16f, 0.73f, 0.04f), basePoint = new(0, -0.38f, 0);
                m.Quad(basePoint, basePoint, b, a, Slate, Slate, 0);
                m.Quad(a, b, p, p, c, c, 0);
                m.Quad(p, b, q, q, c, c, 0);
                m.Quad(p, q, crest, crest, Leaf, Leaf, 0);
            }
        }
        Fan(1.52f, 2.65f, 0.08f, 1.04f, 8f, Iris);
        Fan(1.16f, 2.99f, -0.33f, 0.73f, -6f, Moss);
        Fan(-1.42f, 3.34f, -0.2f, 1.19f, -12f, Iris);
        Fan(-0.88f, 3.96f, 0.26f, 1.12f, 7f, Moss);
        Fan(0.63f, 3.72f, 0.04f, 1.03f, 2f, Iris);
        Fan(0.15f, 4.42f, 0.12f, 1.31f, 9f, Iris);
    }

    internal static void Pine(PropMesh m, float x, float y, float z, float h, float tilt)
    {
        m.Move(x, y, z, tilt, 0f, h);
        m.Lathe(5, Bark, Bark, 0f, new(0.038f, 0), new(0.024f, 0.54f));
        for (int k = 0; k < 4; k++)
        {
            float r = 0.209f - k * 0.037f, baseY = 0.22f + k * 0.151f;
            Color c = Color.Lerp(Ink, Moss, 0.47f + k * 0.16f);
            for (int j = 0; j < 10; j++)
            {
                Vector3 Branch(int i, float size, float level)
                {
                    float a = i * Mathf.PI / 5f + k * 0.51f;
                    float w = r * size * (i % 2 == 0 ? 1f : 0.79f);
                    return new(Mathf.Cos(a) * w, baseY + level + (i % 2) * 0.025f, Mathf.Sin(a) * w);
                }
                Vector3 a = Branch(j, 1f, 0), b = Branch(j + 1, 1f, 0);
                Vector3 p = Branch(j, 0.68f, 0.074f), q = Branch(j + 1, 0.68f, 0.074f);
                Vector3 tip = Vector3.up * (baseY + 0.35f);
                m.Quad(a, b, q, p, c, c, 0f);
                m.Quad(p, q, tip, tip, k == 3 ? Leaf : c, k == 3 ? Leaf : c, 0f);
            }
        }
    }

    private static void Rock(PropMesh m, float x, float z, float scale, float angle)
    {
        Matrix4x4 block = Matrix4x4.TRS(new(x, -0.14f, z), Quaternion.Euler(0f, angle, 0), new(scale, scale, scale * 0.79f));
        for (int j = 0; j < 3; j++)
        {
            float r = 1.21f - 0.23f * j;
            m.at = block * Matrix4x4.TRS(new(j * 0.13f, j * 0.34f, 0f), Quaternion.Euler(2f, j * 17f, j - 1f), Vector3.one);
            m.Lathe(6, Slate, Slate, 0, new(r * 0.92f, 0f), new(r, 0.29f), new(r * 0.95f, 0.34f));
            m.Lathe(6, Moss, Moss, 0, new(r * 0.95f, 0.34f), new(r * 0.83f, 0.39f), new(0f, 0.41f));
        }
        for (int j = 0; j < 7; j++)
        {
            m.at = block * Matrix4x4.TRS(new(-0.52f, 0.11f, -0.98f), Quaternion.Euler(12f, j * 135f, 14f + j * 6f), Vector3.one);
            float h = 0.44f + 0.24f * Mathf.Sin(1.6f * j);
            Vector3 fold = new(0.06f, h * 0.47f, -0.06f), tip = new(0.24f, h, 0);
            m.Quad(Vector3.zero, new(-0.047f, h * 0.51f, 0), tip, fold, Moss, Moss, 0);
            m.Quad(Vector3.zero, fold, tip, new(0.167f, h * 0.48f, 0), Leaf, Leaf, 0);
        }
    }

    private static void Pennant(PropMesh m, float x, float z, float s)
    {
        m.Move(x, -0.09f, z, 0f, 0f, s);
        m.Lathe(6, Slate, Slate, 0, new(0.25f, 0), new(0.17f, 0.42f), new(0.064f, 0.59f), new(0.04f, 3.66f));
        m.Lathe(6, Silver, Silver, 0.4f, new(0.045f, 3.55f), new(0.1f, 3.7f), new(0, 3.99f));
        float d = Mathf.Sign(x);
        Vector3 Silk(float u, float v) => new(d * (u * 1.28f + 0.04f),
            3.53f - u * 0.32f - (1 - 0.31f * u) * v, 0.14f * Mathf.Sin(5f * u));
        for (int i = 0; i < 8; i++)
        {
            float a = i / 8f, b = (i + 1) / 8f;
            m.Quad(Silk(a, 0), Silk(b, 0), Silk(b, 0.08f), Silk(a, 0.08f), Silver, Silver, -a, -b);
            m.Quad(Silk(a, 0.08f), Silk(b, 0.08f), Silk(b, 1.28f), Silk(a, 1.28f), Iris, Iris, -a, -b);
            m.Quad(Silk(a, 1.28f), Silk(b, 1.28f), Silk(b, 1.35f), Silk(a, 1.35f), Silver, Silver, -a, -b);
        }
        for (int j = 0; j < 6; j++)
        {
            float a = (j + 1) / 8f, b = (j + 2) / 8f;
            Vector3 Stitch(float u, float h) => Silk(u, 0.66f + h * (1 - Mathf.Abs(u - 0.5f) / 0.375f)) - Vector3.forward * 0.023f;
            m.Quad(Stitch(a, -0.47f), Stitch(b, -0.47f), Stitch(b, 0.47f), Stitch(a, 0.47f), Silver, Silver, -a, -b);
            m.Quad(Stitch(a, -0.32f) - Vector3.forward * 0.016f, Stitch(b, -0.32f) - Vector3.forward * 0.016f,
                Stitch(b, 0.32f) - Vector3.forward * 0.016f, Stitch(a, 0.32f) - Vector3.forward * 0.016f, Ink, Ink, -a, -b);
        }
    }
}
