using UnityEngine;
using static ThemeFx;

/// <summary>
/// Theme (5) Alien Sanctuary — Fully Animated Obsidian-Black &amp; Emerald-Green Stylized Scenery (with Subtle Violet Accent):
///   EVERY roadside monument, floating island, warp arch, relay spire, and bioluminescent tree VISIBLY ANIMATES:
///   - GPU rigid-body 3D spin + dramatic anti-gravity bob (`SpinFrom`) on every Cleaved Monolith shard/rings,
///     Double-Crescent Warp Arch portal core, Celestial Harmonic Relay crystal/gyro-rings, and Floating Sky-Rock!
///   - Lush expressive breeze sway &amp; bioluminescent shimmer (`Sway`) on every Helix Starlight Lotus Tree,
///     Luminous Bell-Blossom Lantern Tree, and Nautilus Spiral Flora bed!
///   - Sleek dotted-sphere-free Ringed Hovering Star-Cruiser &amp; Hexagonal Warp Sanctuary Pad Hero Landmark!
/// </summary>
internal readonly struct AlienScenery
{
    private static readonly Color Obsidian    = RGB(0x0a0f13);
    private static readonly Color SlateDark   = RGB(0x1a282e);
    private static readonly Color AlloyShade  = RGB(0x4c686a);
    private static readonly Color AlloyLight  = RGB(0x90b4ae);
    private static readonly Color GoldDark    = RGB(0x7c6430);
    private static readonly Color GoldStar    = RGB(0xd8ba68);
    private static readonly Color VioletGlow  = RGB(0x4cff82); // Pure electric lime-emerald accent (ZERO purple!)
    private static readonly Color EmeraldDeep = RGB(0x0e764e);
    private static readonly Color EmeraldGlow = RGB(0x36ff84);
    private static readonly Color AquaHot     = RGB(0xd8ffee);

    private readonly PropMesh m;
    private readonly Matrix4x4 root;

    public AlienScenery(PropMesh mesh, Matrix4x4 frame)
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
        Mesh mesh = AlienKit.Get(name);
        if (mesh == null) return;
        m.at = root * Matrix4x4.TRS(pos, Quaternion.Euler(euler), Vector3.one * scale);
        m.Imported(mesh, brightness);
    }

    private void Put(string name, Vector3 pos, Vector3 euler, Vector3 scale, float brightness = 1f)
    {
        Mesh mesh = AlienKit.Get(name);
        if (mesh == null) return;
        m.at = root * Matrix4x4.TRS(pos, Quaternion.Euler(euler), scale);
        m.Imported(mesh, brightness);
    }

    // TRUE GPU 3D orbital spin around localPivot + unmistakable vertical anti-gravity bob + rhythmic energy pulse!
    private void Spin(int first, Vector3 localPivot, float angularSpeed, float phase, float lift = 0.42f, float gleam = 0.34f)
    {
        Vector3 objPivot = root.MultiplyPoint3x4(localPivot);
        m.SpinFrom(first, objPivot, angularSpeed, phase, lift * ScaleY, gleam);
    }

    // Lush visible alien breeze sway + gentle breathing lift + bioluminescent shimmer!
    private void Sway(int first, float height, float phase, float sway = 0.28f, float lift = 0.12f, float glint = 0.36f) =>
        m.AnimateFrom(first, BaseY + 0.12f * ScaleY, height * ScaleY, phase, sway, lift, glint);

    public void Cluster(int kind, float phase)
    {
        float yaw = (H(phase * 1.43f) - 0.5f) * 26f;
        float spinDir = (H(phase * 3.17f) > 0.5f) ? 1f : -1f;
        switch (kind)
        {
        case 0:
            // 0: Diagonally-Cleaved Obsidian Monolith — clean uncluttered silhouette with spinning & levitating upper shard/rings!
            Put("boulder0", new Vector3(0.14f, -0.04f, 0.22f), new Vector3(0f, yaw + 18f, 0f), new Vector3(1.06f, 0.60f, 1.02f));
            Put("cleavedBase0", new Vector3(0f, 0.02f, 0f), new Vector3(0f, yaw * 0.45f, 0f), 0.94f);
            {
                int top = m.VertexCount;
                Vector3 topPos = new Vector3(0.02f, 3.28f, 0f);
                Put("cleavedTop0", topPos, new Vector3(0f, yaw * 0.45f + 6f, 0f), 0.94f);
                Spin(top, topPos, spinDir * 1.15f, phase + 0.4f, 0.46f, 0.34f);
            }
            break;

        case 1:
            // 1: Helix Starlight Lotus Tree — clean uncluttered glowing emerald lotus tree swaying gracefully!
            Put("boulder1", new Vector3(0.30f, -0.05f, 0.26f), new Vector3(0f, yaw - 24f, 0f), new Vector3(1.04f, 0.54f, 1.00f));
            {
                int tree = m.VertexCount;
                Put("lotusTree0", new Vector3(-0.08f, -0.02f, 0f), new Vector3(0f, yaw, 0f), 0.92f);
                Sway(tree, 4.0f, phase + 0.2f, 0.32f, 0.14f, 0.36f);
            }
            break;

        case 2:
            // 2: Luminous Bell-Blossom Alien Lantern Tree — single airy sculpted silhouette (decluttered!)
            Put("boulder0", new Vector3(0.08f, -0.05f, 0.14f), new Vector3(0f, yaw + 14f, 0f), new Vector3(1.06f, 0.52f, 1.02f));
            {
                int grove = m.VertexCount;
                Put("bellTree0", new Vector3(-0.12f, -0.02f, 0.04f), new Vector3(0f, yaw, 0f), 0.94f);
                Sway(grove, 3.7f, phase + 0.5f, 0.34f, 0.15f, 0.38f);
            }
            break;

        case 3:
            // 3: Armored Hexagonal Alien Warp Gate — massive dark-titanium Stargate with spinning floating plasma vortex iris!
            Put("boulder2", new Vector3(0f, -0.08f, 0.30f), new Vector3(0f, yaw * 0.4f, 0f), new Vector3(1.22f, 0.46f, 1.10f));
            Put("crescentArch0", new Vector3(0f, 0.00f, 0f), new Vector3(0f, yaw * 0.42f, 0f), 0.90f);
            {
                int vortex = m.VertexCount;
                Vector3 vPos = new Vector3(0f, 1.88f, 0f);
                Put("archCore0", vPos, new Vector3(0f, yaw * 0.42f, 0f), 0.90f);
                Spin(vortex, vPos, spinDir * 1.35f, phase + 0.6f, 0.24f, 0.40f);
            }
            break;

        case 4:
            // 4: Floating Alien Pyramid Reactor — armored stepped ziggurat topped by 3 spinning floating pyramid tiers!
            Put("boulder1", new Vector3(-0.14f, -0.05f, 0.16f), new Vector3(0f, yaw - 16f, 0f), new Vector3(1.10f, 0.50f, 1.06f));
            Put("relayBase0", new Vector3(0f, 0.00f, 0f), new Vector3(0f, yaw * 0.45f, 0f), 0.90f);
            {
                int core = m.VertexCount;
                Vector3 cPos = new Vector3(0f, 2.66f, 0f);
                Put("relayCore0", cPos, new Vector3(0f, yaw * 0.45f, 0f), 0.90f);
                Spin(core, cPos, spinDir * 0.92f, phase + 0.7f, 0.30f, 0.38f);
            }
            break;

        case 5:
            // 5: Floating Hallelujah Sky-Rock — clean sculpted floating island rotating & bobbing in zero-G (ZERO floating wire lines!)
            Put("boulder2", new Vector3(0f, -0.04f, 0.10f), new Vector3(0f, yaw, 0f), new Vector3(1.08f, 0.48f, 1.04f));
            {
                int sky = m.VertexCount;
                Vector3 sPos = new Vector3(0.06f, 2.95f, 0.12f);
                Put("skyRock0", sPos, new Vector3(4f, yaw * 0.5f, -3f), 0.86f);
                Spin(sky, sPos, spinDir * 0.46f, phase + 1.1f, 0.56f, 0.24f);
            }
            break;

        case 6:
            // 6: Clean Terraced Alien Basalt Cliff paired with a single swaying Bell-Blossom Lantern Tree
            Put("cliff0", new Vector3(0.46f, -0.06f, 0.42f), new Vector3(0f, yaw - 18f, 0f), 0.88f);
            {
                int tree = m.VertexCount;
                Put("bellTree0", new Vector3(-0.56f, -0.02f, -0.36f), new Vector3(0f, yaw + 24f, 0f), 0.86f);
                Sway(tree, 3.5f, phase + 0.8f, 0.32f, 0.14f, 0.36f);
            }
            break;

        default:
            // 7: Clean Starlight Sanctuary Pair: compact swaying Helix Lotus Tree + spinning Cleaved Monolith!
            Put("boulder1", new Vector3(0.08f, -0.05f, 0.22f), new Vector3(0f, yaw + 8f, 0f), new Vector3(1.08f, 0.52f, 1.02f));
            Put("cleavedBase0", new Vector3(0.56f, 0.02f, -0.16f), new Vector3(0f, yaw * 0.4f - 14f, 0f), 0.76f);
            {
                int top = m.VertexCount;
                Vector3 topPos = new Vector3(0.58f, 2.66f, -0.16f);
                Put("cleavedTop0", topPos, new Vector3(0f, yaw * 0.4f - 8f, 0f), 0.76f);
                Spin(top, topPos, -spinDir * 1.25f, phase + 1.2f, 0.40f, 0.34f);
            }
            {
                int tree = m.VertexCount;
                Put("lotusTree1", new Vector3(-0.68f, -0.02f, 0.20f), new Vector3(0f, yaw + 28f, 0f), 0.84f);
                Sway(tree, 3.4f, phase + 0.4f, 0.30f, 0.13f, 0.36f);
            }
            break;
        }
    }

    public void Fringe(int variant, float phase)
    {
        float yaw = (H(phase * 2.1f) - 0.5f) * 70f;
        int mod = Mathf.Abs(variant) % 3;
        int fl = m.VertexCount;
        if (mod == 0)
            Put("spiralFlora0", Vector3.zero, new Vector3(0f, yaw, 0f), 0.82f);
        else if (mod == 1)
            Put("spiralFlora1", Vector3.zero, new Vector3(0f, yaw + 40f, 0f), 0.76f);
        else
            Put("spiralFlora0", Vector3.zero, new Vector3(0f, yaw - 52f, 0f), 0.70f);
        Sway(fl, 0.95f, phase + 0.6f, 0.14f, 0.06f, 0.40f);
    }

    public void Bank(int variant, float phase)
    {
        float yaw = (H(phase * 1.9f) - 0.5f) * 44f;
        int mod = Mathf.Abs(variant) % 3;
        if (mod == 0)
        {
            int tree = m.VertexCount;
            Put("lotusTree0", Vector3.zero, new Vector3(0f, yaw, 0f), 1.06f);
            Sway(tree, 4.2f, phase, 0.30f, 0.14f, 0.34f);
        }
        else if (mod == 1)
        {
            int tree = m.VertexCount;
            Put("bellTree0", Vector3.zero, new Vector3(0f, yaw, 0f), 1.08f);
            Sway(tree, 4.0f, phase, 0.32f, 0.14f, 0.34f);
        }
        else
        {
            Put("cliff0", new Vector3(0f, -0.08f, 0f), new Vector3(0f, yaw, 0f), 1.06f);
            int sky = m.VertexCount;
            Vector3 sPos = new Vector3(0.32f, 3.95f, -0.35f);
            Put("skyRock1", sPos, new Vector3(5f, yaw + 35f, -4f), 0.82f);
            Spin(sky, sPos, 0.44f, phase + 0.7f, 0.54f, 0.22f);
        }
    }

    public void Shelf(int variant, float phase)
    {
        float yaw = (H(phase * 1.7f) - 0.5f) * 38f;
        int mod = Mathf.Abs(variant) % 3;
        if (mod == 0)
        {
            int tree = m.VertexCount;
            Put("lotusTree0", Vector3.down * 0.22f, new Vector3(0f, yaw, 0f), 1.48f);
            Sway(tree, 5.6f, phase, 0.32f, 0.14f, 0.28f);
        }
        else if (mod == 1)
        {
            int tree = m.VertexCount;
            Put("bellTree0", Vector3.down * 0.22f, new Vector3(0f, yaw, 0f), 1.44f);
            Sway(tree, 5.4f, phase, 0.34f, 0.14f, 0.28f);
        }
        else
        {
            Put("cliff1", Vector3.down * 0.26f, new Vector3(0f, yaw, 0f), 1.48f);
            int sky = m.VertexCount;
            Vector3 sPos = new Vector3(0.45f, 5.20f, -0.45f);
            Put("skyRock0", sPos, new Vector3(6f, yaw + 24f, -5f), 1.12f);
            Spin(sky, sPos, -0.38f, phase + 1.3f, 0.62f, 0.22f);
        }
    }

    /// <summary>Hero Roadside Landmark Base: Hexagonal Obsidian &amp; Emerald Alien Warp Sanctuary Pad.</summary>
    public void LandingPad()
    {
        Put("boulder2", new Vector3(0f, -0.10f, 0.10f), new Vector3(0f, 14f, 0f), new Vector3(2.15f, 0.76f, 2.05f));
        Put("boulder0", new Vector3(-1.88f, -0.06f, 1.05f), new Vector3(0f, -32f, 0f), new Vector3(0.95f, 0.64f, 0.90f));
        Put("boulder1", new Vector3( 1.92f, -0.06f, 0.95f), new Vector3(0f,  44f, 0f), new Vector3(0.92f, 0.60f, 0.88f));

        Local(Vector3.up * 0.32f);
        m.Lathe(12, Obsidian, SlateDark, 0f,
            V(2.44f, 0f), V(2.34f, 0.20f), V(2.04f, 0.34f), V(1.96f, 0.40f), V(0f, 0.40f));
        m.Lathe(12, AlloyShade, AlloyLight, 0.08f, V(2.38f, 0.16f), V(2.32f, 0.24f), V(2.14f, 0.28f));
        m.Lathe(12, GoldDark, GoldStar, 0.24f, V(2.06f, 0.34f), V(2.08f, 0.38f), V(1.98f, 0.41f));
        m.Lathe(24, EmeraldGlow, AquaHot, 0.98f, V(1.90f, 0.41f), V(1.74f, 0.43f), V(1.66f, 0.41f));
        m.Lathe(24, VioletGlow, EmeraldGlow, 0.90f, V(1.18f, 0.41f), V(1.02f, 0.43f), V(0.94f, 0.41f));
        m.Lathe(18, EmeraldGlow, AquaHot, 0.98f, V(0.50f, 0.41f), V(0f, 0.46f));

        for (int k = 0; k < 3; k++)
        {
            float deg = k * 120f + 30f;
            float a = deg * Mathf.Deg2Rad;
            Vector3 bp = new Vector3(Mathf.Cos(a) * 2.18f, 0.32f, Mathf.Sin(a) * 2.18f);
            Put("cleavedBase0", bp, new Vector3(0f, -deg + 90f, 0f), 0.42f);
        }

        Put("spiralFlora0", new Vector3(-2.12f, 0.04f, -1.24f), new Vector3(0f,  22f, 0f), 1.04f);
        Put("spiralFlora1", new Vector3( 2.08f, 0.04f, -1.16f), new Vector3(0f, -38f, 0f), 0.98f);
    }

    /// <summary>Hero Roadside Landmark Moving Part: Sleek Ringed Obsidian &amp; Emerald Star-Cruiser (ZERO dotted spheres!).</summary>
    public void HoverSaucer()
    {
        Local(Vector3.zero);
        m.Lathe(24, Obsidian, SlateDark, 0.04f,
            V(0f, -0.34f), V(0.72f, -0.28f), V(1.48f, -0.06f), V(1.56f, 0.02f));
        m.Lathe(24, AlloyShade, AlloyLight, 0.10f,
            V(1.56f, 0.02f), V(1.48f, 0.14f), V(0.92f, 0.38f), V(0.70f, 0.42f));
        // Continuous glowing emerald-green recessed deck slit channels (ZERO dotted spheres!)
        m.Lathe(24, EmeraldGlow, AquaHot, 0.96f, V(1.59f, -0.01f), V(1.60f, 0.06f), V(1.54f, 0.10f));
        m.Lathe(24, EmeraldGlow, VioletGlow, 0.78f, V(1.24f, 0.24f), V(1.16f, 0.30f));
        m.Lathe(18, EmeraldGlow, AquaHot, 1.0f, V(0f, -0.39f), V(0.58f, -0.36f), V(0.68f, -0.27f));

        // Luminous emerald-aqua glass command dome
        m.Lathe(20, EmeraldDeep, AquaHot, 0.72f,
            V(0.72f, 0.38f), V(0.66f, 0.60f), V(0.45f, 0.82f), V(0.18f, 0.92f), V(0f, 0.96f));

        // Sleek floating outer orbital emerald-rimmed halo ring + 4 horizontal struts
        m.Lathe(28, Obsidian, AlloyLight, 0.12f,
            V(2.02f, -0.05f), V(2.22f, -0.04f), V(2.26f, 0.02f), V(2.22f, 0.07f), V(2.02f, 0.06f));
        m.Lathe(28, EmeraldGlow, AquaHot, 0.98f, V(2.25f, 0.00f), V(2.29f, 0.03f), V(2.25f, 0.06f));
        for (int k = 0; k < 4; k++)
        {
            float a = (k * 90f + 45f) * Mathf.Deg2Rad;
            Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            m.Tube(4, 0.052f, 0.036f, Obsidian, AlloyLight, 0.18f, d * 1.44f, d * 2.08f);
        }
    }
}
