using UnityEngine;
using static ThemeFx;

/// <summary>
/// Theme (2) crisp Alpine snow-pass scenery, built into a smooth PropMesh.
/// Kinds 0..7:
///   0 PineGrove (lush snow-laden Alpine evergreens + snow-capped granite boulder)
///   1 GlacierShrine (glowing glacial ice-crystal cluster + carved frost-blue runestone)
///   2 PortalWaymarker (frost-rimmed stone arch echoing the big center stone portal + icicles)
///   3 SnowmanScene (smooth rounded snowman with cloth-animated fluttering crimson scarf + pine)
///   4 AlpineSignpost (snow-draped timber trail fence + directional pass signpost + planted skis)
///   5 FirewoodShelter (snow-roofed stacked firewood rack with hanging icicles)
///   6 ExpeditionSled (curved-runner wooden alpine sled carrying frost-blue expedition gear + pine & skis)
///   7 AlpineBannerPost (carved frost-stone plinth + curvy 18x4 fluttering mountain-pass banner + frost lantern)
/// </summary>
internal sealed class AlpineScenery
{
    private readonly PropMesh m;
    private readonly Matrix4x4 root;
    private readonly float baseY, scale;

    // Feathered snowdrift colors matched seamlessly to the #e6eff8 scrolling snow floor
    private static readonly Color SnowSkirt = RGB(0xdce8f4), SnowCrest = RGB(0xf7fcff);
    private static readonly Color StoneDark = RGB(0x3a4c5e), StoneMid = RGB(0x6b8299);
    private static readonly Color WoodDark = RGB(0x523428), WoodMid = RGB(0x8e593c), WoodCut = RGB(0xdca264);
    private static readonly Color IceCore = RGB(0x6be8ff), IceHi = RGB(0xe0faff);

    public AlpineScenery(PropMesh mesh, Matrix4x4 frame)
    {
        m = mesh;
        root = frame;
        baseY = frame.m13;
        scale = frame.lossyScale.y;
    }

    private void At(Vector3 p, Vector3 euler, float s = 1f) => m.at = root * Matrix4x4.TRS(p, Quaternion.Euler(euler), Vector3.one * s);
    private void At(Vector3 p, Vector3 euler, Vector3 s) => m.at = root * Matrix4x4.TRS(p, Quaternion.Euler(euler), s);
    private static float H(float n) => Mathf.Repeat(Mathf.Sin(n * 12.9898f) * 43758.547f, 1f);

    private void Sway(int first, float height, float phase, float sway, float lift = 0f, float gleam = 0f) =>
        m.AnimateFrom(first, baseY + 0.1f * scale, height * scale, phase, sway, lift, gleam);

    private void Put(string name, Vector3 p, float height, float yaw, float tilt = 0f, float brightness = 1f)
    {
        Mesh mesh = AlpineKit.Get(name);
        if (mesh == null) return;
        At(p, new Vector3(tilt, yaw, 0f), height / Mathf.Max(0.01f, mesh.bounds.size.y));
        m.Imported(mesh, brightness);
    }

    public void Cluster(int kind, float phase)
    {
        switch (kind)
        {
            case 0: PineGrove(phase); break;
            case 1: GlacierShrine(phase); break;
            case 2: PortalWaymarker(phase); break;
            case 3: SnowmanScene(phase); break;
            case 4: AlpineSignpost(phase); break;
            case 5: FirewoodShelter(phase); break;
            case 6: ExpeditionSled(phase); break;
            default: AlpineBannerPost(phase); break;
        }
    }

    // Feathered pillowy snowdrift bed under every cluster so trees and stones look genuinely nestled in deep snow.
    private void SnowDrift(float radius, float seed)
    {
        At(new Vector3(0, -0.04f, 0), new Vector3(0, seed * 29f, 0), new Vector3(radius * 1.48f, 1f, radius * 1.32f));
        m.Lathe(10, SnowSkirt, SnowCrest, 0.12f, new(1.08f, 0f), new(0.80f, 0.12f), new(0.45f, 0.24f), new(0f, 0.30f));
    }

