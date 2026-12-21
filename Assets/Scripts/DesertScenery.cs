using UnityEngine;
using static ThemeFx;

/// <summary>
/// Theme (7) ancient sun-carved desert ruins and sandy dune scenery, built into a smooth PropMesh.
/// Kinds 0..7:
///   0 TempleGate (carved sandstone portal, intact or slipped into the sand)
///   1 ObeliskRuin (tall glowing sun-rune obelisk + fallen tip)
///   2 RuneSteleCache (tilted carved rune tablet + terracotta expedition amphorae)
///   3 SunAltar (stepped sandstone shrine + golden turquoise sun-disc idol + twin fire bowls)
///   4 SaguaroHoodoo (wind-carved red-gold sandstone hoodoo + sculpted saguaro cactus)
///   5 FallenColonnade (half-buried fallen fluted pillar + standing rune stump)
///   6 CanyonArch (sweeping wind-eroded natural sandstone arch over tumbled rune blocks)
///   7 ExpeditionPylon (ruined sandstone watch-pylon + fluttering expedition wind-banner + urns)
/// </summary>
internal sealed class DesertScenery
{
    private readonly PropMesh m;
    private readonly Matrix4x4 root;
    private readonly float baseY, scale;

    // Warm golden-ochre sand drifts blended seamlessly into the #f2b46d desert floor, plus canyon sienna rock (#723915 .. #e59647)
    private static readonly Color SandSkirt = RGB(0xeaa95f), SandBase = RGB(0xd99048), SandCrest = RGB(0xf6c27a);
    private static readonly Color RockLow = RGB(0x753a15), RockHigh = RGB(0xc77433), StoneTop = RGB(0xd6843a);

    public DesertScenery(PropMesh mesh, Matrix4x4 frame)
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

    private static Mesh Piece(string name) => DesertKit.Get(name);

    private void Put(string name, Vector3 p, float height, float yaw, float tilt = 0f, float brightness = 1f)
    {
        Mesh mesh = Piece(name);
        if (mesh == null) return;
        At(p, new Vector3(tilt, yaw, 0f), height / Mathf.Max(0.01f, mesh.bounds.size.y));
        m.Imported(mesh, brightness);
    }

    public void Cluster(int kind, float phase)
    {
        switch (kind)
        {
            case 0: TempleGate(phase); break;
            case 1: ObeliskRuin(phase); break;
            case 2: RuneSteleCache(phase); break;
            case 3: SunAltar(phase); break;
            case 4: SaguaroHoodoo(phase); break;
            case 5: FallenColonnade(phase); break;
            case 6: CanyonArch(phase); break;
            default: ExpeditionPylon(phase); break;
        }
    }

    // Long sculpted wind-blown sand dune ridge along the outer verge bank, with buried masonry or hoodoo outcrops.
    public void DuneRidge(int seed, float height)
    {
        float h = Mathf.Min(1.35f, height * 0.72f);
        At(new Vector3(0, -0.06f, 0), new Vector3(0, 8f * Mathf.Sin(seed), 0), new Vector3(2.05f, h, 3.5f));
        m.Lathe(10, SandSkirt, SandCrest, 0f, new(1.12f, 0f), new(0.86f, 0.34f), new(0.46f, 0.74f), new(0f, 0.94f));

        for (int i = -1; i <= 1; i += 2)
        {
            float s = 0.55f + 0.2f * H(seed + i);
            At(new Vector3(0.22f * i, -0.04f, i * 1.35f), new Vector3(0, seed * 29f + i * 40f, 4f * i), new Vector3(s * 1.3f, s * 0.85f, s * 1.15f));
            m.Ball(1f, RockLow, RockHigh, 0f, 8);
        }

        int k = Mathf.Abs(seed) % 4;
        if (k == 0) Put("broken" + (Mathf.Abs(seed) % 3), new Vector3(0f, h * 0.42f, -0.35f), 1.45f, seed * 37f, 8f);
        else if (k == 1) Put("hoodoo1", new Vector3(0.08f, h * 0.35f, 0.2f), 1.65f, seed * 41f, -4f);
        else if (k == 2) Put("obelisk1", new Vector3(-0.06f, h * 0.38f, -0.2f), 1.55f, seed * 53f, 11f);
        else Put("saguaro1", new Vector3(0.1f, h * 0.45f, 0f), 1.95f, seed * 47f);
    }

