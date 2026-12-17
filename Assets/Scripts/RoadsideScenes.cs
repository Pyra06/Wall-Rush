using System.Collections.Generic;
using UnityEngine;
using static ThemeFx;

internal sealed partial class WorldArt
{
    // Eight authored beats per side. 0-2 are the original local species or props;
    // 3-7 are the larger scenes. Adjacent sections deliberately have different rhythms.
    private static readonly string[,] Routes = {
        { "06432510", "32510476", "23056107", "51074236", "10723465", "45361072", "46507321", "30214057" },
        { "62340150", "10567234", "05376012", "72104536", "41206735", "05734210", "71306245", "42065103" },
        { "07456213", "26130754", "71350426", "05627310", "31256074", "57041236", "10463275", "53271064" },
        { "30471625", "56120437", "01743560", "62501743", "56374120", "24106357", "35172064", "64073512" },
        { "14670523", "35214670", "52134670", "64702531", "67312054", "42506710", "23460157", "71503462" },
        { "35267104", "60134257", "62437105", "35102647", "30524716", "14760325", "71360254", "02654371" },
        { "60752431", "72430156", "20176435", "74530216", "43201756", "07546321", "70521643", "43627015" },
        { "60471235", "21536470", "23051746", "17046235", "12350647", "04672153", "65372014", "01476253" }
    };

    private string Arrangement(int section, int side) => Routes[(int)fx.world - 2, section * 2 + (side > 0 ? 1 : 0)];

    // A single batch of small, depth-tested light pools per section. Each is tied
    // to an actual emissive detail; none extends over the player's lane.
    private sealed class LocalLights
    {
        private readonly List<Vector3> vertices = new();
        private readonly List<Color> colors = new();
        private readonly List<Vector2> uv = new();
        private readonly List<int> tris = new();

        public void Add(Vector3 p, int tint, float radius, float strength, bool pool = false)
        {
            int i = vertices.Count;
            var u = Vector3.right * radius;
            var v = pool ? Vector3.forward * (radius * 1.28f) : Vector3.up * radius;
            if (pool)
                p.y = -0.023f;
            Color color = RGB(tint).linear;
            color.a = strength;
            vertices.Add(p - u - v);
            vertices.Add(p - u + v);
            vertices.Add(p + u + v);
            vertices.Add(p + u - v);
            for (int j = 0; j < 4; j++)
                colors.Add(color);
            uv.Add(Vector2.zero);
            uv.Add(Vector2.up);
            uv.Add(Vector2.one);
            uv.Add(Vector2.right);
            tris.Add(i);
            tris.Add(i + 1);
            tris.Add(i + 2);
            tris.Add(i);
            tris.Add(i + 2);
            tris.Add(i + 3);
        }

        public Mesh Build()
        {
            var mesh = new Mesh { name = "Scenery light pools" };
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(tris, 0);
            return mesh;
        }
    }

    private void LightScene(LocalLights lights, int kind)
    {
        void Glow(float x, float y, float z, int c, float r, float alpha) => lights.Add(anchor.MultiplyPoint3x4(new(x, y, z)), c, r, alpha);
        switch (fx.world)
        {
        case World.Alpine:
            if (kind == 1)
                Glow(0, 1.33f, -0.44f, 0xc7d7f4, 1.41f, 0.22f);
            if (kind == 7)
                Glow(0, 1.65f, -0.29f, 0xffb637, 1.27f, 0.41f);
            break;
        case World.Cove:
            if (kind == 5)
                Glow(0, 1.71f, -0.73f, 0xffae31, 1.66f, 0.35f);
            if (kind == 7)
                Glow(0.87f, 2.21f, -0.61f, 0xff8b22, 1.43f, 0.69f);
            break;
        case World.Orbit:
            if (kind is 0 or 4 or 6)
                Glow(0, 1.92f, -0.82f, 0x3abdff, 1.93f, 0.32f);
            if (kind == 2)
                Glow(0, 1.63f, -0.61f, 0xff6531, 1.39f, 0.39f);
            break;
        case World.Bloom:
            Glow(0, kind == 4 ? 1.97f : 1.54f, -1.11f, kind is 3 or 5 ? 0xe66bff : 0x82ef70, 1.7f, 0.21f);
            break;
        case World.Reef:
            if (kind == 3)
                Glow(0, 1.47f, -1.39f, 0x8cffff, 1.92f, 0.48f);
            if (kind == 7)
                Glow(0, 2.53f, -0.63f, 0x26f2fc, 1.74f, 0.51f);
            break;
        case World.Fossil:
            if (kind == 3)
                Glow(0, 1.57f, -1.49f, 0xffac28, 1.36f, 0.57f);
            if (kind == 6)
                Glow(-0.73f, 1.75f, -0.32f, 0xffb14e, 1.03f, 0.64f);
            break;
        case World.Sugar:
            if (kind == 5)
                Glow(0, 1.33f, -1.61f, 0xff9c2c, 1.65f, 0.35f);
            if (kind == 3)
                Glow(0, 2.47f, -0.44f, 0xff7397, 1.26f, 0.33f);
            break;
        case World.Hollow:
            if (kind == 6)
                Glow(0, 1.94f, -0.48f, 0x5eff74, 2.17f, 0.55f);
            if (kind == 3)
                Glow(0, 0.94f, -1.34f, 0xff7826, 1.82f, 0.42f);
            if (kind == 5)
                for (int s = -1; s <= 1; s += 2)
                    Glow(s * 1.67f, 3, -0.4f, 0xff972e, 1.45f, 0.62f);
            if (kind == 4)
                Glow(0, 1.67f, -1.37f, 0x98f677, 1.73f, 0.21f);
            break;
        }
    }

    private void LightLandmark(LocalLights lights, int side, float bay)
    {
        float x = side * 7.76f;
        int c = fx.world switch { World.Bloom => 0xf443f7, World.Reef or World.Orbit => 0x5beffa, World.Sugar => 0xff84a9,
                                  _ => 0xff9c37 };
        lights.Add(new(x, 0, bay - 1.63f), c, 2.64f, 0.27f, true);
        if (fx.world == World.Alpine || fx.world == World.Hollow)
            lights.Add(new(x, fx.world == World.Alpine ? 1.66f : 2.73f, bay - 1.92f), c, 2.09f, 0.33f);
        else if (fx.world == World.Bloom || fx.world == World.Orbit)
            lights.Add(new(x, fx.world == World.Bloom ? 4.28f : 2.92f, bay - 0.89f), c, 2.23f, 0.34f);
    }

    private void Vignette(int kind)
    {
        switch (fx.world)
        {
        case World.Alpine:
            AlpineScene(kind);
            break;
        case World.Cove:
            Wharf(kind);
            break;
        case World.Bloom:
            Habitat(kind);
            break;
        case World.Reef:
            TidePool(kind);
            break;
        case World.Fossil:
            Excavation(kind);
            break;
        case World.Sugar:
            Patisserie(kind);
            break;
        case World.Hollow:
            Estate(kind);
            break;
        }
    }

    private void Slab(int color, float x, float y, float z, float w, float h, float d, float roll = 0, float yaw = 0, float glow = 0)
    {
        At(x, y, z, roll, yaw);
        Box(color, w, h, d, glow);
    }

    private void Stud(int color, float x, float y, float z, float r, float h, float glow = 0)
    {
        At(x, y, z);
        Turn(color, 6, glow, new(0, -h), new(r, 0), new(0, h));
    }

    private void Boulder(int c, float x, float y, float z, float width, float height, float depth, float lean = 0, float glow = 0)
    {
        At(x, y, z, lean);
        m.at *= Matrix4x4.Scale(new(width, height, depth));
        m.Lathe(7, RGB(c) * 0.67f, RGB(c), glow, new(0.93f, -0.39f), new(1, 0.32f), new(0.77f, 0.78f), new(0.44f, 1), new(0, 1.03f));
    }