    // Outer verge snow ridge bank with snow-laden evergreens and frost-capped granite boulders.
    public void SnowBank(int seed, float height)
    {
        float h = Mathf.Min(1.35f, height * 0.72f);
        At(new Vector3(0, -0.05f, 0), new Vector3(0, 7f * Mathf.Sin(seed), 0), new Vector3(2.05f, h, 3.6f));
        m.Lathe(10, SnowSkirt, SnowCrest, 0.14f, new(1.12f, 0f), new(0.84f, 0.36f), new(0.44f, 0.74f), new(0f, 0.94f));

        Put("rock0", new Vector3(-0.15f, h * 0.20f, -1.1f), 1.05f, seed * 37f);
        if (Mathf.Abs(seed) % 3 == 0)
            Put("crystal1", new Vector3(0.18f, h * 0.38f, 0.45f), 1.45f, seed * 51f);
        else
            Put(seed % 2 == 0 ? "pine0" : "pine1", new Vector3(0.05f, h * 0.32f, 0.25f), 3.65f, seed * 43f);
    }

    // Near-shoulder snow cover: soft snowdrift mound with glowing ice crystal cluster, snow-laden sapling or planted skis.
    public void FringeDrift(int seed)
    {
        int k = Mathf.Abs(seed) % 5;
        At(new Vector3(0, -0.04f, 0), new Vector3(0, seed * 31f, 0), new Vector3(1.04f, 0.28f, 1.46f));
        m.Lathe(9, SnowSkirt, SnowCrest, 0.14f, new(1.08f, 0f), new(0.76f, 0.38f), new(0.32f, 0.80f), new(0f, 0.95f));

        if (k == 0 || k == 3)
        {
            int first = m.VertexCount;
            Put("pine2", new Vector3(0f, 0.14f, 0f), 1.55f, seed * 41f);
            Sway(first, 1.6f, seed, 0.06f);
        }
        else if (k == 1 || k == 4)
        {
            Put("crystal1", new Vector3(0f, 0.12f, 0f), 0.95f, seed * 53f);
        }
        else
        {
            Put("rock1", new Vector3(-0.18f, 0.08f, 0.15f), 0.56f, seed * 29f);
            Put("ski0", new Vector3(0.24f, 0.10f, -0.10f), 1.25f, seed * 23f, -12f);
        }
    }

    // 0: Lush twin snow-laden Alpine evergreens & snow-capped boulder.
    private void PineGrove(float phase)
    {
        SnowDrift(1.18f, phase);
        int first = m.VertexCount;
        Put("pine0", new Vector3(-0.28f, 0.14f, 0.15f), 4.45f, phase * 37f);
        Put("pine1", new Vector3(1.06f, 0.12f, -0.78f), 2.85f, phase * 53f);
        Sway(first, 4.4f, phase, 0.10f);
        Put("rock0", new Vector3(-0.55f, 0.08f, -0.68f), 0.86f, phase * 29f);
    }

    // 1: Radiant Glacial Ice-Crystal formation + carved Alpine frost runestone.
    private void GlacierShrine(float phase)
    {
        SnowDrift(1.06f, phase + 1.1f);
        float yaw = (H(phase * 1.9f) - 0.5f) * 28f;
        int first = m.VertexCount;
        Put("crystal0", new Vector3(0.08f, 0.14f, 0.05f), 2.55f, yaw);
        Sway(first, 2.5f, phase, 0f, 0f, 0.55f);
        Put("runestone0", new Vector3(-0.84f, 0.12f, -0.35f), 1.68f, yaw + 14f, 4f);
        Put("crystal1", new Vector3(0.86f, 0.10f, -0.48f), 1.05f, yaw - 35f);
    }