    // Near-shoulder desert cover: feathered wind-drifted sand swell blended into the desert floor with half-buried sandstone blocks, relic urn or desert scrub.
    public void FringeTuft(int seed)
    {
        int k = Mathf.Abs(seed) % 5;
        At(new Vector3(0, -0.04f, 0), new Vector3(0, seed * 33f, 0), new Vector3(1.08f, 0.28f, 1.48f));
        m.Lathe(9, SandSkirt, SandCrest, 0f, new(1.10f, 0f), new(0.76f, 0.36f), new(0.32f, 0.78f), new(0f, 0.94f));

        if (k == 0)
        {
            Put("urn1", new Vector3(0.08f, 0.10f, -0.12f), 0.68f, seed * 45f, 14f);
            Put("block0", new Vector3(-0.36f, 0.04f, 0.24f), 0.36f, seed * 20f, -8f);
        }
        else if (k == 1 || k == 3)
        {
            Put("block0", new Vector3(0.05f, 0.06f, 0f), 0.44f, seed * 52f, 11f);
            DesertScrub(new Vector3(-0.32f, 0.12f, -0.25f), 0.62f, seed);
        }
        else if (k == 2)
        {
            At(new Vector3(0f, 0.24f, 0f), new Vector3(84f, seed * 38f, 0f), 0.68f);
            m.Imported(Piece("drum0"));
        }
        else
        {
            DesertScrub(new Vector3(0f, 0.14f, 0f), 0.78f, seed);
        }
    }

    private void DesertScrub(Vector3 p, float h, int seed)
    {
        int first = m.VertexCount;
        Color baseCol = RGB(0x6e7d38), tipCol = RGB(0xd9b85b);
        for (int j = 0; j < 7; j++)
        {
            At(p, new Vector3(24f + (j % 3) * 11f, seed * 43f + j * 137.5f, 0f), 1f);
            float bh = h * (0.68f + 0.32f * (j % 2));
            m.Quad(new(-0.07f, 0, 0), new(0.07f, 0, 0), new(0.02f, bh, 0.06f), new(-0.02f, bh, 0.06f), baseCol, tipCol, 0.06f);
        }
        Sway(first, h, seed, 0.09f);
    }

    // Asymmetric wind-piled sand drift bed under every ruin cluster, feathered smoothly into the sand floor so stone and urns look half-buried in sand.
    private void SandDrift(float radius, float seed, int stones = 2)
    {
        At(new Vector3(0, -0.04f, 0), new Vector3(0, seed * 31f, 0), new Vector3(radius * 1.52f, 1f, radius * 1.32f));
        m.Lathe(10, SandSkirt, SandCrest, 0f, new(1.08f, 0f), new(0.82f, 0.11f), new(0.46f, 0.23f), new(0f, 0.29f));

        for (int i = 0; i < stones; i++)
        {
            float a = i * 2.45f + seed, r = radius * (0.48f + 0.26f * H(seed + i));
            float s = radius * (0.26f + 0.14f * H(seed * 2f + i));
            At(new Vector3(Mathf.Cos(a) * r, 0.02f, Mathf.Sin(a) * r), new Vector3(0, a * 57f, 7f * (H(i + seed) - 0.5f)),
               new Vector3(s * 1.25f, s * 0.65f, s));
            m.Ball(1f, RockLow, RockHigh, 0f, 8);
        }
    }