    private void Bank(int seed)
    {
        float h = 1.14f + 0.44f * Mathf.Sin(2.2f * seed);
        switch (fx.world)
        {
        case World.Alpine:
            Boulder(0x556175, 0, 0, 0, 1.62f, h * 1.5f, 3.9f, 5);
            Boulder(0xe4e8f2, 0, h, 0, 1.59f, h * 0.71f, 3.77f, 5, 0.28f);
            if (seed % 2 == 0)
                Spruce(0, 2.3f, 3.96f, seed);
            break;
        case World.Cove:
            Boulder(0x5f3549, 0, 0, 0, 1.56f, h, 3.84f);
            Rosette(0x219476, 0.2f, 0.86f * h, -0.41f, 1.48f, seed);
            break;
        case World.Orbit:
            new OrbitalScenery(m, anchor).Rift(seed);
            break;
        case World.Bloom:
            Boulder(0x256045, 0, 0, 0, 1.74f, h, 4.19f);
            Rosette(0x64c352, 0, 0.84f * h, 0, 1.68f, seed);
            break;
        case World.Reef:
            Boulder(0x29486d, 0, 0, 0, 1.64f, h * 1.32f, 4.19f);
            for (int i = -1; i <= 1; i++)
                Boulder(i == 0 ? 0xf27779 : 0xe79a79, 0, h * 1.12f, i * 1.28f, 1.36f, 0.26f, 1.19f, 12 * i);
            break;
        case World.Fossil:
            for (int j = 0; j < 4; j++)
                Boulder(j % 2 == 0 ? 0xb45933 : 0xf3944b, 0, 0.49f * j * h, 0, 1.67f - j * 0.1f, 0.65f * h, 3.84f - j * 0.31f, 3 * j);
            break;
        case World.Sugar:
            for (int j = -2; j <= 2; j++)
                Boulder(j % 2 == 0 ? 0xff739d : 0xffb497, 0, 0, j * 1.43f, 1.65f, h + 0.44f * Mathf.Cos(j * 3), 1.34f);
            break;
        case World.Hollow:
            Boulder(0x304639, 0, 0, 0, 1.69f, h, 3.81f);
            for (int j = -2; j <= 2; j++)
                Slab(0x424559, 0, 0, j * 1.47f, 1.36f, h * 1.67f, 1.42f, 2 * j);
            break;
        }
    }

    private void Rosette(int c, float x, float y, float z, float height, int seed)
    {
        int first = m.VertexCount;
        for (int j = 0; j < 8; j++)
        {
            At(x, y, z, 0, seed * 41 + j * 137);
            float h = height * (j % 3 == 0 ? 1 : 0.57f + j * 0.031f);
            float d = height * (j % 3 == 0 ? 0.19f : 0.74f);
            Vector3 a = new(-h * 0.22f, h * 0.53f, d * 0.42f), b = new(h * 0.22f, h * 0.53f, d * 0.42f);
            Vector3 tip = new(0, h, d), ridge = new(0, h * 0.63f, d * 0.34f);
            Color leaf = RGB(c);
            m.Quad(Vector3.zero, a, tip, ridge, leaf * 0.52f, leaf, 0.13f);
            m.Quad(Vector3.zero, ridge, tip, b, leaf * 0.74f, leaf, 0.26f);
        }
        m.AnimateFrom(first, anchor.m13 + y * anchor.lossyScale.y, height, seed, 0.12f);
    }

    private void Fringe(int kind)
    {
        switch (fx.world)
        {
        case World.Alpine:
            Boulder(0xf1fdff, 0, 0, 0, 0.85f, 0.42f, 1.76f, 0, 0.43f);
            if (kind == 0 || kind == 3)
                Spruce(0, 0, 1.66f, kind);
            else
            {
                for (int i = 0; i < 3; i++)
                {
                    At(0, 0.26f, i * 0.42f, 16 - i * 19);
                    m.Lathe(5, RGB(0x59677d), RGB(0xc5d8ef), 0.44f, new(0.19f, 0), new(0.16f, 0.33f), new(0, i == 1 ? 1.06f : 0.63f));
                }
            }
            break;
        case World.Cove:
            if (kind % 2 == 0)
                Rosette(0x3d9274, 0, 0, 0, 0.87f, kind);
            else
            {
                for (int i = -1; i <= 1; i += 2)
                {
                    At(0, 0, i * 1.66f);
                    Turn(Wood, 6, 0, new(0.18f, 0), new(0.16f, 1.18f), new(0, 1.18f));
                    Turn(0xe49864, 6, 0, new(0.19f, 0.85f), new(0.19f, 1.03f));
                }
                Rod(0xefad6a, 0.053f, 0.053f, new(0, 0.97f, -1.66f), new(0, 0.58f, 0), new(0, 0.97f, 1.66f));
            }
            break;
        case World.Orbit:
            new OrbitalScenery(m, anchor).Shore(kind);
            break;
        case World.Sugar:
            if (kind == 0 || kind == 4)
            {
                for (int i = 0; i < 3; i++)
                    Slab(i == 1 ? 0xc83f68 : 0xffdc9a, 0, 0.18f * i, 0, 0.9f, 0.18f, 1.22f, 0, -4 * i);
                At(0, 0.71f, 0);
                Gem(0xe5325c, 0.29f, 0.32f, 0.38f);
            }
            else
                for (int j = -1; j <= 1; j++)
                    Boulder(j == 0          ? 0x45cbbf
                            : kind % 2 == 0 ? 0xe44088
                                            : 0xa770d9,
                            0, 0, j * 0.58f, 0.43f, 0.79f - j * j * 0.32f, 0.47f, 0, 0.17f);
            break;
        case World.Hollow:
            if (kind == 1 || kind == 3)
            {
                Pumpkin(0, 0, 0, 0.86f, kind);
                break;
            }
            Boulder(0x304738, 0, 0, 0, 0.77f, 0.35f, 1.27f);
            for (int i = 0; i < 3; i++)
            {
                float h = 0.43f + i * 0.18f;
                At(0, 0.23f, i * 0.24f);
                Turn(0xb29b79, 5, 0, new(0.083f, 0), new(0.083f, h));
                Stud(0xffb142, 0, 0.3f + h, i * 0.24f, 0.11f, 0.16f, 1);
            }
            break;
        case World.Reef:
            if (kind == 1 || kind == 4)
                Starfish(0, 0.12f, 0, 0.92f, kind * 0.72f);
            else
            {
                Rosette(0x50d7b2, 0, 0, 0, 1.13f, kind);
                for (int j = 0; j < 3; j++)
                    Stud(0xff8487, 0.21f * j, 0.21f + j * 0.18f, -0.33f, 0.14f, 0.16f, 0.8f);
            }
            break;
        case World.Fossil:
            if (kind % 2 == 0)
                Rosette(0xe39639, 0, 0, 0, 1.12f, kind);
            else
            {
                At(0, 0.23f, 0, 0, 0, 90);
                Turn(Bone, 6, 0.08f, new(0.31f, -0.93f), new(0.2f, -0.71f), new(0.14f, 0.68f), new(0.33f, 0.93f), new(0, 0.95f));
                Boulder(0xc36238, 0, 0, -0.51f, 0.56f, 0.4f, 0.48f);
            }
            break;
        case World.Bloom:
            if (kind == 2)
            {
                At(0, 0, 0);
                Turn(0x45b788, 6, 0.25f, new(0.29f, 0), new(0.12f, 0.64f));
                GemCap(0x9674ea, 0, 0.61f, 0, 0.73f);
            }
            else
            {
                Rosette(kind % 2 == 0 ? 0x41d6aa : 0x8cd54a, 0, 0, 0, 1.11f, kind);
                if (kind != 0)
                    for (int i = 0; i < 3; i++)
                        Stud(kind == 1 ? 0xff7bc0 : 0xffdc74, i * 0.25f - 0.25f, 0.42f + i * 0.19f, -0.39f, 0.12f, 0.17f, 0.73f);
            }
            break;
        }
    }