    // 2: Frost-rimmed carved stone archway echoing the center Stone Portal + hanging icicles & young evergreen.
    private void PortalWaymarker(float phase)
    {
        SnowDrift(1.20f, phase + 2.2f);
        float yaw = (H(phase * 1.3f) - 0.5f) * 24f;
        Put("waymarker0", new Vector3(0f, 0.12f, 0f), 2.95f, yaw);
        int first = m.VertexCount;
        Put("pine2", new Vector3(-1.25f, 0.12f, 0.52f), 1.75f, phase * 47f);
        Sway(first, 1.8f, phase, 0.06f);
        Put("crystal1", new Vector3(1.05f, 0.10f, -0.45f), 0.96f, phase * 31f);
    }

    // 3: Smooth rounded Snowman nestled deeply into snowdrift with tilted top-hat, carrot nose and cloth-animated fluttering crimson scarf!
    private void SnowmanScene(float phase)
    {
        SnowDrift(1.22f, phase + 3.1f);
        float yaw = (H(phase) - 0.5f) * 26f;
        Quaternion q = Quaternion.Euler(0f, yaw, 0f);
        Color coal = RGB(0x1f2536), scarfLo = RGB(0xb82834), scarfHi = RGB(0xf04e4e);

        // Smooth rounded snow body & head nestled firmly into the snowdrift cushion
        At(new Vector3(0f, 0.72f, 0f), new Vector3(0f, yaw, 0f), 1f);
        m.Ball(0.94f, SnowSkirt, SnowCrest, 0.20f, 12, 0.88f);
        At(new Vector3(0f, 1.84f, 0f), new Vector3(0f, yaw, 0f), 1f);
        m.Ball(0.62f, SnowSkirt, SnowCrest, 0.24f, 12, 0.94f);

        // Scarf neck collar
        At(new Vector3(0f, 1.35f, 0f), new Vector3(0f, yaw, 6f), 1f);
        m.Lathe(12, scarfLo, scarfHi, 0.14f, new(0.60f, 0f), new(0.64f, 0.12f), new(0.56f, 0.22f));

        // Cloth-animated fluttering crimson scarf tail (smoothly waving via WallRushCauseway TEXCOORD0 cloth!)
        float dir = root.m03 >= 0 ? 1f : -1f;
        At(q * new Vector3(dir * 0.42f, 1.39f, -0.34f), new Vector3(0f, yaw, 0f), 1f);
        const int ScarfSegs = 10;
        Vector3 ScarfPt(float u, float v) => new Vector3(
            dir * (u * 0.88f),
            -0.18f * u - 0.08f * u * u + (0.5f - v) * (0.24f - 0.04f * u),
            -0.06f * Mathf.Sin(u * Mathf.PI));
        for (int i = 0; i < ScarfSegs; i++)
        {
            float a = i / (float)ScarfSegs, b = (i + 1) / (float)ScarfSegs;
            m.Quad(ScarfPt(a, 0f), ScarfPt(b, 0f), ScarfPt(b, 1f), ScarfPt(a, 1f), scarfLo, scarfHi, -a, -b);
        }

        // Crisp tilted dark top-hat with crimson band
        At(new Vector3(0f, 2.33f, 0f), new Vector3(0f, yaw, -7f), 1f);
        m.Lathe(12, coal, RGB(0x323b4f), 0f, new(0.72f, 0f), new(0.72f, 0.08f), new(0.46f, 0.10f), new(0.44f, 0.70f), new(0f, 0.72f));
        m.Lathe(12, scarfLo, scarfHi, 0.15f, new(0.468f, 0.10f), new(0.465f, 0.24f));

        // Carrot nose, coal eyes, buttons & twig arms
        At(q * new Vector3(0f, 1.84f, -0.56f), new Vector3(-90f, yaw, 0f), 1f);
        m.Lathe(8, RGB(0xd9561c), RGB(0xff8c38), 0.18f, new(0.10f, 0f), new(0.05f, 0.34f), new(0f, 0.56f));
        for (int s = -1; s <= 1; s += 2)
        {
            At(q * new Vector3(s * 0.21f, 2.00f, -0.52f), Vector3.zero, 1f);
            m.Ball(0.075f, coal, coal, 0f, 6);
            At(Vector3.zero, new Vector3(0f, yaw, 0f), 1f);
            m.Tube(5, 0.065f, 0.036f, WoodDark, WoodMid, 0f, new(s * 0.65f, 1.04f, 0f), new(s * 1.18f, 1.36f, 0f), new(s * 1.54f, 1.82f, 0f));
            m.Tube(4, 0.045f, 0.025f, WoodDark, WoodMid, 0f, new(s * 1.25f, 1.46f, 0f), new(s * 1.62f, 1.52f, 0f));
        }
        for (int j = 0; j < 3; j++)
        {
            At(q * new Vector3(0f, 0.58f + j * 0.25f, -0.86f + j * 0.05f), Vector3.zero, 1f);
            m.Ball(0.078f, coal, coal, 0f, 6);
        }

        int pFirst = m.VertexCount;
        Put("pine1", new Vector3(-1.15f, 0.12f, 0.65f), 2.75f, phase * 33f);
        Sway(pFirst, 2.7f, phase, 0.08f);
    }