    // 0: Carved sandstone temple doorway — standing sun-rune lintel or half-collapsed into a sand drift.
    private void TempleGate(float phase)
    {
        SandDrift(1.15f, phase, 2);
        bool collapsed = H(phase * 3.1f) > 0.5f;
        float yaw = (H(phase) - 0.5f) * 26f;
        Quaternion q = Quaternion.Euler(0, yaw, 0);

        Put("pillar0", q * new Vector3(-1.06f, 0.16f, 0), 2.65f, yaw + 8f);
        if (collapsed)
        {
            Put("broken2", q * new Vector3(1.06f, 0.16f, 0), 1.85f, yaw + 44f, 4f);
            At(q * new Vector3(0.08f, 1.48f, 0.12f), new Vector3(0, yaw, -36f), 1f);
            m.Imported(Piece("lintel0"));
        }
        else
        {
            Put("pillar0", q * new Vector3(1.06f, 0.16f, 0), 2.65f, yaw - 12f);
            Put("lintel0", q * new Vector3(0f, 2.78f, 0f), 0.49f, yaw);
        }
        Put("urn0", q * new Vector3(-0.68f, 0.18f, -0.58f), 0.92f, phase * 50f, 7f);
        Put("block0", q * new Vector3(0.55f, 0.12f, 0.65f), 0.46f, phase * 70f, -9f);
    }

    // 1: Towering ancient rune obelisk gleaming in the sun beside a snapped companion tip.
    private void ObeliskRuin(float phase)
    {
        SandDrift(1.05f, phase + 1.3f, 2);
        float yaw = (H(phase * 1.9f) - 0.5f) * 32f;
        Put("obelisk0", new Vector3(-0.15f, 0.16f, 0.05f), 3.45f, yaw, 3f);
        Put("obelisk1", new Vector3(0.88f, 0.12f, -0.35f), 1.45f, yaw + 52f, -15f);
        Put("urn1", new Vector3(-0.82f, 0.15f, -0.45f), 0.72f, phase * 40f, 10f);
        DesertScrub(new Vector3(0.45f, 0.18f, 0.68f), 0.65f, (int)(phase * 11f));
    }

    // 2: Half-buried carved rune stele tablet + archaeological amphorae cache.
    private void RuneSteleCache(float phase)
    {
        SandDrift(1.1f, phase + 2.1f, 3);
        float yaw = (H(phase * 2.3f) - 0.5f) * 28f;
        Put("stele0", new Vector3(0.05f, 0.14f, 0.10f), 2.15f, yaw, -11f);
        Put("urn0", new Vector3(-0.82f, 0.16f, -0.25f), 1.05f, phase * 35f, 5f);
        Put("urn1", new Vector3(-0.48f, 0.14f, -0.68f), 0.74f, phase * 65f, -16f);
        Put("block0", new Vector3(0.82f, 0.12f, -0.38f), 0.52f, yaw + 33f, 8f);
    }

    // 3: Stepped sandstone relic altar holding a gleaming golden & turquoise Sun-Disc Idol.
    private void SunAltar(float phase)
    {
        SandDrift(1.18f, phase + 3.4f, 2);
        float yaw = (H(phase) - 0.5f) * 20f;
        At(new Vector3(0, 0.12f, 0), new Vector3(0, yaw, 0), 1f);
        m.Box(new Vector3(2.15f, 0.34f, 1.45f), RockLow, StoneTop, 0f);
        At(new Vector3(0, 0.46f, 0), new Vector3(0, yaw, 0), 1f);
        m.Box(new Vector3(1.55f, 0.30f, 1.05f), RockHigh * 0.85f, StoneTop, 0f);

        int first = m.VertexCount;
        Put("idol0", new Vector3(0, 0.76f, 0), 1.55f, yaw);
        Sway(first, 2.2f, phase, 0f, 0.04f, 0.35f);

        for (int s = -1; s <= 1; s += 2)
        {
            Quaternion q = Quaternion.Euler(0, yaw, 0);
            Vector3 bp = q * new Vector3(s * 0.86f, 0.46f, -0.38f);
            At(bp, new Vector3(0, yaw, 0), 1f);
            m.Lathe(8, RGB(0x5c3412), RGB(0xd49238), 0.12f, new(0.16f, 0f), new(0.11f, 0.16f), new(0.21f, 0.28f));
            m.Lathe(6, RGB(0xe06814), RGB(0xffd257), 1f, new(0.13f, 0.26f), new(0.14f, 0.42f));
            m.Lathe(6, RGB(0x472810), RGB(0xc97b1e), 0.15f, new(0.20f, 0.41f), new(0.10f, 0.50f), new(0f, 0.58f));
        }
    }