    private void Spruce(float x, float z, float h, int seed)
    {
        At(x, 0, z);
        Turn(0x5c4147, 6, 0, new(h * 0.066f, 0), new(h * 0.041f, h * 0.65f));
        for (int k = 0; k < 4; k++)
        {
            At(x, h * (0.13f + k * 0.18f), z, 0, k * 39 + seed * 16);
            float r = h * (0.32f - k * 0.052f);
            for (int j = 0; j < 12; j++)
            {
                Vector3 Rim(int i, float w, float lift)
                {
                    float a = i * Mathf.PI / 6;
                    float tip = i % 2 == 0 ? 1 : 0.71f;
                    return new(r * w * tip * Mathf.Sin(a), h * (lift + 0.04f * (i % 2) + 0.014f * Mathf.Cos(a * 3 + seed)),
                               r * w * tip * Mathf.Cos(a));
                }
                var fir = RGB(k % 2 == 0 ? 0x243341 : 0x324353);
                Vector3 a = Rim(j, 0.94f, 0.059f), b = Rim(j + 1, 0.94f, 0.059f);
                m.Quad(Rim(j, 1, 0), Rim(j + 1, 1, 0), b, a, fir, fir, 0.17f);
                var c = Rim(j, 0.72f, 0.135f);
                var d = Rim(j + 1, 0.72f, 0.135f);
                m.Quad(a, b, d, c, RGB(0x929fb3), RGB(Snow), 0.66f);
                m.Quad(c, d, Vector3.up * (h * 0.405f), Vector3.up * (h * 0.405f), RGB(0xe0e6f0), RGB(Snow), 0.78f);
            }
        }
    }