    // 4: Snow-draped timber mountain-pass fence, trail signpost & planted wooden Alpine skis.
    private void AlpineSignpost(float phase)
    {
        SnowDrift(1.16f, phase + 4.3f);
        float yaw = (H(phase * 2.1f) - 0.5f) * 20f;
        Quaternion q = Quaternion.Euler(0f, yaw, 0f);

        for (int i = -1; i <= 1; i++)
        {
            At(q * new Vector3(i * 1.18f, 0.08f, 0f), new Vector3(0f, yaw, 0f), 1f);
            m.Box(new Vector3(0.20f, 1.38f, 0.20f), WoodDark, WoodMid, 0f);
            At(q * new Vector3(i * 1.18f, 1.44f, 0f), new Vector3(0f, yaw, 0f), 1f);
            m.Lathe(8, SnowSkirt, SnowCrest, 0.18f, new(0.18f, 0f), new(0.14f, 0.10f), new(0f, 0.15f));
        }
        for (int j = 0; j < 2; j++)
        {
            At(q * new Vector3(0f, 0.42f + j * 0.62f, 0f), new Vector3(0f, yaw, 0f), 1f);
            m.Box(new Vector3(2.85f, 0.16f, 0.12f), WoodMid * 0.85f, WoodMid, 0f);
        }
        // Soft snow blanket along the top rail
        At(q * new Vector3(0f, 1.19f, 0f), new Vector3(0f, yaw, 0f), 1f);
        m.Box(new Vector3(2.88f, 0.11f, 0.18f), SnowSkirt, SnowCrest, 0.22f);

        // Tall directional Alpine pass signpost with frosted signboards
        At(q * new Vector3(-0.36f, 0.08f, 0f), new Vector3(0f, yaw, 0f), 1f);
        m.Box(new Vector3(0.20f, 2.68f, 0.20f), WoodDark, WoodMid, 0f);
        for (int j = 0; j < 2; j++)
        {
            Color signCol = j == 0 ? RGB(0x1f6b8f) : RGB(0x4b6378);
            At(q * new Vector3(-0.36f, 1.62f + j * 0.54f, -0.14f), new Vector3(0f, yaw, 3f - j * 6f), 1f);
            m.Box(new Vector3(1.58f, 0.40f, 0.10f), signCol * 0.82f, signCol, 0.08f);
            At(q * new Vector3(-0.36f, 2.02f + j * 0.54f, -0.14f), new Vector3(0f, yaw, 3f - j * 6f), 1f);
            m.Box(new Vector3(1.52f, 0.09f, 0.13f), SnowSkirt, SnowCrest, 0.22f);
        }

        Put("ski0", q * new Vector3(0.95f, 0.12f, -0.45f), 1.65f, yaw + 18f, -10f);
    }