    // 4: Layered wind-eroded red-gold sandstone hoodoo + smooth sculpted saguaro cactus.
    private void SaguaroHoodoo(float phase)
    {
        SandDrift(1.05f, phase + 4.2f, 2);
        Put("hoodoo0", new Vector3(0.42f, 0.10f, 0.22f), 2.45f, phase * 43f, 4f);
        int first = m.VertexCount;
        Put(H(phase * 4.7f) > 0.45f ? "saguaro0" : "saguaro1", new Vector3(-0.62f, 0.14f, -0.24f), 2.65f, phase * 29f);
        Sway(first, 2.6f, phase, 0.04f);
        DesertScrub(new Vector3(0.18f, 0.16f, -0.66f), 0.68f, (int)(phase * 7f));
    }

    // 5: Fallen ancient fluted temple column lying across a sand dune beside a standing rune-banded stump.
    private void FallenColonnade(float phase)
    {
        SandDrift(1.12f, phase + 5.1f, 2);
        At(new Vector3(-0.22f, 0.46f, -1.15f), new Vector3(88f, 20f + phase * 24f, 0f), 0.92f);
        m.Imported(Piece("pillar0"));
        Put("broken1", new Vector3(0.78f, 0.16f, 0.55f), 1.50f, phase * 55f, -5f);
        Put("urn1", new Vector3(-0.72f, 0.15f, 0.62f), 0.76f, phase * 31f, 12f);
    }

    // 6: Ancient stepped sandstone corbelled temple archway with carved glowing sun-runes, half-buried in a sand drift.
    private void CanyonArch(float phase)
    {
        SandDrift(1.24f, phase + 6.3f, 2);
        float yaw = (H(phase * 1.4f) - 0.5f) * 24f;
        Quaternion q = Quaternion.Euler(0, yaw, 0);
        Color gold = RGB(0xffc633), amber = RGB(0xff8c1a);

        for (int s = -1; s <= 1; s += 2)
        {
            // Stepped sandstone pier
            At(q * new Vector3(s * 1.08f, 0.12f, 0f), new Vector3(0, yaw, 0), 1f);
            m.Box(new Vector3(0.76f, 1.35f, 0.72f), RockLow, RockHigh, 0f);
            At(q * new Vector3(s * 0.96f, 1.47f, 0f), new Vector3(0, yaw, 0), 1f);
            m.Box(new Vector3(0.68f, 0.55f, 0.66f), RockHigh * 0.9f, StoneTop, 0f);
            // Corbelled inward step
            At(q * new Vector3(s * 0.68f, 2.02f, 0f), new Vector3(0, yaw, 0), 1f);
            m.Box(new Vector3(0.78f, 0.36f, 0.64f), RockHigh, StoneTop, 0f);
            // Glowing sun-rune band on pier front
            At(q * new Vector3(s * 1.08f, 0.92f, -0.37f), new Vector3(0, yaw, 0), 1f);
            m.Box(new Vector3(0.42f, 0.09f, 0.04f), gold, gold, 0.92f);
            At(q * new Vector3(s * 1.08f, 1.15f, -0.37f), new Vector3(0, yaw, 0), 1f);
            m.Ball(0.065f, amber, gold, 0.95f, 6);
        }
        // Crown keystone lintel (half-intact or slightly tilted)
        At(q * new Vector3(0f, 2.34f, 0f), new Vector3(0, yaw, 2.5f), 1f);
        m.Box(new Vector3(1.85f, 0.38f, 0.68f), RockHigh, StoneTop, 0f);
        At(q * new Vector3(0f, 2.50f, -0.36f), new Vector3(0, yaw, 0), 1f);
        m.Ball(0.11f, gold, gold, 0.92f, 6);

        Put("urn0", q * new Vector3(-0.42f, 0.16f, -0.45f), 0.95f, phase * 48f, -6f);
        Put("block0", q * new Vector3(0.48f, 0.12f, 0.42f), 0.48f, yaw + 22f, 9f);
    }