    private void AlpineScene(int kind)
    {
        if (kind == 3)
        {
            Boulder(0xc2e3f7, 0, 0, 0, 1.83f, 0.32f, 1.37f);
            At(0, 1.03f, 0);
            Gem(Snow, 1.02f, 1.02f, 0.42f);
            At(0, 2.39f, 0);
            Gem(Snow, 0.74f, 0.74f, 0.45f);
            At(0, 1.81f, 0, 6);
            Turn(0xd94141, 9, 0.24f, new(0.79f, 0), new(0.77f, 0.27f), new(0.48f, 0.31f));
            Slab(0xf24534, 0.43f, 1.24f, -0.82f, 0.31f, 0.78f, 0.13f, 8);
            At(0, 2.87f, 0, -7);
            Turn(Ink, 9, 0, new(0.88f, 0), new(0.88f, 0.12f), new(0.56f, 0.13f), new(0.54f, 0.86f), new(0, 0.88f));
            Turn(0xe0473e, 9, 0.26f, new(0.57f, 0.21f), new(0.57f, 0.39f));
            for (int s = -1; s <= 1; s += 2)
            {
                Stud(Ink, s * 0.26f, 2.58f, -0.63f, 0.103f, 0.119f);
                Rod(Wood, 0.084f, 0.049f, new(s * 0.68f, 1.36f, 0), new(s * 1.25f, 1.71f, 0), new(s * 1.64f, 2.33f, 0));
                Rod(Wood, 0.066f, 0.032f, new(s * 1.37f, 1.91f, 0), new(s * 1.86f, 2, 0));
            }
            At(0, 2.36f, -0.58f, 0, 0, -90);
            Turn(0xff7026, 7, 0.26f, new(0.14f, 0), new(0, 0.76f));
            for (int j = 0; j < 3; j++)
                Stud(Ink, 0, 0.74f + 0.32f * j, -0.99f, 0.11f, 0.11f);
        }
        else if (kind == 4)
        {
            for (int i = -1; i <= 1; i++)
            {
                Slab(0x754839, i * 1.31f, 0, 0, 0.21f, 1.57f, 0.21f);
                Slab(Snow, i * 1.31f, 1.54f, 0, 0.29f, 0.19f, 0.29f);
            }
            for (int j = 0; j < 2; j++)
                Slab(0xb26d40, 0, 0.38f + j * 0.71f, 0, 3.21f, 0.19f, 0.14f);
            Slab(Snow, 0, 1.26f, 0, 3.23f, 0.12f, 0.22f);
            Slab(0x713939, -0.42f, 0, 0, 0.22f, 2.84f, 0.23f);
            for (int j = 0; j < 2; j++)
            {
                Slab(j == 0 ? 0x157a91 : 0xca4333, -0.42f, 1.66f + j * 0.56f, -0.16f, 1.77f, 0.47f, 0.13f, 3 - j * 6);
                for (int s = -1; s <= 1; s += 2)
                    Slab(Snow, -0.57f + 0.24f * j, 1.84f + j * 0.56f + s * 0.058f, -0.24f, 0.43f, 0.085f, 0.04f, s * (j == 0 ? 23 : -23));
            }
            Boulder(0xf1faff, 0.87f, 0, -0.43f, 1, 0.47f, 0.72f, 0, 0.32f);
        }
        else if (kind == 5)
        {
            for (int i = 0; i < 3; i++)
                for (int j = 0; j < 5 - i; j++)
                {
                    At((j - (4 - i) * 0.5f) * 0.49f, 0.27f + 0.44f * i, 0, 0, 0, 90);
                    Turn(0x7d4436, 7, 0, new(0.25f, -0.79f), new(0.25f, 0.82f));
                    Turn(0xe3a360, 7, 0.13f, new(0, -0.8f), new(0.21f, -0.8f));
                    Turn(0x9b603c, 7, 0, new(0, -0.81f), new(0.096f, -0.81f));
                }
            for (int s = -1; s <= 1; s += 2)
                Slab(Wood, s * 1.36f, 0, 0, 0.16f, 1.76f, 0.29f);
            Slab(0x493947, 0, 1.64f, 0, 3.38f, 0.23f, 2.36f);
            Slab(Snow, 0, 1.84f, 0, 3.41f, 0.21f, 2.38f, 0, 0, 0.36f);
        }
        else if (kind == 6)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                Rod(0x492e36, 0.081f, 0.087f, new(s * 0.61f, 0.11f, 1.6f), new(s * 0.61f, 0.11f, -1.3f), new(s * 0.61f, 0.28f, -1.69f),
                    new(s * 0.61f, 0.63f, -1.87f));
                for (int j = -1; j <= 1; j += 2)
                    Slab(Wood, s * 0.61f, 0.1f, 0.86f * j, 0.12f, 0.38f, 0.12f);
            }
            for (int j = 0; j < 6; j++)
                Slab(0xdc6736, 0, 0.48f, -1.11f + 0.45f * j, 1.51f, 0.16f, 0.39f);
            Slab(0xe03f48, 0, 0.64f, 0.31f, 1.12f, 0.92f, 1.03f);
            Slab(Gold, 0, 0.64f, 0.31f, 0.19f, 0.94f, 1.05f);
            Slab(Gold, 0, 1.02f, 0.31f, 1.15f, 0.16f, 1.06f);
            Spruce(1.32f, 1.15f, 3.12f, 4);
        }
        else
        {
            Spruce(-1.24f, 0.73f, 3.92f, 3);
            Spruce(1.31f, 1.16f, 4.89f, 5);
            Rod(0x7a4035, 0.13f, 0.13f, new(-1.2f, 2.67f, 0), new(0, 2, 0), new(1.35f, 2.71f, 0));
            for (int j = -2; j <= 2; j++)
            {
                float h = 1.95f + Mathf.Abs(j) * 0.24f;
                At(j * 0.5f, h - 0.32f, 0);
                Gem(j % 2 == 0 ? 0xff9e29 : 0xffdd75, 0.16f, 0.22f, 1);
                Slab(Ink, j * 0.5f, h - 0.13f, 0, 0.17f, 0.25f, 0.16f);
            }
        }
    }

    private void Wharf(int kind)
    {
        for (int i = -3; i <= 3; i++)
            Slab(i % 2 == 0 ? 0xaa623a : 0x8b4832, 0, 0.23f, i * 0.53f, 3.62f, 0.21f, 0.49f);
        for (int s = -1; s <= 1; s += 2)
        {
            Slab(0x64333a, s * 1.34f, 0, 0, 0.31f, 0.31f, 3.79f);
            for (int j = -1; j <= 1; j += 2)
            {
                At(s * 1.61f, 0, j * 1.6f);
                Turn(0x683239, 7, 0, new(0.18f, 0), new(0.18f, 0.91f), new(0, 0.91f));
                Turn(0xe5a263, 7, 0, new(0.2f, 0.61f), new(0.2f, 0.79f));
            }
        }
        if (kind == 3)
        {
            for (int j = 0; j < 3; j++)
                Crate(j == 2 ? 0.21f : j * 1.39f - 0.68f, j == 2 ? 1.83f : 0.45f, 0.17f, 1.34f, 0xae6136, 0x653139);
        }
        else if (kind == 4)
        {
            Slab(0x794033, -0.86f, 0.44f, 0.16f, 0.36f, 4.02f, 0.44f);
            Slab(0xc47842, 0.07f, 3.94f, 0.16f, 3.32f, 0.31f, 0.37f, 8);
            Rod(0xb56c3e, 0.13f, 0.13f, new(-0.86f, 2.12f, 0.15f), new(0.69f, 4.06f, 0.15f));
            At(1.01f, 4.29f, 0.13f);
            Loop(Gold, 0.29f, 0.078f, 0.18f, 10);
            Rod(0xf5bb69, 0.045f, 0.045f, new(1.01f, 4.37f, 0.17f), new(1.01f, 2.56f, 0.17f));
            Crate(1.01f, 1.37f, 0.17f, 1.19f, 0xc98145, 0x704135);
            for (int s = -1; s <= 1; s += 2)
                Rod(0xffbf63, 0.039f, 0.039f, new(1.01f, 2.9f, 0.15f), new(1.01f + s * 0.51f, 2.11f, -0.51f));
        }
        else if (kind == 5)
        {
            Slab(0x6b3333, 0, 0.44f, 0.1f, 2.38f, 0.93f, 1.42f);
            Slab(0x331e2f, 0, 1.37f, 0.1f, 2.36f, 0.055f, 1.4f);
            Slab(0xb97140, 0, 1.39f, 0.73f, 2.37f, 1.11f, 0.22f);
            Slab(Gold, 0, 1.23f, 0.1f, 2.46f, 0.13f, 1.47f);
            for (int s = -1; s <= 1; s += 2)
                Slab(Gold, s * 0.87f, 0.46f, 0.11f, 0.14f, 0.81f, 1.52f);
            for (int j = 0; j < 16; j++)
            {
                float x = 0.41f * (j % 5 - 2), y = 1.39f + 0.18f * Mathf.Sin(1.19f * j);
                At(x, y, 0.34f - j / 5 * 0.25f, 12 * Mathf.Cos(j * 2));
                Turn(0xffc227, 6, 0.66f, new(0.23f, 0), new(0.23f, 0.17f), new(0, 0.17f));
            }
            for (int j = -1; j <= 1; j++)
            {
                At(0.56f * j, 1.83f, -0.12f, j * 23);
                Gem(j == 0 ? 0x32f7e2 : 0xe84684, 0.23f, 0.34f, 0.72f);
            }
        }
        else if (kind == 6)
        {
            Slab(Wood, 0, 0.41f, 0.54f, 0.28f, 3.65f, 0.28f);
            Slab(0xa56342, 0, 3.81f, 0.42f, 3.13f, 0.21f, 0.31f);
            At(0, 3.24f, 0);
            Loop(0xc59854, 0.36f, 0.094f, 0.23f, 11);
            Rod(0xd8a566, 0.139f, 0.139f, new(0, 2.94f, 0), new(0, 0.92f, 0));
            Rod(0xb38564, 0.13f, 0.16f, new(-1.19f, 1.73f, 0), new(-0.84f, 1.21f, 0), new(0, 0.94f, 0), new(0.84f, 1.21f, 0),
                new(1.19f, 1.73f, 0));
            Slab(0xe7b56d, 0, 2.48f, 0, 1.49f, 0.21f, 0.25f);
            for (int i = -1; i <= 1; i += 2)
                Stud(Gold, i * 1.16f, 1.8f, 0, 0.21f, 0.32f, 0.35f);
        }
        else
        {
            for (int j = -1; j <= 1; j += 2)
                Slab(Wood, 1.27f * j, 0.4f, 0.12f, 0.19f, 3.28f, 0.21f);
            Slab(0xe39352, 0, 3.5f, 0.1f, 3.21f, 0.18f, 0.17f);
            for (int j = 0; j < 7; j++)
            {
                float x = -1.38f + 0.4f * j;
                Color c = RGB(j % 2 == 0 ? 0xc53345 : 0xffd89b);
                At(x, 3.53f, 0);
                m.Quad(new(0, 0, 0), new(0, -1.03f, -1.05f), new(0.4f, -1.03f, -1.05f), new(0.4f, 0, 0), c, c, 0, -0.42f);
                m.Quad(new(0, 0, 0), new(0, -0.92f, 1.09f), new(0.4f, -0.92f, 1.09f), new(0.4f, 0, 0), c, c, 0, -0.45f);
            }
            Crate(0, 0.45f, 0.1f, 1.17f, 0xbf7a3f, 0x733829);
            At(0.87f, 2.21f, -0.31f);
            Gem(0xffac36, 0.21f, 0.33f, 1);
            Rod(0x592f33, 0.031f, 0.031f, new(0.87f, 3.5f, 0), new(0.87f, 2.54f, -0.31f));
        }
    }

    private void Habitat(int kind)
    {
        const int green = 0xbcf549, teal = 0x32d9c5, violet = 0xb863dc;
        Boulder(0x29735a, 0, 0, 0, 1.82f, 0.67f, 1.68f);
        if (kind == 3)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                float h = s < 0 ? 1 : 0.74f, x = 0.77f * s;
                int start = m.VertexCount;
                At(x, 0.44f, 0);
                m.Lathe(8, RGB(0x1a786c), RGB(s < 0 ? green : teal), 0.21f, new(0.47f, 0), new(0.59f, h), new(0.46f, h * 1.57f),
                        new(0, h * 1.83f));
                At(x, 0.47f + h * 1.39f, 0, s * 16);
                Turn(0x91288c, 8, 0.27f, new(0, 0), new(0.79f, 0.14f), new(0.36f, 0.53f), new(0, 0.61f));
                Turn(0xff91e8, 8, 0.71f, new(0.79f, 0.12f), new(0.75f, 0.19f));
                for (int k = -1; k <= 1; k += 2)
                {
                    At(x + 0.22f * k, 0.41f + 1.08f * h, -0.5f);
                    Gem(Ink, 0.126f, 0.2f);
                    Stud(Snow, x + 0.22f * k - 0.02f, 0.48f + 1.08f * h, -0.61f, 0.05f, 0.053f, 0.97f);
                    Rod(teal, 0.086f, 0.05f, new(x + k * 0.36f, 0.84f, 0), new(x + k * 0.64f, 1.22f, 0));
                }
                m.AnimateFrom(start, 0.46f, 1.63f, s * 2.7f, 0.11f, 0.086f);
            }
        }
        else if (kind == 4)
        {
            At(0, 0.51f, 0);
            Turn(0x244153, 9, 0, new(1.16f, 0), new(1.23f, 0.33f), new(0.94f, 0.55f), new(0.91f, 2.48f), new(1.21f, 2.81f), new(0, 3.36f));
            Turn(teal, 9, 0.6f, new(0.93f, 0.64f), new(1.05f, 1.61f), new(0.96f, 2.31f));
            Turn(green, 9, 1, new(1.25f, 0.26f), new(1.25f, 0.38f));
            for (int j = 0; j < 5; j++)
            {
                float a = j * 1.257f;
                Rod(0x70488b, 0.16f, 0.097f, new(1.42f * Mathf.Sin(a), 0.13f, 1.42f * Mathf.Cos(a)),
                    new(1.26f * Mathf.Sin(a), 1.55f, 1.26f * Mathf.Cos(a)), new(1.01f * Mathf.Sin(a), 3.34f, 1.01f * Mathf.Cos(a)));
            }
            At(0, 3.96f, 0);
            Gem(green, 0.39f, 0.61f, 0.83f);
        }
        else if (kind == 5)
        {
            for (int j = -1; j <= 1; j++)
            {
                float h = j == 0 ? 3.91f : 2.48f;
                int start = m.VertexCount;
                Rod(0x45ad79, 0.23f, 0.095f, new(j * 0.36f, 0.28f, 0), new(j * 0.79f, h * 0.59f, 0.32f), new(j * 1.24f, h, -0.09f));
                At(j * 1.24f, h, 0, -j * 27);
                Turn(violet, 8, 0.39f, new(0.16f, -0.38f), new(0.55f, 0.16f), new(0.64f, 0.64f), new(0.27f, 0.39f), new(0, 0.27f));
                Turn(0xff95d6, 8, 0.81f, new(0.66f, 0.56f), new(0.65f, 0.69f));
                for (int s = -1; s <= 1; s += 2)
                    Stud(green, j * 1.24f + s * 0.23f, h + 0.91f, -0.04f, 0.089f, 0.18f, 1);
                m.AnimateFrom(start, 0.54f, h, j * 2 + 1, 0.24f, 0.12f, 0.21f);
            }
        }
        else if (kind == 6)
        {
            int start = m.VertexCount;
            At(0, 0, 0, 7);
            Turn(0x28575b, 7, 0, new(0.68f, 0), new(0.37f, 2.72f), new(0.88f, 3.18f));
            Turn(0x3a7a85, 11, 0.19f, new(0.31f, 3.06f), new(1.99f, 3.21f), new(1.33f, 3.75f), new(0, 4.19f));
            Turn(0x64ffe1, 11, 0.9f, new(1.99f, 3.13f), new(2.01f, 3.26f));
            for (int i = -2; i <= 2; i++)
            {
                float x = i * 0.58f;
                Rod(0x38a78a, 0.042f, 0.043f, new(x, 3.23f, -0.96f), new(x + 0.19f, 2.68f, -1.06f), new(x, 1.98f + i * 0.18f, -1.04f));
                Stud(0x81ffe4, x, 1.91f + i * 0.18f, -1.04f, 0.11f, 0.2f, 1);
            }
            m.AnimateFrom(start, 0.57f, 3.75f, 1.42f, 0.18f, 0.17f, 0.22f);
        }
        else
        {
            for (int s = -1; s <= 1; s += 2)
            {
                Rosette(0x80c34d, s * 0.72f, 0.54f, 0, 1.64f, 3 + s);
                int start = m.VertexCount;
                Rod(0x669c4e, 0.22f, 0.13f, new(0, 0.46f, 0), new(s * 1.32f, 1.66f, 0), new(s * 1.39f, 2.79f, 0), new(s * 0.83f, 3.49f, 0),
                    new(s * 0.47f, 2.88f, 0));
                At(s * 0.47f, 2.76f, 0);
                Gem(0xff8c7a, 0.24f, 0.38f, 0.81f);
                m.AnimateFrom(start, 0.66f, 2.93f, s, 0.12f, 0.12f, 0.34f);
            }
        }
    }

    private void GemCap(int color, float x, float y, float z, float r)
    {
        At(x, y, z);
        Turn(color, 8, 0.28f, new(0, 0), new(r, 0.07f), new(r * 0.81f, 0.29f), new(0, 0.43f));
        Turn(0xc9ff72, 8, 0.77f, new(r, 0.07f), new(r, 0.13f));
    }

    private void Starfish(float x, float y, float z, float r, float angle)
    {
        At(x, y, z, 0, angle * 36, -11);
        Vector3 tip = new(0, r * 0.27f, 0);
        Vector3 P(int i)
        {
            float a = Mathf.PI * i / 5, radius = i % 2 == 0 ? r : r * 0.37f;
            return new(radius * Mathf.Cos(a), 0, radius * Mathf.Sin(a));
        }
        for (int i = 0; i < 10; i++)
        {
            Color c = RGB(i % 2 == 0 ? 0xff7356 : 0xffba44);
            m.Quad(P(i), P(i + 1), tip, tip, c, c, 0.42f);
        }
    }

    private void TidePool(int kind)
    {
        const int coral = 0xf96f71, cream = 0xffdda0, blue = 0x265e7a;
        Boulder(blue, 0, 0, 0, 1.97f, 0.53f, 1.72f);
        if (kind == 3)
        {
            // Hinged scallop with a fluted shell and pearl.
            for (int i = -5; i <= 5; i++)
            {
                float a = i * 0.21f;
                At(0, 0.53f, 0.39f, i * 12, 0, 14);
                float h = 2.28f - 0.39f * Mathf.Abs(a);
                m.Lathe(5, RGB(0xa33972), RGB(i % 2 == 0 ? 0xff9277 : 0xffb58e), 0.39f, new(0.051f, 0), new(0.27f, h * 0.82f), new(0.18f, h),
                        new(0, h + 0.066f));
                At(0, 0.44f, 0.39f, 0, -i * 12, -79);
                Turn(i % 2 == 0 ? coral : cream, 5, 0.22f, new(0.07f, 0), new(0.24f, 1.63f), new(0, 1.94f));
            }
            At(0, 1.34f, -0.64f);
            m.Ball(0.69f, RGB(0x6ddde6), RGB(0xfffff1), 0.87f, 10);
            Stud(Snow, -0.21f, 1.64f, -1.21f, 0.16f, 0.17f, 0.95f);
        }
        else if (kind == 4)
        {
            for (int i = -3; i <= 3; i++)
            {
                int start = m.VertexCount;
                float h = 2.88f + Mathf.Sin(3.61f * i), x = i * 0.41f, z = i % 2 * 0.59f;
                for (int j = 0; j < 5; j++)
                {
                    Vector3 P(int n, float side)
                    {
                        float k = n / 5f, w = 0.17f * Mathf.Sin(0.17f + 2.96f * k);
                        return new(x + 0.18f * Mathf.Sin(i + 5 * k) + side * w, 0.3f + h * k, z + side * w * 0.41f);
                    }
                    m.at = anchor;
                    var c = RGB(i % 2 == 0 ? 0x33bd8d : 0x6ddc92);
                    m.Quad(P(j, -1), P(j + 1, -1), P(j + 1, 1), P(j, 1), c * 0.86f, c, 0.18f);
                }
                m.AnimateFrom(start, 0.28f, h, i * 0.57f + 3.1f, 0.34f, 0, 0.22f);
            }
            Starfish(-0.37f, 0.39f, -1.36f, 0.75f, 0.7f);
        }
        else if (kind == 5)
        {
            At(0, 0, 0, 12);
            Turn(0x364b80, 7, 0, new(0.87f, 0), new(0.76f, 1.96f), new(0.2f, 3.61f));
            for (int i = 0; i < 6; i++)
            {
                float x = (i % 2 == 0 ? -1 : 1) * (0.81f - i * 0.068f);
                At(x - 0.09f * i, 0.63f + i * 0.49f, -0.29f, 11 * Mathf.Sin(i * 3.84f));
                float w = 1.42f - i * 0.11f;
                Turn(i % 2 == 0 ? 0xf45975 : 0xef7041, 9, 0.21f, new(0.31f, 0), new(w, 0.34f), new(w, 0.47f), new(0, 0.39f));
                Turn(cream, 9, 0.28f, new(w + 0.01f, 0.38f), new(w + 0.01f, 0.46f));
            }
        }
        else if (kind == 6)
        {
            // Broken boat: spaced ribs stick up through the slumped deck.
            At(0, 0.2f, 0, -12);
            m.at *= Matrix4x4.Scale(new(1.8f, 1, 1));
            Turn(0x794849, 8, 0, new(0.66f, -0.23f), new(1.12f, 1.07f), new(0.94f, 1.07f), new(0.64f, 0.56f), new(0, 0.56f));
            Turn(0xb87d56, 8, 0, new(1.06f, 0.82f), new(1.11f, 0.94f));
            for (int i = -2; i <= 2; i++)
                Rod(0xd59468, 0.088f, 0.062f, new(i * 0.63f, 0.22f, -0.53f), new(i * 0.68f, 1.68f - i * 0.12f, -0.91f));
            Rod(0x633c41, 0.147f, 0.091f, new(0, 0.32f, 0), new(1.32f, 3.78f, 0.17f));
            Rod(0xad7655, 0.096f, 0.078f, new(-0.33f, 3.08f, 0), new(1.86f, 2.31f, 0));
            for (int i = 0; i < 4; i++)
                Stud(cream, -0.79f + i * 0.38f, 1.13f, -1.14f, 0.17f, 0.16f, 0.4f);
            Rosette(0x3ec89a, -1.03f, 0.23f, -1.26f, 1.12f, 5);
        }
        else
        {
            for (int k = 0; k < 3; k++)
            {
                float y = k * 0.51f;
                Slab(k % 2 == 0 ? 0x458c9f : 0x2c647c, 0, y, 0, 3.65f - k * 0.28f, 0.52f, 2.01f - k * 0.19f);
                Slab(0x84d5d1, 0, y + 0.36f, 0, 3.76f - k * 0.28f, 0.11f, 2.06f - k * 0.19f);
            }
            At(0, 2.53f, 0);
            Loop(cream, 0.96f, 0.086f, 0.51f, 13);
            At(0, 2.53f, 0);
            Gem(0x67fbea, 0.44f, 0.72f, 0.94f);
            for (int s = -1; s <= 1; s += 2)
            {
                At(1.23f * s, 1.54f, 0);
                Turn(0x297987, 6, 0, new(0.29f, 0), new(0.11f, 1.21f), new(0, 1.61f));
            }
        }
    }

    private void Excavation(int kind)
    {
        const int canvas = 0xf6ca80, hide = 0xab572e, rock = 0xb75d34;
        if (kind == 3)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                At(0, 0, 0);
                m.Quad(new(0, 2.81f, -1.33f), new(s * 1.94f, 0, -1.33f), new(s * 1.94f, 0, 1.41f), new(0, 2.81f, 1.41f), RGB(canvas),
                       RGB(0xef993c), 0.16f);
                m.Quad(new(0, 2.81f, -1.36f), new(s * 1.89f, 0, -1.36f), new(s * 0.72f, 0, -1.61f), new(0, 2.38f, -1.41f), RGB(0xcd6940),
                       RGB(canvas), 0.19f);
                m.Quad(new(0, 2.78f, 1.39f), new(s * 1.89f, 0, 1.39f), new(0, 0, 1.39f), new(0, 0, 1.39f), RGB(0x693435), RGB(hide), 0);
                Rod(Wood, 0.081f, 0.081f, new(s * 1.88f, 0, -1.41f), new(-s * 0.16f, 3.11f, -1.41f));
                Rod(0xd6a266, 0.027f, 0.027f, new(0, 2.85f, -1.43f), new(s * 1.44f, 0, -2.11f));
                Slab(Wood, 1.93f * s, 0, -1.41f, 0.122f, 0.61f, 0.13f);
            }
            At(0, 1.62f, -1.13f);
            Gem(0xffaf39, 0.21f, 0.34f, 0.97f);
            Rod(Wood, 0.051f, 0.048f, new(0, 1.89f, -1.13f), new(0, 2.78f, -1.13f));
            Crate(0.81f, 0, -1.98f, 0.83f, 0xde8643, 0x80412e);
        }
        else if (kind == 4)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                At(s * 1.36f, 0, 0, s * 7);
                for (int i = 0; i < 5; i++)
                    Turn(i % 2 == 0 ? rock : 0xe48443, 7, 0, new(0.86f, i * 0.61f), new(0.78f, 0.5f + i * 0.61f), new(0.91f, 0.63f + i * 0.61f));
            }
            Boulder(0xdf7940, 0, 3.08f, 0, 2.11f, 0.87f, 1.16f, -6);
            Boulder(0xfbb363, 0, 3.64f, 0, 1.74f, 0.29f, 0.94f, -6);
            Rosette(0x819548, 1.23f, 0, -1.17f, 1.09f, 9);
        }
        else if (kind == 5)
        {
            Boulder(0xc5693b, 0, 0, 0, 1.91f, 1, 2);
            Rod(Bone, 0.22f, 0.13f, new(-1.63f, 1.2f, 0.4f), new(0, 1.54f, -0.36f), new(1.67f, 1.22f, 0.42f));
            for (int i = -2; i <= 2; i++)
            {
                float x = i * 0.66f, h = 1.48f - 0.086f * i * i;
                At(x, h, 0, -14 * i);
                Gem(0xffdea3, 0.46f, 0.52f);
                Rod(0xffe6b7, 0.21f, 0.019f, new(x, h, 0), new(x + 0.16f * i, h + 1.04f, 0.41f));
                Rod(Bone, 0.154f, 0.069f, new(x, h, 0), new(x, 0.94f, -1.07f), new(x, 0, -1.51f));
            }
        }
        else if (kind == 6)
        {
            Crate(-0.71f, 0, 0, 1.41f, 0xc88142, 0x88422b);
            Crate(0.59f, 0, -0.68f, 1.06f, 0xd49550, 0x823a2d);
            for (int i = 0; i < 3; i++)
            {
                float a = i * 2.094f;
                Rod(0x693638, 0.083f, 0.083f, new(0.87f + 0.93f * Mathf.Sin(a), 0, 0.64f + Mathf.Cos(a)), new(0.87f, 2.07f, 0.64f));
            }
            At(0.87f, 2.08f, 0.64f, 0, -46, 90);
            Turn(0x724036, 8, 0, new(0.33f, -0.68f), new(0.26f, 0.66f));
            Turn(0x79e5ef, 8, 0.77f, new(0, -0.68f), new(0.31f, -0.68f));
            Turn(Gold, 8, 0.13f, new(0.35f, -0.62f), new(0.35f, -0.46f));
            At(-0.73f, 1.75f, 0);
            Gem(0xffaf39, 0.26f, 0.36f, 0.94f);
        }
        else
        {
            for (int s = -1; s <= 1; s += 2)
            {
                float h = s < 0 ? 3.79f : 2.64f;
                Slab(Wood, s * 0.97f, 0, 0, 0.17f, h, 0.18f);
                Stud(0xf2d873, s * 0.97f, h + 0.06f, 0, 0.15f, 0.19f);
                At(s * 0.97f, h - 0.22f, 0);
                Color cloth = RGB(s > 0 ? 0xe65932 : 0x20827f);
                m.Quad(new(0, 0, 0), new(1.33f, -0.31f, 0), new(1.39f, -0.68f, 0), new(0, -0.92f, 0), cloth, cloth, 0, -1);
            }
            At(0, 0.91f, 0);
            Loop(0xc96b35, 0.91f, 0.16f, 0, 12);
            for (int i = 0; i < 4; i++)
            {
                float a = i * 0.785f;
                Vector3 r = new(Mathf.Cos(a) * 0.91f, Mathf.Sin(a) * 0.91f, 0), o = new(0, 0.91f, 0);
                Rod(0x813926, 0.066f, 0.066f, o - r, o + r);
            }
            Stud(Gold, 0, 0.91f, -0.07f, 0.21f, 0.25f, 0.22f);
        }
    }

    private void Patisserie(int kind)
    {
        const int cream = 0xffefd0, berry = 0xe63171, jam = 0x9e295a, mint = 0x25c4ae;
        if (kind == 3)
        {
            // A wedge with a scalloped edge, cut face, alternating sponge and jam.
            Vector3 Edge(int j, float h)
            {
                float a = (j - 4) * 0.21f;
                return j < 0 ? new(-1.52f, h, 0) : new(-1.52f + 3.22f * Mathf.Cos(a), h, 2.36f * Mathf.Sin(a));
            }
            At(0, 0, 0, 0, 14);
            for (int layer = 0; layer < 7; layer++)
            {
                float y = layer * 0.29f, top = y + 0.29f;
                Color c = RGB(layer == 6 ? cream : layer % 3 == 0 ? 0xec9d51 : layer % 3 == 1 ? berry : 0xffdfa2);
                for (int i = 0; i < 8; i++)
                {
                    m.Quad(Edge(i, y), Edge(i + 1, y), Edge(i + 1, top), Edge(i, top), c * 0.83f, c, 0.25f);
                    if (layer == 6)
                        m.Quad(Edge(i, top), Edge(i + 1, top), Edge(-1, top), Edge(-1, top), c, c, 0.32f);
                }
                m.Quad(Edge(-1, y), Edge(0, y), Edge(0, top), Edge(-1, top), c, c, 0.28f);
                m.Quad(Edge(8, y), Edge(-1, y), Edge(-1, top), Edge(8, top), c, c, 0.28f);
            }
            var cake = m.at;
            for (int i = 0; i < 8; i++)
            {
                m.at = cake * Matrix4x4.Translate(Edge(i, 1.82f));
                Gem(cream, 0.21f, i % 2 == 0 ? 0.39f : 0.23f, 0.32f);
            }
            At(0, 2.42f, 0);
            Gem(berry, 0.49f, 0.48f, 0.37f);
            Rod(0x429364, 0.066f, 0.04f, new(0, 2.71f, 0), new(0.11f, 3.17f, 0), new(0.43f, 3.31f, 0));
            Stud(Snow, -0.16f, 2.61f, -0.42f, 0.11f, 0.13f, 1);
        }
        else if (kind == 4)
        {
            for (int i = 0; i < 2; i++)
            {
                float y = 0.61f + i * 1.13f;
                At(0, y, 0, 0, i * 29);
                Gem(i == 0 ? berry : mint, 0.88f, 0.72f, 0.27f);
                for (int s = -1; s <= 1; s += 2)
                {
                    At(0.64f * s, y, 0, -s * 90);
                    Turn(cream, 8, 0.27f, new(0.31f, 0), new(0.22f, 0.28f), new(0.62f, 1.06f), new(0, 0.89f));
                    for (int k = 0; k < 4; k++)
                    {
                        float a = k * 1.57f;
                        m.Tube(3, 0.04f, 0.12f, RGB(0xffb44f), RGB(i == 0 ? berry : mint), 0.43f,
                               new(0.23f * Mathf.Cos(a), 0.21f, 0.23f * Mathf.Sin(a)), new(0.58f * Mathf.Cos(a), 1.04f, 0.58f * Mathf.Sin(a)));
                    }
                    Turn(Gold, 7, 0.42f, new(0.29f, 0.18f), new(0.28f, 0.31f));
                }
                Stud(Snow, 0.21f, y + 0.27f, -0.73f, 0.13f, 0.16f, 1);
            }
        }
        else if (kind == 5)
        {
            Slab(0xf7aa5e, 0, 0, 0, 3.14f, 2.31f, 2.52f);
            Slab(cream, 0, 0, 0, 3.34f, 0.28f, 2.66f);
            for (int s = -1; s <= 1; s += 2)
            {
                Slab(jam, s * 0.88f, 2.61f, 0, 2.36f, 0.29f, 3.01f, -s * 36);
                Slab(0xff72ae, s * 0.88f, 2.8f, 0, 2.43f, 0.31f, 3.09f, -s * 36, 0, 0.2f);
                At(0, 0, 1.28f * s);
                m.Quad(new(-1.61f, 2.27f, 0), new(1.61f, 2.27f, 0), new(0, 3.57f, 0), new(0, 3.57f, 0), RGB(berry), RGB(0xff9ea9), 0.27f);
                Slab(jam, s * 0.98f, 0.89f, -1.31f, 0.68f, 0.88f, 0.12f);
                Slab(0xffe992, s * 0.98f, 0.99f, -1.39f, 0.49f, 0.66f, 0.08f, 0, 0, 0.88f);
                Slab(cream, s * 0.98f, 0.79f, -1.4f, 0.87f, 0.13f, 0.26f);
                for (int i = 0; i < 8; i++)
                {
                    At(s * 1.46f, i * 0.29f, -1.29f);
                    Turn(i % 2 == 0 ? cream : berry, 6, 0.24f, new(0.16f, 0), new(0.16f, 0.29f));
                }
            }
            for (int i = -4; i <= 4; i++)
            {
                At(0.44f * i, 3.51f - 0.31f * Mathf.Abs(i), -1.53f);
                Gem(cream, 0.33f, 0.34f + 0.13f * Mathf.Cos(i * 3), 0.43f);
            }
            Slab(mint, 0, 0.21f, -1.36f, 0.86f, 1.33f, 0.19f);
            At(0, 1.54f, -1.32f);
            Gem(mint, 0.43f, 0.47f, 0.19f);
            Stud(Gold, 0.22f, 0.87f, -1.5f, 0.091f, 0.11f, 0.66f);
            At(0, 3.68f, 0);
            Gem(berry, 0.36f, 0.44f, 0.27f);
        }
        else if (kind == 6)
        {
            for (int k = 0; k < 3; k++)
            {
                float r = 1.39f - k * 0.23f;
                At(0, k * 0.89f, 0, k * 3);
                int c = k == 0 ? mint : k == 1 ? berry : 0xffad56;
                Turn(c, 12, 0.17f, new(r * 0.79f, 0), new(r, 0.26f), new(r, 0.36f));
                Turn(cream, 12, 0.34f, new(r * 0.97f, 0.36f), new(r * 0.97f, 0.58f));
                Turn(c, 12, 0.18f, new(r, 0.58f), new(r * 0.94f, 0.74f), new(r * 0.77f, 0.91f), new(0, 0.91f));
            }
            for (int j = -1; j <= 1; j += 2)
            {
                At(j * 0.49f, 2.84f, 0);
                Loop(jam, 0.45f, 0.105f, 0.22f, 10);
            }
            Stud(berry, 0, 2.79f, -0.13f, 0.24f, 0.28f);
        }
        else
        {
            for (int i = -1; i <= 1; i++)
            {
                Slab(0xbf683a, 1.37f * i, 0, 0, 0.47f, 2.41f, 0.47f);
                for (int j = 0; j < 5; j++)
                    Slab(0xffbd78, 1.37f * i, 0.13f + 0.45f * j, -0.26f, 0.59f, 0.09f, 0.09f, 31);
                At(1.37f * i, 2.42f, 0);
                Gem(i == 0 ? berry : mint, 0.36f, 0.38f, 0.43f);
            }
            for (int j = 0; j < 2; j++)
                Slab(cream, 0, 0.55f + j * 0.91f, 0, 3.49f, 0.25f, 0.19f);
            Boulder(0xf26795, 0, 0, -0.62f, 1.46f, 0.52f, 0.72f);
            for (int i = -2; i <= 2; i++)
                Slab(i % 2 == 0 ? 0xffdf56 : mint, i * 0.39f, 0.45f, -0.91f, 0.11f, 0.26f, 0.11f, 41 * i);
        }
    }

    private void Pumpkin(float x, float y, float z, float r, int expression)
    {
        var frame = anchor;
        anchor *= Matrix4x4.TRS(new(x, y, z), Quaternion.Euler(0, expression * 11 - 11, 0), Vector3.one * r);
        int start = m.VertexCount;
        for (int j = 0; j < 8; j++)
        {
            float a = j * 0.7854f;
            At(0.45f * Mathf.Sin(a), 0.74f, 0.45f * Mathf.Cos(a));
            Turn(j % 2 == 0 ? 0xe45714 : 0xc54212, 6, 0.21f, new(0.19f, -0.73f), new(0.43f, -0.32f), new(0.45f, 0.23f), new(0.24f, 0.67f),
                 new(0, 0.69f));
        }
        Rod(0x60814b, 0.117f, 0.081f, new(0, 1.27f, 0), new(0.12f, 1.66f, 0), new(0.32f, 1.71f, 0));
        for (int s = -1; s <= 1; s += 2)
        {
            At(0.31f * s, 0.85f, -0.82f, expression == 0 ? -s * 18 : s * 28);
            Gem(0xffd348, 0.149f, expression == 1 ? 0.19f : 0.098f, 1);
        }
        for (int i = -2; i <= 2; i++)
            Slab(0xffbf2e, 0.154f * i, 0.43f + i * i * (expression == 0 ? -0.02f : 0.04f), -0.826f, 0.129f, i % 2 == 0 ? 0.12f : 0.19f, 0.038f,
                 0, 0, 0.95f);
        m.AnimateFrom(start, 0, 1.33f, 2.23f * expression + x, 0, 0, 0.24f);
        anchor = frame;
    }

    private void Estate(int kind)
    {
        const int iron = 0x202338, ash = 0x526764, brass = 0xc18a43;
        if (kind == 3)
        {
            Pumpkin(0, 0, 0.16f, 1.41f, 1);
            Pumpkin(-1.23f, 0, -0.61f, 0.78f, 0);
            Pumpkin(1.14f, 0, -0.72f, 0.91f, 2);
        }
        else if (kind == 4)
        {
            for (int i = 0; i < 3; i++)
                Slab(i == 1 ? iron : ash, 0, i * 0.24f, 0, 3.88f - i * 0.32f, 0.26f, 2.87f - i * 0.17f);
            Slab(0x273a42, 0, 0.66f, 0, 3.01f, 2.31f, 2.16f);
            for (int s = -1; s <= 1; s += 2)
            {
                Slab(ash, 1.29f * s, 0.72f, -1.16f, 0.46f, 2.34f, 0.49f);
                Slab(0x667a73, s * 1.29f, 2.67f, -1.13f, 0.66f, 0.29f, 0.66f);
                Slab(iron, s * 0.83f, 3.27f, 0, 2.21f, 0.27f, 2.99f, -s * 33);
                Slab(0x413653, s * 0.83f, 3.51f, 0, 2.33f, 0.24f, 3.09f, -s * 33);
                At(0, 0, s * 1.11f);
                m.Quad(new(-1.54f, 2.93f, 0), new(1.54f, 2.93f, 0), new(0, 3.92f, 0), new(0, 3.92f, 0), RGB(ash), RGB(0x455366), 0);
            }
            Slab(0x0b1d28, 0, 0.72f, -1.17f, 1.61f, 1.61f, 0.14f);
            At(0, 2.27f, -1.17f, 0, 0, 90);
            Turn(0x0b1d28, 10, 0, new(0, -0.09f), new(0.81f, -0.08f), new(0.81f, 0.11f));
            for (int j = -2; j <= 2; j++)
                Slab(0x8bf692, j * 0.28f, 0.74f, -1.3f, 0.082f, 1.94f - j * j * 0.13f, 0.06f, 0, 0, 0.71f);
            At(0, 3.29f, -1.25f);
            Gem(brass, 0.24f, 0.29f, 0.32f);
            Pumpkin(-1.14f, 0.51f, -1.24f, 0.51f, 0);
        }
        else if (kind == 5)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                Slab(ash, s * 1.67f, 0, 0, 0.54f, 2.63f, 0.58f);
                Slab(iron, s * 1.67f, 2.43f, 0, 0.84f, 0.24f, 0.87f);
                At(s * 1.67f, 3, 0);
                Gem(0xffb340, 0.36f, 0.59f, 1);
                At(s * 1.67f, 3.42f, 0);
                Turn(iron, 5, 0, new(0.49f, 0), new(0, 0.41f));
                At(s * 0.74f, 1.45f, 0);
                Loop(0x758274, 0.52f, 0.057f, 0.2f, 10);
            }
            for (int i = -3; i <= 3; i++)
            {
                float h = 2.07f + 0.089f * i * i;
                Slab(iron, 0.41f * i, 0, 0, 0.091f, h, 0.13f);
                Stud(brass, 0.41f * i, h, 0, 0.14f, 0.26f, 0.21f);
            }
            Slab(iron, 0, 0.49f, 0, 3.2f, 0.13f, 0.17f);
            Rod(ash, 0.072f, 0.072f, new(-1.64f, 2.81f, 0), new(0, 1.93f, 0), new(1.64f, 2.81f, 0));
        }
        else if (kind == 6)
        {
            Boulder(0x34393e, 0, 0, 0, 1.86f, 0.38f, 1.61f);
            At(0, 0.32f, 0);
            Turn(iron, 9, 0, new(0.74f, 0), new(1.13f, 0.52f), new(1.16f, 1.04f), new(0.89f, 1.32f));
            Turn(ash, 9, 0, new(1.17f, 1.24f), new(1.17f, 1.39f), new(0.94f, 1.4f));
            Turn(0x6dff72, 9, 0.99f, new(0.96f, 1.35f), new(0, 1.4f));
            for (int i = 0; i < 6; i++)
            {
                int start = m.VertexCount;
                At(Mathf.Cos(i * 2.61f) * 0.76f, 1.91f + 0.32f * i, Mathf.Sin(i * 2.61f) * 0.73f);
                Gem(i % 2 == 0 ? 0x89fc73 : 0x45cab5, 0.12f + i * 0.021f, 0.14f + i * 0.024f, 0.94f);
                m.AnimateFrom(start, 1.21f, 0.45f, i * 3.15f, 0.22f, 0.24f, 0.3f);
            }
        }
        else
        {
            Rod(0x382637, 0.28f, 0.081f, new(0, 0, 0), new(-0.51f, 1.91f, 0), new(0, 3.9f, 0), new(-0.31f, 4.81f, 0));
            Rod(0x382637, 0.16f, 0.054f, new(0, 3.7f, 0), new(1.14f, 3.84f, 0), new(1.82f, 4.51f, 0));
            Rod(0x382637, 0.15f, 0.036f, new(-0.42f, 2.69f, 0), new(-1.64f, 3.44f, 0), new(-1.76f, 4.48f, 0));
            for (int s = -1; s <= 1; s += 2)
            {
                float h = s < 0 ? 1.98f : 2.81f;
                int start = m.VertexCount;
                Rod(brass, 0.029f, 0.028f, new(s * 1.21f, s < 0 ? 3.21f : 3.97f, 0), new(s * 1.21f, h, 0));
                At(s * 1.21f, h, 0);
                Gem(0xffb347, 0.32f, 0.48f, 1);
                At(s * 1.21f, h + 0.25f, 0);
                Turn(iron, 5, 0, new(0.4f, 0), new(0.1f, 0.31f));
                m.AnimateFrom(start, 0, h + 1, 1.32f * s, 0.056f, 0.021f, 0.43f);
            }
            Pumpkin(0, 0, -0.55f, 0.84f, 1);
        }
    }

    private void Crate(float x, float y, float z, float size, int wood, int edge)
    {
        Slab(wood, x, y, z, size, size, size);
        float w = 0.11f * size;
        for (int j = -1; j <= 1; j += 2)
        {
            Slab(edge, x + j * size * 0.44f, y, z, w, size, size + 0.06f);
            Slab(edge, x, y + (j + 1) * 0.44f * size, z, size + 0.06f, w, size + 0.08f);
            Stud(0xeab36a, x + j * size * 0.43f, y + size * 0.91f, z - size * 0.5f - 0.06f, 0.046f, 0.046f);
        }
        Slab(edge, x - size * 0.38f, y + w, z - size * 0.5f - 0.04f, w, size * 1.08f, 0.08f, -45);
    }
}
