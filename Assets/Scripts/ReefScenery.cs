using UnityEngine;
using static ThemeFx;

/// <summary>
/// Theme (6) reef models, built into a smooth PropMesh at a frame. Organic shapes instead of stacked cylinders:
/// rounded rock beds, branching coral trees, hollow vase sponges, fluted clams, flowing kelp, anemones,
/// a half-buried wreck and a glowing grotto. Only the pearls, polyp tips and crystals carry glow.
/// Kinds follow the old Reef/TidePool order: 0 branch coral, 1 brain coral and sea fan, 2 sponges, 3 clam,
/// 4 kelp, 5 anemones, 6 wreck, 7 glow grotto.
/// </summary>
internal sealed class ReefScenery
{
    private readonly PropMesh m;
    private readonly Matrix4x4 root;
    private readonly float baseY, scale;

    public ReefScenery(PropMesh mesh, Matrix4x4 frame)
    {
        m = mesh;
        root = frame;
        baseY = frame.m13;
        scale = frame.lossyScale.y;
    }

    private void At(Vector3 p, Vector3 euler, float s = 1f) => m.at = root * Matrix4x4.TRS(p, Quaternion.Euler(euler), Vector3.one * s);
    private void At(Vector3 p, Vector3 euler, Vector3 s) => m.at = root * Matrix4x4.TRS(p, Quaternion.Euler(euler), s);

    // Deterministic pseudo-random in 0..1 (no gameplay RNG)
    private static float H(float n) => Mathf.Repeat(Mathf.Sin(n * 12.9898f) * 43758.547f, 1f);

    private void Sway(int first, float height, float phase, float sway, float lift = 0f, float gleam = 0f) =>
        m.AnimateFrom(first, baseY + 0.15f * scale, height * scale, phase, sway, lift, gleam);

    // Our own coral and kelp models (ReefKit), cached by name.
    private static Mesh Piece(string name) => ReefKit.Get(name);

    // Places a piece standing on p, scaled to the given height.
    private void Put(string name, Vector3 p, float height, float yaw, float tilt = 0f, float brightness = 1f)
    {
        Mesh mesh = Piece(name);
        if (mesh == null) return;
        At(p, new Vector3(tilt, yaw, 0), height / Mathf.Max(0.01f, mesh.bounds.size.y));
        m.Imported(mesh, brightness);
    }

    // Colour sets that sit well in the teal water: corals, pinks, lilacs, gold, aqua and peach.
    private static readonly string[] Leafy = { "frond1", "frond0", "frond5", "frond2", "frond3" };
    private static readonly string[] Tubes = { "finger2", "finger0", "finger3", "finger1", "finger5", "finger4" };
    private static string Pick(string[] set, float seed, int offset = 0) => set[(Mathf.Abs((int)(seed * 7.31f)) + offset) % set.Length];

    public void Cluster(int kind, float phase)
    {
        switch (kind)
        {
        case 0: Colonnade(phase); break;
        case 1: BrokenColumns(phase); break;
        case 2: Trident(phase); break;
        case 3: Clam(phase); break;
        case 4: Kelp(phase); break;
        case 5: FallenColumn(phase); break;
        case 6: Wreck(phase); break;
        default: Colonnade(phase + 0.37f); break; // the old round-rock arch was removed (user, 2026-12-18)
        }
    }