    // 7: Ruined sandstone watch-pylon + tall expedition banner pole fluttering in the desert wind + relic jars.
    private void ExpeditionPylon(float phase)
    {
        SandDrift(1.08f, phase + 7.5f, 2);
        float yaw = (H(phase * 2.7f) - 0.5f) * 22f;
        Put("broken3", new Vector3(-0.62f, 0.16f, 0.12f), 2.05f, yaw, 5f);
        Put("urn0", new Vector3(-0.12f, 0.15f, -0.52f), 0.94f, phase * 60f, -8f);

        // Tall timber & bronze banner staff + sun-faded expedition pennant animated by WallRushCauseway wind (negative alpha)
        Vector3 poleBase = new Vector3(0.62f, 0.12f, -0.08f);
        At(poleBase, Vector3.zero, 1f);
        m.Tube(6, 0.065f, 0.045f, RGB(0x6b3a24), RGB(0xa8643b), 0f, Vector3.zero, new Vector3(0, 3.35f, 0));
        At(poleBase + new Vector3(0, 3.38f, 0), Vector3.zero, 1f);
        m.Lathe(6, RGB(0x9e6d24), RGB(0xffe07d), 0.45f, new(0.05f, 0f), new(0.12f, 0.12f), new(0f, 0.34f));

        float dir = root.m03 >= 0 ? 1f : -1f;
        Color clothHi = H(phase * 5.3f) > 0.5f ? RGB(0xc95228) : RGB(0x276e66);
        Color clothLo = clothHi * 0.78f;
        Color goldTrim = RGB(0xe8a435);
        At(poleBase, Vector3.zero, 1f);

        // High-subdivision (18 x 4) silky curved desert banner with soft catenary drape and rounded flowing tail
        // so the cloth ripples in smooth continuous curves with zero sharp/edgy polygon kinks.
        const int SegsU = 18;
        float[] vs = { 0f, 0.09f, 0.50f, 0.91f, 1.0f };
        Vector3 Cloth(float u, float v)
        {
            // Gentle catenary sag + smooth rounded taper toward the free tip (no sharp angular spikes)
            float sag = 0.16f * u * u + 0.07f * Mathf.Sin(u * Mathf.PI);
            float halfH = 0.56f * (1f - 0.38f * u * u) * Mathf.Sqrt(Mathf.Max(0.06f, 1f - 0.72f * Mathf.Pow(u, 3.2f)));
            float centerY = 2.72f - sag;
            float zCurve = 0.11f * Mathf.Sin(u * Mathf.PI * 1.15f) + 0.04f * Mathf.Sin(v * Mathf.PI) * u;
            return new Vector3(dir * (0.05f + u * 1.54f), centerY + (0.5f - v) * 2f * halfH, zCurve);
        }
        for (int i = 0; i < SegsU; i++)
        {
            float a = i / (float)SegsU, b = (i + 1) / (float)SegsU;
            for (int r = 0; r < 4; r++)
            {
                bool trim = r == 0 || r == 3;
                Color lo = trim ? goldTrim : Color.Lerp(clothHi, clothLo, vs[r]);
                Color hi = trim ? goldTrim : Color.Lerp(clothHi, clothLo, vs[r + 1]);
                m.Quad(Cloth(a, vs[r]), Cloth(b, vs[r]), Cloth(b, vs[r + 1]), Cloth(a, vs[r + 1]), lo, hi, -a, -b);
            }
        }
    }
}