    // 5: Snow-roofed Alpine firewood shed with smooth stacked logs and glistening icicles along the eave.
    private void FirewoodShelter(float phase)
    {
        SnowDrift(1.18f, phase + 5.2f);
        float yaw = (H(phase * 1.7f) - 0.5f) * 22f;
        Quaternion q = Quaternion.Euler(0f, yaw, 0f);

        for (int row = 0; row < 3; row++)
        {
            for (int col = 0; col < 4 - row; col++)
            {
                Vector3 lp = q * new Vector3((col - (3 - row) * 0.5f) * 0.48f, 0.32f + row * 0.41f, 0f);
                At(lp, new Vector3(90f, yaw, 0f), 1f);
                m.Lathe(8, WoodDark, WoodMid, 0f, new(0.22f, -0.74f), new(0.22f, 0.74f));
                m.Lathe(8, WoodCut, WoodCut, 0.08f, new(0f, -0.75f), new(0.19f, -0.75f));
            }
        }
        for (int s = -1; s <= 1; s += 2)
        {
            At(q * new Vector3(s * 1.24f, 0.08f, 0f), new Vector3(0f, yaw, 0f), 1f);
            m.Box(new Vector3(0.16f, 1.64f, 0.24f), WoodDark, WoodMid, 0f);
        }
        At(q * new Vector3(0f, 1.56f, 0f), new Vector3(-6f, yaw, 0f), 1f);
        m.Box(new Vector3(3.05f, 0.18f, 2.05f), StoneDark, StoneMid, 0f);
        At(q * new Vector3(0f, 1.74f, 0f), new Vector3(-6f, yaw, 0f), 1f);
        m.Box(new Vector3(3.12f, 0.22f, 2.12f), SnowSkirt, SnowCrest, 0.24f);

        // Translucent frost-blue icicles hanging along the front eave
        for (int k = -3; k <= 3; k++)
        {
            At(q * new Vector3(k * 0.40f, 1.62f, -1.04f), new Vector3(0f, yaw, 0f), 1f);
            m.Lathe(5, IceCore, IceHi, 0.52f, new(0f, -0.26f - (Mathf.Abs(k) % 2) * 0.14f), new(0.045f, 0f));
        }
    }

    // 6: Sleek wooden Alpine expedition sled carrying frost-blue rolled supplies & glowing ice lantern + swaying pine & skis.
    private void ExpeditionSled(float phase)
    {
        SnowDrift(1.16f, phase + 6.1f);
        float yaw = (H(phase * 2.5f) - 0.5f) * 28f;
        Quaternion q = Quaternion.Euler(0f, yaw, 0f);

        At(Vector3.zero, new Vector3(0f, yaw, 0f), 1f);
        for (int s = -1; s <= 1; s += 2)
        {
            m.Tube(5, 0.068f, 0.072f, StoneDark, StoneMid, 0f,
                new(s * 0.54f, 0.16f, 1.35f), new(s * 0.54f, 0.16f, -1.10f),
                new(s * 0.54f, 0.34f, -1.48f), new(s * 0.54f, 0.66f, -1.62f));
            for (int j = -1; j <= 1; j += 2)
            {
                At(q * new Vector3(s * 0.54f, 0.16f, 0.72f * j), new Vector3(0f, yaw, 0f), 1f);
                m.Box(new Vector3(0.10f, 0.34f, 0.10f), WoodDark, WoodMid, 0f);
            }
        }
        // Wooden sled deck planks
        for (int j = 0; j < 5; j++)
        {
            At(q * new Vector3(0f, 0.50f, -0.92f + 0.46f * j), new Vector3(0f, yaw, 0f), 1f);
            m.Box(new Vector3(1.36f, 0.12f, 0.36f), WoodMid * 0.85f, WoodCut, 0f);
        }
        // Expedition canvas pack + tied frost-blue bedroll + small glowing frost lantern (no holiday gift box!)
        At(q * new Vector3(0f, 0.62f, 0.25f), new Vector3(0f, yaw, 0f), 1f);
        m.Box(new Vector3(0.96f, 0.54f, 0.82f), RGB(0x284e6b), RGB(0x4b7fa3), 0.05f);
        At(q * new Vector3(0f, 1.22f, 0.25f), new Vector3(0f, yaw, 90f), 1f);
        m.Lathe(10, RGB(0x8a3438), RGB(0xc95252), 0.06f, new(0.24f, -0.46f), new(0.24f, 0.46f));
        At(q * new Vector3(0f, 0.62f, -0.58f), new Vector3(0f, yaw, 0f), 1f);
        m.Lathe(6, StoneDark, StoneMid, 0f, new(0.14f, 0f), new(0.14f, 0.08f));
        m.Lathe(6, IceCore, IceHi, 0.95f, new(0.10f, 0.08f), new(0.12f, 0.32f));
        m.Lathe(6, StoneDark, SnowCrest, 0.15f, new(0.16f, 0.32f), new(0f, 0.46f));

        int pFirst = m.VertexCount;
        Put("pine1", q * new Vector3(1.18f, 0.12f, 0.95f), 3.15f, yaw + 30f);
        Sway(pFirst, 3.1f, phase, 0.08f);
        Put("ski0", q * new Vector3(-0.98f, 0.12f, 0.42f), 1.55f, yaw - 24f, 8f);
    }

