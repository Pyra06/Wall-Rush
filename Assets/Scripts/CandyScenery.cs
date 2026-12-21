using UnityEngine;
using static ThemeFx;

/// <summary>
/// Theme (8) Sugarheart Grove V3 — Zero-Repetition, Collision-Free Fairytale Patisserie Scenery &amp; Windmill:
///   - 8 completely distinct hero Cluster scenes (Scalloped Sakura-Fluff Tree, Giant Frosted Sprinkled Donut,
///     Swirled Strawberry-Vanilla Ice-Cream Cone Spire, Peppermint Candy-Cane Fountain + GPU-Spinning Faceted Crystal Heart,
///     Whipped-Cream &amp; Waffle-Cone Patisserie Gazebo Turret, Staggered Macaron Stack &amp; Berry Tart,
///     Giant Glossy Wrapped Bonbons &amp; Swirl Lollipop, Enchanted Frosted Sugarheart Cottage).
///   - 5 distinct Fringe shoulder accents cycled sequentially (zero back-to-back cupcakes!).
///   - 4 varied mid-ground Bank silhouettes &amp; 3 airy outer Shelf compositions (ZERO monotonous sphere-tree walls!).
/// </summary>
internal readonly struct CandyScenery
{
    private static readonly Color SakuraDeep   = RGB(0xf27cb2);
    private static readonly Color SakuraMid    = RGB(0xffaad4);
    private static readonly Color SakuraLight  = RGB(0xffd8ec);
    private static readonly Color BlossomWhite = RGB(0xfff8fc);
    private static readonly Color BerryRich    = RGB(0xdc2a74);
    private static readonly Color BerryBright  = RGB(0xff5e9a);
    private static readonly Color WaferLo      = RGB(0xc88454);
    private static readonly Color WaferMid     = RGB(0xeab67c);
    private static readonly Color WaferHi      = RGB(0xfde2b4);
    private static readonly Color CreamLo      = RGB(0xf0d6c2);
    private static readonly Color CreamMid     = RGB(0xfff2e0);
    private static readonly Color CreamHi      = RGB(0xfffcf6);
    private static readonly Color RoseGoldLo   = RGB(0xba745c);
    private static readonly Color RoseGoldHi   = RGB(0xf8d0a4);
    private static readonly Color WindowWarm   = RGB(0xffd478);
    private static readonly Color WindowHi     = RGB(0xfff8cc);

    private readonly PropMesh m;
    private readonly Matrix4x4 root;

    public CandyScenery(PropMesh mesh, Matrix4x4 frame)
    {
        m = mesh;
        root = frame;
    }

    private float BaseY => root.m13;
    private float ScaleY => root.lossyScale.y;
    private static Vector2 V(float x, float y) => new Vector2(x, y);
    private static float H(float n) => Mathf.Repeat(Mathf.Sin(n * 12.9898f) * 43758.547f, 1f);

    private void Local(Vector3 pos, float yaw = 0f, float tiltZ = 0f, float pitchX = 0f, float scale = 1f) =>
        m.at = root * Matrix4x4.TRS(pos, Quaternion.Euler(pitchX, yaw, tiltZ), Vector3.one * scale);

    private void Put(string name, Vector3 pos, Vector3 euler, float scale, float brightness = 1f)
    {
        Mesh mesh = CandyKit.Get(name);
        if (mesh == null) return;
        m.at = root * Matrix4x4.TRS(pos, Quaternion.Euler(euler), Vector3.one * scale);
        m.Imported(mesh, brightness);
    }

    private void Sway(int first, float height, float phase, float sway = 0.14f, float lift = 0.04f, float glint = 0f) =>
        m.AnimateFrom(first, BaseY + 0.35f * ScaleY, height * ScaleY, phase, sway, lift, glint);

    private void Spin(int first, Vector3 localCenter, float speed, float phase, float bob = 0.16f, float pulse = 0.14f)
    {
        Vector3 worldPivot = root.MultiplyPoint3x4(localCenter);
        m.SpinFrom(first, worldPivot, speed, phase, bob, pulse);
    }

    public void Cluster(int kind, float phase)
    {
        float yaw = (H(phase * 1.43f) - 0.5f) * 20f;
        float outDir = root.m03 >= 0f ? 1f : -1f;
        switch (kind)
        {
        case 0:
            // 0: Enchanted Scalloped Sakura-Fluff Candy Tree (sculpted ruffled cloud boughs & caramel flared roots!)
            {
                int p = m.VertexCount;
                Put("tree0", new Vector3(0.14f * outDir, 0f, 0.10f), new Vector3(0f, yaw, 0f), 0.96f);
                Sway(p, 4.1f, phase + 0.2f, 0.14f, 0.04f);
            }
            break;

        case 1:
            // 1: Giant Frosted Sprinkled Donut Monument perched on golden waffle pedestal!
            Put("donut0", Vector3.zero, new Vector3(0f, yaw * 0.45f - 10f * outDir, 0f), 0.96f);
            break;

        case 2:
            // 2: Swirled Strawberry-Vanilla Soft-Serve Ice-Cream Cone Spire Tree!
            Put("coneTree0", Vector3.zero, new Vector3(0f, yaw * 0.50f, 0f), 0.94f);
            break;

        case 3:
            // 3: Peppermint Candy-Cane Fountain + GPU-Spinning Levitating Faceted Rose-Quartz Crystal Heart!
            Put("fountainBase0", Vector3.zero, new Vector3(0f, yaw * 0.4f, 0f), 0.94f);
            {
                int spinStart = m.VertexCount;
                // Large faceted floating rose-quartz crystal heart + delicate rose-gold halo ring hovering at y = 2.52!
                var heartB = new CandyKit.Builder(SakuraDeep, BlossomWhite);
                CandyKit.SculptedHeart(heartB, Vector3.zero, Quaternion.identity, 0.68f, 0.26f, BerryBright, BlossomWhite, 0.72f);
                Mesh heartMesh = heartB.Build("fountainHeart");
                Local(new Vector3(0f, 2.56f, 0f));
                m.Imported(heartMesh, 1f);
                Object.Destroy(heartMesh);

                Local(new Vector3(0f, 2.48f, 0f), 0f, 14f, 10f);
                var ringPts = new Vector3[17];
                for (int i = 0; i <= 16; i++)
                {
                    float a = i * Mathf.PI * 2f / 16f;
                    ringPts[i] = new Vector3(Mathf.Cos(a) * 0.96f, 0f, Mathf.Sin(a) * 0.96f);
                }
                m.Tube(5, 0.036f, 0.036f, RoseGoldLo, RoseGoldHi, 0.45f, ringPts);
                Spin(spinStart, Vector3.zero, 0.92f, phase * 1.3f, 0.16f, 0.18f);
            }
            break;

        case 4:
            // 4: Whipped-Cream & Waffle-Cone Patisserie Gazebo Turret!
            Put("gazebo0", Vector3.zero, new Vector3(0f, yaw * 0.35f - 8f * outDir, 0f), 0.94f);
            break;

        case 5:
            // 5: Staggered Pastel French Macaron Stack & Fluted Glazed Berry Tart!
            Put("macaron0", Vector3.zero, new Vector3(0f, yaw * 0.45f, 0f), 0.96f);
            break;

        case 6:
            // 6: Giant Glossy Wrapped Pastel Bonbons (with tall Spiral Lollipop alternate by phase!)
            if (Mathf.Abs(Mathf.Sin(phase * 1.7f)) > 0.45f)
                Put("bonbon0", Vector3.zero, new Vector3(0f, yaw * 0.40f - 8f * outDir, 0f), 0.98f);
            else
                Put("lollipop0", Vector3.zero, new Vector3(0f, yaw * 0.45f, 0f), 0.96f);
            break;

        default:
            // 7: Enchanted Frosted Sugarheart Patisserie Cottage!
            Put("cottage0", Vector3.zero, new Vector3(0f, yaw * 0.35f - 8f * outDir, 0f), 0.90f);
            break;
        }
    }

    public void Fringe(int variant, float phase)
    {
        float yaw = (H(phase * 2.1f) - 0.5f) * 64f;
        int mod = ((variant % 5) + 5) % 5;
        int first = m.VertexCount;
        Put("fringe" + mod, Vector3.zero, new Vector3(0f, yaw, 0f), mod == 1 ? 0.92f : 0.88f);
        if (mod == 1) Sway(first, 0.65f, phase + 0.5f, 0.08f, 0.03f);
    }

    public void Bank(int variant, float phase)
    {
        // 4 VARIED mid-ground silhouettes so outer ridges NEVER repeat identical trees!
        float yaw = (H(phase * 1.9f) - 0.5f) * 34f;
        int mod = ((variant % 4) + 4) % 4;
        switch (mod)
        {
        case 0:
            {
                int p = m.VertexCount;
                Put("tree1", new Vector3(0f, 0f, 0f), new Vector3(0f, yaw, 0f), 0.96f);
                Sway(p, 3.6f, phase + 0.5f, 0.14f, 0.04f);
            }
            break;
        case 1:
            Put("coneTree1", Vector3.zero, new Vector3(0f, yaw, 0f), 0.96f);
            break;
        case 2:
            Put("arch0", Vector3.zero, new Vector3(0f, yaw * 0.45f, 0f), 0.90f);
            break;
        default:
            Put("cake0", Vector3.zero, new Vector3(0f, yaw * 0.45f, 0f), 0.92f);
            break;
        }
    }

    public void Shelf(int variant, float phase)
    {
        // Airy, varied outer vista (ZERO wall of identical trees!): alternates scalloped sakura tree, ice-cream spire & pure soft blush cloud hills!
        float yaw = (H(phase * 1.7f) - 0.5f) * 44f;
        int mod = ((variant % 3) + 3) % 3;
        Put("cloudMound0", Vector3.down * 0.28f, new Vector3(0f, yaw, 0f), 1.18f);
        if (mod == 0)
        {
            int p = m.VertexCount;
            Put("tree0", new Vector3(0.20f, 0.72f, -0.14f), new Vector3(0f, yaw + 22f, 0f), 1.06f);
            Sway(p, 4.2f, phase, 0.16f, 0.05f);
        }
        else if (mod == 1)
        {
            Put("coneTree0", new Vector3(0.14f, 0.74f, -0.10f), new Vector3(0f, yaw + 15f, 0f), 1.04f);
        }
        // mod == 2: open dreamy velvet blush cloud hill keeping the pastel vista spacious & clear!
    }

    // =========================================================================
    // HERO LANDMARK: ENCHANTED SUGARHEART PATISSERIE WINDMILL
    // =========================================================================
    public void WindmillBase()
    {
        Put("cloudMound0", new Vector3(0f, -0.18f, 0.12f), Vector3.zero, 0.96f);

        Local(Vector3.zero);
        m.Lathe(16, CreamLo, CreamHi, 0.12f, V(1.62f, 0f), V(1.56f, 0.42f), V(1.42f, 0.56f));
        m.Lathe(16, WaferMid, CreamHi, 0.08f, V(1.42f, 0.52f), V(1.22f, 2.25f), V(0.94f, 4.05f));
        m.Lathe(16, BerryRich, SakuraLight, 0.16f, V(1.36f, 1.38f), V(1.42f, 1.50f), V(1.34f, 1.60f));
        m.Lathe(16, CreamMid, CreamHi, 0.18f, V(1.06f, 3.92f), V(1.16f, 4.08f), V(1.08f, 4.18f));
        m.Lathe(16, BerryRich, SakuraLight, 0.16f,
            V(1.18f, 4.14f), V(1.12f, 4.46f), V(0.84f, 4.98f), V(0.42f, 5.42f), V(0.01f, 5.68f));
        m.Lathe(10, RoseGoldLo, RoseGoldHi, 0.28f, V(0.14f, 5.64f), V(0.18f, 5.82f), V(0.001f, 6.08f));

        for (int k = 0; k < 12; k++)
        {
            float a = k * Mathf.PI * 2f / 12f;
            Local(new Vector3(Mathf.Cos(a) * 1.12f, 4.10f, Mathf.Sin(a) * 1.12f));
            m.Ball(0.20f, CreamMid, CreamHi, 0.20f, 7, 0.85f);
        }

        Local(new Vector3(0f, 0.34f, -1.36f));
        m.Box(new Vector3(0.88f, 1.18f, 0.20f), CreamLo, CreamHi, 0.10f);
        Local(new Vector3(0f, 0.36f, -1.40f));
        m.Box(new Vector3(0.68f, 1.08f, 0.16f), SakuraDeep, SakuraMid, 0.08f);
        Local(new Vector3(0f, 2.38f, -1.16f));
        m.Box(new Vector3(0.58f, 0.68f, 0.14f), CreamLo, CreamHi, 0.10f);
        Local(new Vector3(0f, 2.44f, -1.21f));
        m.Box(new Vector3(0.42f, 0.54f, 0.10f), WindowWarm, WindowHi, 0.96f);
        for (int s = -1; s <= 1; s += 2)
        {
            Local(new Vector3(s * 1.24f, 0.72f, -0.58f), -s * 55f);
            m.Box(new Vector3(0.46f, 0.56f, 0.12f), WindowWarm, WindowHi, 0.92f);
        }
    }

    public void WindmillSails()
    {
        Local(Vector3.zero, 0f, 0f, 90f);
        m.Lathe(12, RoseGoldLo, RoseGoldHi, 0.28f, V(0.32f, -0.22f), V(0.36f, 0.08f), V(0.24f, 0.24f), V(0.01f, 0.28f));
        Local(new Vector3(0f, 0f, -0.22f));
        m.Ball(0.22f, BerryRich, BerryBright, 0.38f, 9, 0.9f);

        for (int i = 0; i < 4; i++)
        {
            float ang = i * 90f + 45f;
            Local(Vector3.zero, 0f, ang);
            m.Box(new Vector3(0.12f, 2.08f, 0.10f), WaferLo, WaferHi, 0.08f);
            Local(Vector3.zero, 0f, ang);
            m.at *= Matrix4x4.Translate(new Vector3(0.34f, 0.42f, -0.02f));
            m.Box(new Vector3(0.62f, 1.58f, 0.055f), CreamMid, WaferHi, 0.18f);
            Local(Vector3.zero, 0f, ang);
            m.at *= Matrix4x4.Translate(new Vector3(0.66f, 0.40f, -0.03f));
            m.Box(new Vector3(0.08f, 1.62f, 0.085f), BerryRich, SakuraLight, 0.20f);
            for (int r = 0; r <= 4; r++)
            {
                float ry = 0.40f + r * 0.395f;
                bool cap = r == 0 || r == 4;
                Local(Vector3.zero, 0f, ang);
                m.at *= Matrix4x4.Translate(new Vector3(0.35f, ry, -0.04f));
                m.Box(new Vector3(0.70f, cap ? 0.095f : 0.068f, 0.085f),
                    cap ? BerryRich : WaferLo, cap ? SakuraLight : RoseGoldHi, cap ? 0.22f : 0.12f);
            }
        }
    }
}