    // A long low ridge of rounded rocks (about 4 units along z) with brain coral, sponges and polyps on top.
    public void Mound(int seed, float height)
    {
        Color rock = RGB(0x1b3c5c), rockTop = RGB(0x3a6f8a);
        At(new Vector3(0, -0.05f, 0), Vector3.zero, new Vector3(1.9f, 1, 2.6f));
        m.Lathe(9, RGB(0x2a7f8c), RGB(0x3c9ea4), 0, new(1f, 0), new(0.8f, 0.1f), new(0, 0.18f));
        for (int i = 0; i < 6; i++)
        {
            float z = -1.75f + i * 0.7f + 0.2f * (H(seed + i) - 0.5f);
            float s = (0.55f + 0.3f * Mathf.Sin(i * 1.3f + seed)) * Mathf.Min(1.2f, height * 0.6f);
            At(new Vector3(0.15f * Mathf.Sin(i * 2.1f + seed), 0, z), new Vector3(0, i * 47 + seed * 13, 0), new Vector3(s * 1.4f, s * 0.95f, s * 1.1f));
            m.Ball(1f, rock, rockTop, 0, 9);
        }
        int first = m.VertexCount;
        float top = 0.5f * Mathf.Min(1.2f, height * 0.6f);
        seed = Mathf.Abs(seed);
        if (seed % 3 == 0) Put("broken" + (seed % 4), new Vector3(0, top * 0.8f, -0.6f), 1.4f, seed * 40, 6);
        else if (seed % 3 == 1) Put("block0", new Vector3(0.1f, top * 0.9f, 0.4f), 0.5f, seed * 33, 9);
        else { Put(Pick(Tubes, seed, 1), new Vector3(0.1f, top, -0.1f), 0.7f, seed * 70); Sway(first, 1.4f, seed, 0.04f); }
    }

    // Small ground cover: a bunch of soft curved sea-grass blades and two pebbles.
    public void Tuft(int seed)
    {
        for (int i = 0; i < 2; i++)
        {
            At(new Vector3(0.25f - i * 0.45f, 0.02f, 0.15f * i), new Vector3(0, seed * 40 + i * 70, 0), new Vector3(0.2f, 0.12f, 0.16f) * (1.2f - i * 0.35f));
            m.Ball(1f, RGB(0x1f4a66), RGB(0x4a86a0), 0, 8);
        }
        seed = Mathf.Abs(seed);
        if (seed % 3 != 0) return;
        int first = m.VertexCount;
        Put(seed % 2 == 0 ? Pick(Tubes, seed) : Pick(Leafy, seed), new Vector3(0, 0, 0), seed % 2 == 0 ? 0.55f : 0.7f, seed * 50);
        Sway(first, 0.7f, seed, 0.05f);
    }