    // 7: Frosted stone cairn + tall mountain-pass staff with curvy 18x4 fluttering Alpine cloth banner & frost-blue lantern!
    private void AlpineBannerPost(float phase)
    {
        SnowDrift(1.10f, phase + 7.4f);
        Put("runestone0", new Vector3(-0.62f, 0.12f, 0.16f), 1.72f, phase * 33f, 4f);
        Put("crystal1", new Vector3(-0.12f, 0.12f, -0.52f), 0.92f, phase * 47f);

        Vector3 poleBase = new Vector3(0.58f, 0.10f, -0.06f);
        At(poleBase, Vector3.zero, 1f);
        m.Tube(6, 0.065f, 0.044f, StoneDark, StoneMid, 0f, Vector3.zero, new Vector3(0f, 3.45f, 0f));
        At(poleBase + new Vector3(0f, 3.46f, 0f), Vector3.zero, 1f);
        m.Lathe(6, IceCore, IceHi, 0.85f, new(0.05f, 0f), new(0.12f, 0.14f), new(0f, 0.36f));

        // High-subdivision (18 x 4) curvy mountain-pass silk banner waving smoothly in the winter wind
        float dir = root.m03 >= 0 ? 1f : -1f;
        bool redFlag = H(phase * 4.9f) > 0.5f;
        Color clothHi = redFlag ? RGB(0xe24a52) : RGB(0x2fa6e8);
        Color clothLo = redFlag ? RGB(0xb82e38) : RGB(0x1f76b8);
        Color silverTrim = RGB(0xedf8ff);
        At(poleBase, Vector3.zero, 1f);

        const int SegsU = 18;
        float[] vs = { 0f, 0.09f, 0.50f, 0.91f, 1.0f };
        Vector3 Cloth(float u, float v)
        {
            float sag = 0.16f * u * u + 0.07f * Mathf.Sin(u * Mathf.PI);
            float halfH = 0.54f * (1f - 0.38f * u * u) * Mathf.Sqrt(Mathf.Max(0.06f, 1f - 0.72f * Mathf.Pow(u, 3.2f)));
            float centerY = 2.82f - sag;
            float zCurve = 0.11f * Mathf.Sin(u * Mathf.PI * 1.15f) + 0.04f * Mathf.Sin(v * Mathf.PI) * u;
            return new Vector3(dir * (0.05f + u * 1.50f), centerY + (0.5f - v) * 2f * halfH, zCurve);
        }
        for (int i = 0; i < SegsU; i++)
        {
            float a = i / (float)SegsU, b = (i + 1) / (float)SegsU;
            for (int r = 0; r < 4; r++)
            {
                bool trim = r == 0 || r == 3;
                Color lo = trim ? silverTrim : Color.Lerp(clothHi, clothLo, vs[r]);
                Color hi = trim ? silverTrim : Color.Lerp(clothHi, clothLo, vs[r + 1]);
                m.Quad(Cloth(a, vs[r]), Cloth(b, vs[r]), Cloth(b, vs[r + 1]), Cloth(a, vs[r + 1]), lo, hi, -a, -b);
            }
        }
    }
}
