using UnityEngine;
using static ThemeFx;

/// <summary>
/// Theme (4) Event Horizon — Tight, Focused, Color-Unified Planetary Collapse Roadside World:
///   - Sculpted volcanic terrain: stratified crags, fractured craters, floating torn earth slabs, levitating boulders
///   - Two complementary tree silhouettes: gravity-bent crimson-leaved mountain trees AND sharp gnarled Dry Pointed Volcanic Trees
///   - Two cohesive time/gravity artifacts ONLY (no tower clocks, no sundials, no senseless stone arches):
///       1) Obsidian &amp; Lunar-Silver Crystal Hourglass Monuments (upright &amp; gravity-tilted crater variant)
///       2) Hero Landmark: 3-Axis Counter-Rotating Celestial Chronometer Gyroscope hovering cleanly above a wide low
///          shattered crater base with generous bay clearance (ZERO intersection with neighboring props!)
/// </summary>
internal readonly struct OrbitalScenery
{
    private static readonly Color Obsidian    = RGB(0x191722);
    private static readonly Color Slate       = RGB(0x363242);
    private static readonly Color BarkDark    = RGB(0x1a131c);
    private static readonly Color BarkMid     = RGB(0x3f242c);
    private static readonly Color BarkTip     = RGB(0x612f36);
    private static readonly Color LeafDeep    = RGB(0x6c242c);
    private static readonly Color LeafWarm    = RGB(0x9a3a40);
    private static readonly Color PewterDark  = RGB(0x525a6c);
    private static readonly Color PewterLight = RGB(0xa8bacb);
    private static readonly Color SilverEdge  = RGB(0xd2e2ee);
    private static readonly Color CyanDeep    = RGB(0x2088ae);
    private static readonly Color CyanBright  = RGB(0x4ce4ff);
    private static readonly Color CyanCore    = RGB(0xe6fcff);

    private readonly PropMesh m;
    private readonly Matrix4x4 root;

    public OrbitalScenery(PropMesh mesh, Matrix4x4 frame)
    {
        m = mesh;
        root = frame;
    }

    private float BaseY => root.m13;
    private float ScaleY => root.lossyScale.y;
    private static Vector2 V(float x, float y) => new Vector2(x, y);
    private static float H(float n) => Mathf.Repeat(Mathf.Sin(n * 12.9898f) * 43758.547f, 1f);

    private void Levitate(int first, float height, float phase, float lift = 0.22f) =>
        m.AnimateFrom(first, BaseY - 12f, 1f, phase, 0.022f, lift * 1.25f, 0f);

    private void StrainSway(int first, float height, float phase, float sway = 0.10f) =>
        m.AnimateFrom(first, BaseY + 0.15f * ScaleY, height * ScaleY, phase, sway, 0.04f, 0f);

    private void Put(string name, Vector3 p, Vector3 euler, float scale, float brightness = 1f)
    {
        Mesh mesh = BlackHoleKit.Get(name);
        if (mesh == null) return;
        m.at = root * Matrix4x4.TRS(p, Quaternion.Euler(euler), Vector3.one * scale);
        m.Imported(mesh, brightness);
    }

    private void Put(string name, Vector3 p, Vector3 euler, Vector3 scale, float brightness = 1f)
    {
        Mesh mesh = BlackHoleKit.Get(name);
        if (mesh == null) return;
        m.at = root * Matrix4x4.TRS(p, Quaternion.Euler(euler), scale);
        m.Imported(mesh, brightness);
    }

    private void Boulder(int variant, Vector3 p, Vector3 euler, Vector3 scale, float brightness = 1f) =>
        Put("boulder" + (Mathf.Abs(variant) % 3), p, euler, scale, brightness);

    public void Cluster(int kind, float phase)
    {
        float yaw = (H(phase * 1.37f) - 0.5f) * 24f;
        switch (kind)
        {
        case 0:
            // 0: Signature Obsidian & Lunar-Silver Crystal Hourglass Monument (alternates upright & subtly gravity-tilted!)
            HourglassMonument(yaw, phase, tilted: ((int)Mathf.Abs(phase) % 2) == 1);
            break;

        case 1:
        {
            // 1: Uprooted Gravity-Bent Crimson-Leaved Mountain Grove + floating torn earth slab
            Put("crater0", new Vector3(0.75f, 0f, 0.28f), new Vector3(0f, yaw, 0f), 0.96f);
            int t = m.VertexCount;
            Put("tree0", new Vector3(-1.05f, -0.02f, -0.32f), new Vector3(6f, yaw * 0.4f, -5f), 0.92f);
            StrainSway(t, 3.6f, phase + 0.6f, 0.11f);
            int f = m.VertexCount;
            Put("slab0", new Vector3(1.00f, 2.25f, 0.46f), new Vector3(14f, yaw + 24f, -8f), new Vector3(0.70f, 0.68f, 0.70f));
            Put("tree1", new Vector3(1.02f, 2.45f, 0.48f), new Vector3(18f, yaw + 18f, -8f), 0.64f);
            Levitate(f, 4.2f, phase + 1.4f, 0.22f);
            break;
        }

        case 2:
        {
            // 2: Stratified Volcanic Canyon Crag shedding 3 sculpted zero-G volcanic boulders
            Put("crag0", new Vector3(-0.18f, -0.04f, -0.10f), new Vector3(4f, yaw, -3f), 0.92f);
            Boulder(0, new Vector3(0.92f, 0.32f, -0.40f), new Vector3(12f, yaw + 34f, -10f), new Vector3(0.64f, 0.48f, 0.60f));
            int f = m.VertexCount;
            Boulder(1, new Vector3(-0.08f, 3.85f, 0.42f), new Vector3(22f, phase * 41f, 16f), new Vector3(0.50f, 0.42f, 0.46f), 1.04f);
            Boulder(2, new Vector3(0.68f, 4.45f, 0.78f), new Vector3(-18f, phase * 19f, 28f), new Vector3(0.34f, 0.30f, 0.32f), 1.06f);
            Levitate(f, 5.0f, phase + 2.5f, 0.22f);
            break;
        }

        case 3:
        {
            // 3: Dramatic Tall Gnarled Dry Pointed Volcanic Tree standing clearly in front of a craggy ridge!
            Put("crag1", new Vector3(0.95f, -0.04f, 0.62f), new Vector3(4f, yaw - 18f, 4f), 0.78f);
            Boulder(2, new Vector3(-1.05f, 0.20f, -0.62f), new Vector3(10f, yaw + 22f, -8f), new Vector3(0.50f, 0.36f, 0.48f));
            int t = m.VertexCount;
            DryPointedTree(new Vector3(-0.48f, -0.04f, -0.38f), yaw * 0.4f, 1.02f);
            StrainSway(t, 4.0f, phase + 3.1f, 0.09f);
            int f = m.VertexCount;
            Boulder(0, new Vector3(0.75f, 3.70f, 0.66f), new Vector3(24f, phase * 31f, -18f), new Vector3(0.38f, 0.32f, 0.36f), 1.05f);
            Boulder(1, new Vector3(-0.18f, 4.40f, 0.96f), new Vector3(-16f, 48f, 22f), new Vector3(0.28f, 0.24f, 0.26f), 1.07f);
            Levitate(f, 4.8f, phase + 3.4f, 0.22f);
            break;
        }

        case 4:
        {
            // 4: Twin Stratified Volcanic Spires featuring BOTH tree types clearly separated (crimson-leaved + dry pointed!)
            Put("crag0", new Vector3(-0.20f, -0.05f, 0.25f), new Vector3(6f, yaw * 0.6f, -4f), 0.90f);
            Put("crag1", new Vector3(1.05f, -0.05f, -0.18f), new Vector3(5f, yaw - 28f, 6f), 0.72f);
            int t1 = m.VertexCount;
            Put("tree1", new Vector3(-1.12f, 0.02f, -0.35f), new Vector3(10f, 16f, -8f), 0.80f);
            StrainSway(t1, 2.6f, phase + 4.1f, 0.09f);
            int t2 = m.VertexCount;
            DryPointedTree(new Vector3(0.55f, 0.00f, -0.78f), yaw * 0.3f - 14f, 0.74f);
            StrainSway(t2, 3.0f, phase + 4.6f, 0.08f);
            int f = m.VertexCount;
            Boulder(1, new Vector3(-0.12f, 4.25f, 0.85f), new Vector3(26f, 32f, 18f), new Vector3(0.34f, 0.30f, 0.32f), 1.05f);
            Levitate(f, 4.6f, phase + 4.3f, 0.22f);
            break;
        }

        case 5:
        {
            // 5: Shattered Volcanic Crater Rim & Rising Zero-G Boulder Cluster (gives signature Hourglasses generous breathing room!)
            Put("crater0", new Vector3(0.10f, 0f, 0.12f), new Vector3(0f, yaw, 0f), 1.08f);
            Boulder(0, new Vector3(-1.02f, 0.26f, -0.45f), new Vector3(14f, yaw + 18f, -12f), new Vector3(0.58f, 0.44f, 0.56f));
            Boulder(2, new Vector3( 0.98f, 0.22f, -0.30f), new Vector3(-8f, yaw - 32f, 10f), new Vector3(0.52f, 0.40f, 0.50f));
            int f = m.VertexCount;
            Boulder(1, new Vector3(-0.14f, 2.55f, 0.24f), new Vector3(20f, phase * 37f, -16f), new Vector3(0.56f, 0.46f, 0.52f), 1.04f);
            Boulder(0, new Vector3( 0.52f, 3.65f, 0.58f), new Vector3(-18f, phase * 29f, 22f), new Vector3(0.40f, 0.34f, 0.38f), 1.06f);
            Boulder(2, new Vector3(-0.42f, 4.40f, 0.82f), new Vector3(26f, 52f, -14f), new Vector3(0.28f, 0.24f, 0.28f), 1.08f);
            Levitate(f, 4.8f, phase + 5.2f, 0.24f);
            break;
        }

        case 6:
        {
            // 6: Massive Torn Volcanic Earth Slab peeling off its crater carrying a sharp Dry Pointed Tree!
            Put("crater0", new Vector3(0f, 0f, -0.05f), new Vector3(0f, yaw, 0f), 1.12f);
            int f = m.VertexCount;
            Put("slab0", new Vector3(0.04f, 2.15f, 0.18f), new Vector3(16f, yaw * 0.5f, -9f), new Vector3(0.92f, 0.84f, 0.94f));
            DryPointedTree(new Vector3(-0.18f, 2.34f, 0.14f), yaw * 0.5f, 0.68f);
            Boulder(2, new Vector3(0.68f, 2.88f, 0.42f), new Vector3(18f, 34f, -24f), new Vector3(0.38f, 0.32f, 0.36f), 1.04f);
            Levitate(f, 4.5f, phase + 6.3f, 0.22f);
            break;
        }

        default:
        {
            // 7: Leaning Dry Pointed Tree Sentinel standing cleanly in front of a tall volcanic ridge!
            Put("crag0", new Vector3(0.86f, -0.05f, 0.80f), new Vector3(6f, yaw - 18f, 5f), 0.90f);
            Boulder(1, new Vector3(0.98f, 0.24f, -0.42f), new Vector3(10f, yaw + 24f, -8f), new Vector3(0.56f, 0.40f, 0.52f));
            int t = m.VertexCount;
            DryPointedTree(new Vector3(-0.62f, -0.02f, -0.45f), yaw * 0.3f + 10f, 0.98f);
            StrainSway(t, 3.8f, phase + 7.2f, 0.09f);
            int f = m.VertexCount;
            Boulder(0, new Vector3(0.28f, 3.80f, 0.56f), new Vector3(18f, 48f, -16f), new Vector3(0.38f, 0.32f, 0.36f), 1.05f);
            Boulder(2, new Vector3(-0.46f, 4.40f, 0.88f), new Vector3(-22f, 28f, 18f), new Vector3(0.28f, 0.24f, 0.26f), 1.06f);
            Levitate(f, 4.8f, phase + 7.5f, 0.22f);
            break;
        }
        }
    }

    // ---------- SHARP GNARLED DRY POINTED VOLCANIC TREE (BARE POINTED LIMBS STRAINING TOWARD BLACK HOLE) ----------

    private void DryPointedTree(Vector3 pos, float yaw, float scale)
    {
        Matrix4x4 frame = root * Matrix4x4.TRS(pos, Quaternion.Euler(0f, yaw, 0f), Vector3.one * scale);
        m.at = frame;

        // Sharp tapering gnarled dark-bark trunk leaning dramatically forward toward +Z
        m.Tube(6, 0.28f, 0.026f, BarkDark, BarkMid, 0f,
            new(0f, -0.18f, 0f),
            new(0.12f, 0.80f, 0.22f),
            new(-0.14f, 1.78f, 0.68f),
            new(0.08f, 2.74f, 1.32f),
            new(-0.04f, 3.62f, 2.02f));

        // 5 exposed sprawling roots gripping the volcanic earth
        for (int r = 0; r < 5; r++)
        {
            float a = r * Mathf.PI * 2f / 5f + 0.35f;
            m.at = frame;
            m.Tube(4, 0.16f, 0.020f, BarkDark, BarkMid, 0f,
                new(0f, 0.50f, 0.06f),
                new(Mathf.Cos(a) * 0.52f, 0.16f, Mathf.Sin(a) * 0.52f),
                new(Mathf.Cos(a) * 1.06f, -0.08f, Mathf.Sin(a) * 1.06f));
        }

        // Sharp forked bare pointed boughs tapering cleanly to needle tips (+ a tiny whisper of torn crimson twig tips)
        DryBough(frame, new(-0.08f, 1.38f, 0.52f), new(-0.88f, 2.04f, 1.08f), new(-1.54f, 2.52f, 1.82f), 0.125f);
        DryBough(frame, new( 0.06f, 1.82f, 0.72f), new( 0.90f, 2.38f, 1.24f), new( 1.58f, 2.82f, 2.02f), 0.115f);
        DryBough(frame, new(-0.05f, 2.48f, 1.20f), new(-0.68f, 3.16f, 1.78f), new(-1.14f, 3.68f, 2.46f), 0.090f);
        DryBough(frame, new( 0.06f, 2.68f, 1.36f), new( 0.70f, 3.28f, 1.90f), new( 1.18f, 3.78f, 2.58f), 0.082f);
        // Pointed upper spire fork crowning the dead trunk
        m.at = frame;
        m.Tube(4, 0.068f, 0.010f, BarkMid, BarkTip, 0f,
            new(0.02f, 3.05f, 1.56f), new(-0.24f, 3.65f, 1.94f), new(-0.36f, 4.12f, 2.28f));
    }

    private void DryBough(Matrix4x4 frame, Vector3 p0, Vector3 p1, Vector3 p2, float r0)
    {
        m.at = frame;
        m.Tube(5, r0, 0.012f, BarkDark, BarkTip, 0f, p0, p1, p2);
        Vector3 fTip = p1 + (p2 - p1) * 0.72f + new Vector3(Mathf.Sign(p2.x) * 0.48f, 0.54f, 0.44f);
        m.Tube(4, r0 * 0.56f, 0.010f, BarkMid, BarkTip, 0f, p1, fTip);
        Vector3 twig = p2 + new Vector3(0f, 0.06f, 0.22f);
        m.at = frame * Matrix4x4.TRS(twig, Quaternion.Euler(26f, 0f, Mathf.Sign(p2.x) * -14f), Vector3.one);
        m.Lathe(5, LeafDeep, LeafWarm, 0f, V(0f, -0.14f), V(0.11f, 0f), V(0f, 0.20f));
    }

    // ---------- SIGNATURE MONUMENT: OBSIDIAN & LUNAR-SILVER CRYSTAL HOURGLASS (UPRIGHT & GRAVITY-TILTED) ----------

    private void HourglassMonument(float yaw, float phase, bool tilted)
    {
        Quaternion tiltRot = tilted ? Quaternion.Euler(14f, yaw * 0.5f, -11f) : Quaternion.Euler(0f, yaw * 0.5f, 0f);
        Vector3 baseOffset = tilted ? new Vector3(-0.08f, 0.18f, 0.05f) : Vector3.zero;
        Matrix4x4 frame = root * Matrix4x4.TRS(baseOffset, tiltRot, Vector3.one * (tilted ? 0.92f : 1.0f));
        m.at = frame;

        // Stepped obsidian-slate plinth with brushed-silver trim & hairline cyan glow ring
        m.Lathe(8, Obsidian, Slate, 0f, V(0.84f, 0f), V(0.78f, 0.22f), V(0.64f, 0.34f), V(0.58f, 0.42f), V(0f, 0.44f));
        m.Lathe(8, PewterDark, PewterLight, 0.20f, V(0.66f, 0.33f), V(0.68f, 0.38f), V(0.60f, 0.42f));
        m.Lathe(8, CyanDeep, CyanBright, 0.78f, V(0.81f, 0.14f), V(0.83f, 0.17f), V(0.80f, 0.19f));

        // 4 sleek curved brushed-pewter astronomical ribs
        for (int i = 0; i < 4; i++)
        {
            float a = i * Mathf.PI * 0.5f + 0.4f;
            float ca = Mathf.Cos(a), sa = Mathf.Sin(a);
            m.at = frame;
            m.Tube(5, 0.042f, 0.038f, PewterDark, PewterLight, 0.20f,
                new(ca * 0.54f, 0.42f, sa * 0.54f),
                new(ca * 0.66f, 0.84f, sa * 0.66f),
                new(ca * 0.50f, 1.28f, sa * 0.50f),
                new(ca * 0.66f, 1.74f, sa * 0.66f),
                new(ca * 0.54f, 2.16f, sa * 0.54f));
        }

        // Refined deep-cyan & pale-ice pinched hourglass crystal (matches Theme 4's glowing lanterns 1:1)
        m.at = frame;
        m.Lathe(12, CyanDeep, CyanBright, 0.68f, V(0.38f, 0.44f), V(0.35f, 0.82f), V(0.13f, 1.12f));
        m.Lathe(12, CyanBright, CyanCore, 0.92f, V(0.13f, 1.12f), V(0.05f, 1.28f), V(0.13f, 1.44f));
        m.Lathe(12, CyanBright, CyanDeep, 0.68f, V(0.13f, 1.44f), V(0.35f, 1.74f), V(0.37f, 2.10f));
        m.Lathe(12, PewterDark, SilverEdge, 0.26f, V(0.12f, 1.25f), V(0.16f, 1.28f), V(0.12f, 1.31f));
        m.Lathe(8, Obsidian, PewterDark, 0.12f, V(0.60f, 2.08f), V(0.58f, 2.20f), V(0.44f, 2.22f));

        // Clean hovering fractured dark-obsidian crown lifting gently off the top
        int f = m.VertexCount;
        m.at = frame * Matrix4x4.TRS(new Vector3(0.04f, tilted ? 2.68f : 2.54f, 0.08f), Quaternion.Euler(8f, phase * 18f, -6f), Vector3.one);
        m.Lathe(8, Obsidian, Slate, 0.08f, V(0.68f, 0f), V(0.58f, 0.18f), V(0.28f, 0.28f), V(0f, 0.32f));
        m.Lathe(8, PewterDark, PewterLight, 0.22f, V(0.70f, 0.02f), V(0.71f, 0.06f));
        if (tilted)
        {
            Boulder(1, new Vector3(0.95f, 2.25f, 0.35f), new Vector3(22f, phase * 35f, -14f), new Vector3(0.32f, 0.26f, 0.30f), 1.05f);
        }
        Levitate(f, 3.6f, phase, 0.22f);
    }

    public void Rift(int seed)
    {
        Put(Mathf.Abs(seed) % 2 == 0 ? "crag0" : "crag1",
            new Vector3(0f, -0.08f, 0f), new Vector3(5f, seed * 23f, -4f), new Vector3(1.12f, 1.05f, 1.32f));
        int mod = Mathf.Abs(seed) % 4;
        if (mod == 0)
        {
            int t = m.VertexCount;
            Put("tree0", new Vector3(-0.38f, -0.02f, 1.85f), new Vector3(8f, seed * 17f, -4f), 0.96f);
            StrainSway(t, 3.6f, seed, 0.10f);
        }
        else if (mod == 2)
        {
            int t = m.VertexCount;
            DryPointedTree(new Vector3(-0.32f, -0.02f, 1.75f), seed * 19f, 0.92f);
            StrainSway(t, 3.8f, seed, 0.09f);
        }
        else
        {
            Boulder(seed, new Vector3(-0.24f, 0.32f, 2.05f), new Vector3(12f, seed * 31f, -8f), new Vector3(0.92f, 0.72f, 0.96f));
        }
        if (Mathf.Abs(seed) % 2 == 0)
        {
            int f = m.VertexCount;
            Boulder(seed + 1, new Vector3(0.22f, 4.38f, 0.72f), new Vector3(22f, seed * 43f, 18f), new Vector3(0.46f, 0.38f, 0.44f), 1.05f);
            Levitate(f, 4.6f, seed, 0.22f);
        }
    }

    public void Shore(int kind)
    {
        Boulder(kind, new Vector3(0f, 0.12f, 0f), new Vector3(8f, kind * 37f, -6f), new Vector3(0.46f, 0.30f, 0.56f));
        Boulder(kind + 1, new Vector3(0.14f, 0.08f, -0.74f), new Vector3(-10f, kind * 29f, 12f), new Vector3(0.28f, 0.20f, 0.30f));
    }

    public void Shelf(int variant)
    {
        Put(variant % 2 == 0 ? "crag0" : "crag1",
            new Vector3(0f, -0.18f, 0f), new Vector3(6f, variant * 29f, -4f), new Vector3(1.55f, 1.38f + variant * 0.18f, 1.65f));
        if (variant == 1)
        {
            int f = m.VertexCount;
            Put("slab0", new Vector3(0.25f, 5.65f, 0.75f), new Vector3(16f, 32f, -12f), new Vector3(1.18f, 1.12f, 1.20f), 1.04f);
            Boulder(2, new Vector3(-0.92f, 6.75f, 1.25f), new Vector3(-18f, 72f, 22f), new Vector3(0.54f, 0.46f, 0.56f), 1.08f);
            Levitate(f, 6.8f, variant * 3.1f, 0.26f);
        }
        else
        {
            Boulder(variant, new Vector3(1.25f, 0.32f, 1.38f), new Vector3(14f, variant * 41f, -10f), new Vector3(1.12f, 0.88f, 1.24f));
        }
    }

    public static void Horizon(PropMesh m)
    {
        // Keep Theme (4)'s grounded red/blue mountains, road-welded Black Hole, swirling rocks, and corner clocks unobstructed!
    }

    // Landmark Base: Wide, LOW shattered crater & perimeter boulder ring (height < 1.1m — ZERO clipping with the spinning Gyroscope!)
    public void Dock()
    {
        Put("crater0", new Vector3(0f, -0.04f, 0f), Vector3.zero, 1.95f);
        Boulder(0, new Vector3(-2.35f, 0.26f,  0.45f), new Vector3( 8f,  22f, -10f), new Vector3(0.76f, 0.46f, 0.68f));
        Boulder(1, new Vector3( 2.40f, 0.24f,  0.50f), new Vector3(-6f, -26f,  12f), new Vector3(0.72f, 0.44f, 0.66f));
        Boulder(2, new Vector3( 1.75f, 0.20f, -1.45f), new Vector3(12f,  42f,  -8f), new Vector3(0.56f, 0.38f, 0.54f));
        Boulder(0, new Vector3(-1.85f, 0.22f, -1.30f), new Vector3(-10f,-34f,  10f), new Vector3(0.58f, 0.36f, 0.56f));
    }

    // Sleek Hero Landmark Centerpiece (pivoted cleanly at y = 3.90, max radius 2.18 -> bottom >= 1.72m, ZERO clipping!):
    //   1) Rotor()       — Outer Obsidian & Brushed Lunar-Silver Chronometer Bezel with 12 radial ticks
    //   2) RotorGimbal() — Middle Brushed Lunar-Silver Celestial Meridian Ring + compass pins (fast counter-rotation)
    //   3) RotorCore()   — Inner Glowing Electric-Cyan Accretion Gyroscope Ring + Miniature Black Hole Core (brisk 3D spin)
    public void Rotor()
    {
        m.at = root * Matrix4x4.Rotate(Quaternion.Euler(90f, 0f, 0f));
        m.Lathe(32, Obsidian, Slate, 0f, V(1.66f, -0.12f), V(1.94f, -0.12f), V(1.94f, 0.12f), V(1.66f, 0.12f), V(1.66f, -0.12f));
        m.Lathe(32, PewterDark, SilverEdge, 0.30f, V(1.90f, -0.13f), V(2.00f, 0f), V(1.90f, 0.13f));
        m.Lathe(32, PewterDark, SilverEdge, 0.28f, V(1.64f, -0.13f), V(1.58f, 0f), V(1.64f, 0.13f));

        m.at = root;
        for (int h = 0; h < 12; h++)
        {
            float a = h * Mathf.PI * 2f / 12f;
            float ca = Mathf.Cos(a), sa = Mathf.Sin(a);
            float len = h % 3 == 0 ? 0.30f : 0.16f;
            m.Tube(4, 0.034f, 0.026f, PewterDark, SilverEdge, 0.32f,
                new(ca * (1.62f - len), sa * (1.62f - len), 0f),
                new(ca * 1.62f, sa * 1.62f, 0f));
            if (h % 3 == 0)
            {
                m.Tube(4, 0.048f, 0.016f, PewterDark, SilverEdge, 0.34f,
                    new(ca * 1.94f, sa * 1.94f, 0f),
                    new(ca * 2.18f, sa * 2.18f, 0f));
            }
        }
    }

    public void RotorGimbal()
    {
        m.at = root * Matrix4x4.Rotate(Quaternion.Euler(90f, 0f, 0f));
        m.Lathe(32, PewterDark, SilverEdge, 0.38f, V(1.34f, -0.046f), V(1.42f, 0f), V(1.34f, 0.046f), V(1.26f, 0f), V(1.34f, -0.046f));
        m.at = root;
        for (int i = 0; i < 4; i++)
        {
            float a = i * Mathf.PI * 0.5f;
            float ca = Mathf.Cos(a), sa = Mathf.Sin(a);
            m.Tube(4, 0.038f, 0.018f, PewterDark, SilverEdge, 0.38f,
                new(ca * 1.12f, sa * 1.12f, 0f),
                new(ca * 1.54f, sa * 1.54f, 0f));
        }
    }

    public void RotorCore()
    {
        m.at = root * Matrix4x4.Rotate(Quaternion.Euler(90f, 0f, 0f));
        m.Lathe(32, CyanDeep, CyanBright, 0.85f, V(1.04f, -0.034f), V(1.10f, 0f), V(1.04f, 0.034f), V(0.98f, 0f), V(1.04f, -0.034f));

        m.at = root;
        Color voidBlack = new Color32(2, 3, 8, 255);
        m.Ball(0.48f, voidBlack, voidBlack, 0f, 16);
        m.at = root * Matrix4x4.Rotate(Quaternion.Euler(86f, 0f, 12f));
        m.Lathe(28, CyanBright, CyanCore, 1.0f, V(0.54f, -0.016f), V(0.60f, 0f), V(0.54f, 0.016f), V(0.51f, 0f), V(0.54f, -0.016f));
        m.at = root * Matrix4x4.Rotate(Quaternion.Euler(24f, 10f, -18f));
        m.Lathe(28, CyanDeep, CyanCore, 0.96f, V(0.56f, -0.020f), V(0.96f, 0f), V(0.56f, 0.020f));
    }
}