    // A bed of rounded rocks half sunk in the sand, with a soft sand skirt.
    private void RockBed(float radius, float seed, int count = 4)
    {
        Color sand = RGB(0x2a7f8c), sandTop = RGB(0x3c9ea4);
        At(new Vector3(0, -0.05f, 0), Vector3.zero, new Vector3(radius * 1.25f, 1, radius * 1.1f));
        m.Lathe(9, sand, sandTop, 0, new(1f, 0), new(0.82f, 0.1f), new(0.45f, 0.17f), new(0, 0.19f));
        for (int i = 0; i < count; i++)
        {
            float a = i * 2.39f + seed, r = radius * (i == 0 ? 0f : 0.42f + 0.25f * H(seed + i));
            float s = radius * (i == 0 ? 0.62f : 0.33f + 0.18f * H(seed * 2 + i));
            At(new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r), new Vector3(0, a * 57f, 8f * (H(i + seed) - 0.5f)), new Vector3(s * 1.15f, s * 0.72f, s));
            m.Ball(1f, RGB(0x1b3c5c), RGB(0x3a6f8a), 0, 9, 1f);
        }
    }





    // ---------- Sunken ruins: weathered marble, few plants ----------

    // Two standing columns carrying a lintel: a gate of the drowned city. Every other one has slipped.
    private void Colonnade(float phase)
    {
        RockBed(1.0f, phase, 3);
        bool slipped = H(phase * 3.1f) > 0.5f;
        float yaw = (H(phase) - 0.5f) * 30f;
        Quaternion q = Quaternion.Euler(0, yaw, 0);
        Put("column0", q * new Vector3(-1.05f, 0.2f, 0), 2.6f, yaw + 10);
        if (slipped)
        {
            Put("broken2", q * new Vector3(1.05f, 0.2f, 0), 1.9f, yaw + 50);
            // the lintel rests on the left capital and the sand
            At(q * new Vector3(0.1f, 1.55f, 0.15f), new Vector3(0, yaw, -38), 1f);
            m.Imported(Piece("lintel0"));
        }
        else
        {
            Put("column0", q * new Vector3(1.05f, 0.2f, 0), 2.6f, yaw + 80);
            Put("lintel0", q * new Vector3(0, 2.8f, 0), 0.42f, yaw);
        }
        Put("block0", q * new Vector3(0.4f, 0.15f, 0.75f), 0.45f, phase * 70, 8);
        int first = m.VertexCount;
        Put(Pick(Tubes, phase), q * new Vector3(-0.75f, 0.2f, 0.45f), 0.55f, phase * 40);
        Sway(first, 0.8f, phase, 0.04f);
    }

    // A tall snapped column, a stump and a drum lying where it fell.
    private void BrokenColumns(float phase)
    {
        RockBed(0.95f, phase + 1, 3);
        Put("broken" + (2 + (int)(H(phase) * 2.99f)), new Vector3(0, 0.2f, 0), 2.1f, phase * 50);
        Put("broken0", new Vector3(0.85f, 0.18f, 0.45f), 0.85f, phase * 50 + 90, 4);
        At(new Vector3(-0.75f, 0.42f, 0.35f), new Vector3(90, phase * 30 + 60, 0), 1f);
        m.Imported(Piece("drum0"));
        Put("block0", new Vector3(0.55f, 0.15f, -0.6f), 0.5f, phase * 21, -6);
        int first = m.VertexCount;
        Put(Pick(Leafy, phase, 1), new Vector3(-0.35f, 0.2f, -0.55f), 0.7f, phase * 30);
        Sway(first, 0.9f, phase, 0.05f);
    }

    // A great golden trident driven into the rubble.
    private void Trident(float phase)
    {
        RockBed(0.85f, phase + 2, 4);
        float lean = (H(phase * 1.7f) - 0.5f) * 22f;
        Put("trident0", new Vector3(0, 0.1f, 0), 4.4f, 20 + phase * 20, lean);
        Put("block0", new Vector3(0.65f, 0.15f, 0.25f), 0.5f, phase * 40, 7);
        Put("block0", new Vector3(-0.55f, 0.12f, -0.35f), 0.4f, phase * 40 + 50, -10);
    }

    // A whole column lying across the sand beside its broken neighbour.
    private void FallenColumn(float phase)
    {
        RockBed(1.0f, phase + 5, 2);
        At(new Vector3(-0.2f, 0.52f, -1.2f), new Vector3(90, 18 + phase * 25, 0), 0.9f);
        m.Imported(Piece("column0"));
        Put("broken1", new Vector3(0.75f, 0.2f, 0.6f), 1.35f, phase * 60);
        Put("block0", new Vector3(-0.7f, 0.15f, 0.7f), 0.45f, phase * 13, 12);
        int first = m.VertexCount;
        Put(Pick(Tubes, phase, 3), new Vector3(0.2f, 0.2f, 0.85f), 0.5f, phase * 80);
        Sway(first, 0.7f, phase, 0.04f);
    }

    private void Clam(float phase)
    {
        RockBed(1.0f, phase + 3, 3);
        Vector3 c = new Vector3(0, 0.42f, 0.05f);
        Color shell = RGB(0xf08aa0), rim = RGB(0xffd3c8), inside = RGB(0xffe9ef);
        // Two fluted halves: fan of ridges from a hinge, the top half opened up
        for (int half = 0; half < 2; half++)
        {
            At(c, new Vector3(half == 0 ? 0 : -52, 0, 0), 1f);
            const int Ribs = 12;
            for (int i = 0; i < Ribs; i++)
            {
                float a0 = Mathf.Lerp(-80, 80, i / (float)Ribs) * Mathf.Deg2Rad, a1 = Mathf.Lerp(-80, 80, (i + 1f) / Ribs) * Mathf.Deg2Rad;
                float am = (a0 + a1) * 0.5f, R = 1.05f;
                float ridge = half == 0 ? -0.12f : 0.12f, cup = half == 0 ? -0.22f : 0.22f;
                Vector3 hinge = Vector3.zero;
                Vector3 p0 = new Vector3(Mathf.Sin(a0) * R, cup * 0.4f, Mathf.Cos(a0) * R);
                Vector3 p1 = new Vector3(Mathf.Sin(a1) * R, cup * 0.4f, Mathf.Cos(a1) * R);
                Vector3 pm = new Vector3(Mathf.Sin(am) * R * 1.04f, cup * 0.4f + ridge, Mathf.Cos(am) * R * 1.04f);
                Vector3 h0 = Vector3.Lerp(hinge, p0, 0.5f) + Vector3.up * cup, h1 = Vector3.Lerp(hinge, p1, 0.5f) + Vector3.up * cup;
                Vector3 hm = Vector3.Lerp(hinge, pm, 0.5f) + Vector3.up * (cup + ridge * 0.6f);
                m.Quad(hinge, h0, hm, hinge, shell * 0.75f, shell, 0);
                m.Quad(hinge, hm, h1, hinge, shell * 0.75f, shell, 0);
                m.Quad(h0, p0, pm, hm, shell, rim, 0);
                m.Quad(hm, pm, p1, h1, shell, rim, 0);
                // inner face, slightly inset, pale
                Vector3 inset = Vector3.up * (half == 0 ? 0.03f : -0.03f);
                m.Quad(hinge + inset, hm + inset, h0 + inset, hinge + inset, inside, inside, 0.1f);
                m.Quad(h0 + inset, hm + inset, pm + inset, p0 + inset, inside, inside, 0.1f);
            }
        }
        Put(Pick(Tubes, phase, 1), new Vector3(-0.85f, 0.25f, -0.35f), 0.8f, phase * 30);
        Put(Pick(Leafy, phase, 3), new Vector3(0.9f, 0.25f, -0.3f), 1.0f, phase * 50);
        // The pearl is the only glowing part
        At(c + new Vector3(0, 0.22f, 0.35f), Vector3.zero, 1f);
        m.Ball(0.24f, RGB(0xdffcff), RGB(0xffffff), 1f, 10);
    }

    // Kelp clump: kelp plants at different heights and turns, with coral at the base.
    private void Kelp(float phase)
    {
        RockBed(0.75f, phase + 4, 3);
        int first = m.VertexCount;
        for (int k = 0; k < 2; k++)
        {
            float a = k * 2.1f + phase, r = k == 0 ? 0 : 0.34f;
            Put("kelp0", new Vector3(Mathf.Cos(a) * r, 0.2f, Mathf.Sin(a) * r), (k == 0 ? 2.5f : 1.6f + 0.4f * H(k + phase)), a * 57f, (H(k * 3 + phase) - 0.5f) * 10f, 0.82f + 0.15f * H(k + 7));
        }
        Sway(first, 3f, phase, 0.26f, 0.03f);
        Put("drum0", new Vector3(0.6f, 0.2f, 0.4f), 0.6f, phase * 30, 7);
    }


    private void Wreck(float phase)
    {
        // A small boat hull half buried and tilted, with exposed ribs, a broken mast and coral growing on it
        At(new Vector3(0, -0.1f, 0), Vector3.zero, new Vector3(1.6f, 1, 1.25f));
        m.Lathe(9, RGB(0x2a7f8c), RGB(0x3c9ea4), 0, new(1f, 0), new(0.75f, 0.14f), new(0, 0.2f));
        Color wood = RGB(0x5a3a2a), woodHi = RGB(0x8a5a3a), plank = RGB(0x6e4632);
        At(new Vector3(0, 0.15f, 0), new Vector3(0, 0, 16), 1f);
        const int Ribs = 7, Arc = 6;
        Vector3 Hull(float u, float v)
        {
            // u along the boat (-1..1), v around the half section (0 = keel, 1 = gunwale)
            float width = 0.62f * (1 - u * u * 0.85f), depth = 0.55f * (1 - u * u * 0.4f);
            float ang = v * Mathf.PI * 0.5f;
            return new Vector3(u * 1.5f, -Mathf.Cos(ang) * depth + 0.55f, Mathf.Sin(ang) * width);
        }
        for (int s = -1; s <= 1; s += 2)
            for (int i = 0; i < Ribs; i++)
            {
                float u0 = Mathf.Lerp(-1, 1, i / (float)Ribs), u1 = Mathf.Lerp(-1, 1, (i + 1f) / Ribs);
                for (int j = 0; j < Arc; j++)
                {
                    if (s == 1 && i >= 4 && j >= 2) continue; // broken side shows the ribs
                    float v0 = j / (float)Arc, v1 = (j + 1f) / Arc;
                    Vector3 Sd(Vector3 p) => new Vector3(p.x, p.y, p.z * s);
                    Color c = j % 2 == 0 ? plank : wood;
                    m.Quad(Sd(Hull(u0, v0)), Sd(Hull(u1, v0)), Sd(Hull(u1, v1)), Sd(Hull(u0, v1)), c * 0.8f, c, 0);
                }
            }
        // exposed ribs on the broken side
        for (int i = 4; i <= Ribs; i++)
        {
            float u = Mathf.Lerp(-1, 1, i / (float)Ribs);
            var path = new Vector3[4];
            for (int k = 0; k < 4; k++) path[k] = Hull(u, 0.33f + k * 0.25f);
            m.Tube(4, 0.045f, 0.035f, wood, woodHi, 0, path);
        }
        // gunwale rails and a broken mast
        for (int s = -1; s <= 1; s += 2)
        {
            var rail = new Vector3[5];
            for (int k = 0; k < 5; k++) { Vector3 p = Hull(Mathf.Lerp(-0.95f, s > 0 ? 0.1f : 0.95f, k / 4f), 1); rail[k] = new Vector3(p.x, p.y, p.z * s); }
            m.Tube(4, 0.05f, 0.05f, woodHi, woodHi, 0, rail);
        }
        m.Tube(6, 0.08f, 0.06f, wood, woodHi, 0, new(0.2f, 0.1f, 0), new(0.35f, 1.1f, 0.05f), new(0.42f, 1.75f, 0.1f));
        m.Tube(5, 0.05f, 0.04f, wood, woodHi, 0, new(0.38f, 1.45f, -0.6f), new(0.4f, 1.5f, 0f), new(0.43f, 1.42f, 0.55f));
        // coral and anemone growth on the deck
        int first = m.VertexCount;
        for (int i = 0; i < 5; i++)
        {
            Vector3 p = Hull(-0.8f + i * 0.35f, 0.95f);
            p.z *= i % 2 == 0 ? 1 : -1;
            m.Tube(5, 0.06f, 0.03f, RGB(0xd8506a), RGB(0xff9aa8), 0, p, p + new Vector3(0.05f, 0.22f, 0.04f), p + new Vector3(-0.04f, 0.38f, 0.08f));
            m.at = root * Matrix4x4.TRS(new Vector3(0, 0.15f, 0), Quaternion.Euler(0, 0, 16), Vector3.one) * Matrix4x4.Translate(p + new Vector3(-0.04f, 0.38f, 0.08f));
            m.Ball(0.045f, RGB(0xffe0c8), RGB(0xffe0c8), 0.8f, 5);
            m.at = root * Matrix4x4.TRS(new Vector3(0, 0.15f, 0), Quaternion.Euler(0, 0, 16), Vector3.one);
        }
        Sway(first, 2.2f, phase, 0.05f);
    }

}
